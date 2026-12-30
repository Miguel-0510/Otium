# Respaldos y restauración

- **Estado:** vigente para R-02. PostgreSQL + `age` + `restic`/Backblaze B2 en el host; SQLite
  queda para desarrollo. Pendiente validar el ciclo completo en el VPS (R-04).
- **Última revisión:** 2026-12-30
- **Tareas:** R-02 en [`../ROADMAP.md`](../ROADMAP.md)

---

## 1. Objetivos de recuperación

| Métrica | Objetivo |
|---|---|
| **RPO** | 24 h para la base PostgreSQL y archivos (cron diario a las 03:15 UTC) |
| **RTO** | < 30 min, probado y documentado |

Un respaldo que nunca se ha restaurado no es un respaldo. La prueba mensual (§6) es parte del
procedimiento, no una recomendación.

## 2. Qué se respalda

| Elemento | Método | Destino |
|---|---|---|
| Base PostgreSQL | `pg_dump --format=custom` desde el contenedor `postgres`, cifrado con `age` | restic → Backblaze B2 (tag `db`) |
| Archivos de libros (`/data`) | `restic` con cifrado en cliente | Backblaze B2 (tag `datos`) |
| Llavero de Data Protection (`/data/keys`) | Incluido en `/data` si no vive en la tabla de la base | Backblaze B2 (tag `datos`) |
| Configuración y secretos | No se respaldan; viven en el gestor de secretos / `.env` del host | — |

En desarrollo local con SQLite no se generan copias automáticas: `File.Copy` se eliminó. El
servicio conserva `VerificarIntegridadAsync()` (`PRAGMA integrity_check` y
`PRAGMA foreign_key_check`) para SQLite.

## 3. Componentes

### Aplicación

`BackupService` es un *wrapper* de solo lectura sobre el archivo de estado que escribe el host:

- Configuración `Respaldos:RutaEstado` (por defecto `Data/ultimo-respaldo.json`) y
  `Respaldos:HorasMaximas` (48 h).
- En producción: `Respaldos__RutaEstado=/data/ultimo-respaldo.json`.
- `/health` incluye la comprobación `respaldo` y devuelve `503` si no hay estado, si es
  inválido o si el último respaldo tiene más de 48 h. La respuesta es JSON con `db` y
  `respaldo`.
- Los errores de lectura o formato se registran con `Warning`; no hay `catch` silenciosos.

### Host (`ops/respaldos`)

| Archivo | Función |
|---|---|
| `lib.sh` | Carga `/etc/otium/respaldos.env`, valida variables, notifica fallos a Sentry |
| `backup.sh` | Volcado cifrado de PostgreSQL, respaldo de `/data`, retención y estado |
| `check.sh` | `restic check --read-data-subset=5%` semanal |
| `otium-respaldos.cron` | Cron diario (03:15 UTC) y verificación semanal (domingo 04:00 UTC) |
| `respaldos.env.example` | Plantilla de configuración sin secretos |

Flujo de `backup.sh`:

1. `pg_dump --format=custom` dentro del contenedor `postgres` y cifrado con la clave pública
   `age` a un archivo temporal; se mueve a `STAGING_DIR/db/otium.dump.age`.
2. `restic backup` del volcado (tags `otium`, `db`) y de `DATA_DIR` (tags `otium`, `datos`),
   excluyendo el archivo de estado.
3. `restic forget --keep-daily 7 --keep-weekly 4 --keep-monthly 6 --prune`, agrupando por
   `host,paths`.
4. Escritura atómica de `STATE_FILE` con `{"fechaUtc": "...", "origen": "...", "host": "..."}`
   solo si todo lo anterior tuvo éxito.

Cualquier fallo dispara una alerta a Sentry si `SENTRY_DSN` está configurado, registra el
error con la línea y el código de salida, y no escribe el estado.

## 4. Instalación en el host

Requisitos del VPS: `age`, `restic`, `docker` con Compose, `curl` y `cron`.

```bash
# 1. Clave pública de age para cifrar (la identidad privada se guarda fuera del servidor)
age-keygen -o /root/age-identity.txt
chmod 600 /root/age-identity.txt
# copiar la línea "age1..." como AGE_RECIPIENT

# 2. Configuración y permisos
mkdir -p /etc/otium
cp /opt/otium/ops/respaldos/respaldos.env.example /etc/otium/respaldos.env
chmod 600 /etc/otium/respaldos.env
printf '%s\n' '<contraseña-larga-de-restic>' > /etc/otium/restic-password
chmod 600 /etc/otium/restic-password
chmod +x /opt/otium/ops/respaldos/*.sh

# 3. Inicializar el repositorio B2 una sola vez
set -a; source /etc/otium/respaldos.env; set +a
restic init

# 4. Instalar cron
install -m 0644 -o root -g root \
  /opt/otium/ops/respaldos/otium-respaldos.cron /etc/cron.d/otium-respaldos
```

El compose de R-03 monta `${OTIUM_DATA_DIR:-/srv/otium/data}` en `/data`; `DATA_DIR` debe
apuntar a ese mismo directorio del host. El directorio debe pertenecer al UID/GID 1654
(usuario `app` del contenedor no root):

```bash
install -d -m 0750 -o 1654 -g 1654 /srv/otium/data
```

`STATE_FILE` debe ser legible por la aplicación en `Respaldos__RutaEstado`
(`/srv/otium/data/ultimo-respaldo.json` ↔ `/data/ultimo-respaldo.json`). El script escribe el
estado con permisos legibles para `app`.

## 5. Retención y verificación

- Backblaze B2 es el destino real; no se confía solo en copias locales.
- Retención de restic: **7 diarios · 4 semanales · 6 mensuales**.
- `check.sh` ejecuta semanalmente `restic check --read-data-subset=5%`.
- `/health` falla si el último respaldo supera las 48 h. Ejemplo de respuesta degradada:

```json
{
  "estado": "Unhealthy",
  "comprobaciones": {
    "db": { "estado": "Healthy", "descripcion": "Base de datos conectada." },
    "respaldo": {
      "estado": "Unhealthy",
      "descripcion": "El último respaldo tiene 51.2 h y supera el máximo de 48 h."
    }
  }
}
```

## 6. Restauración

Criterio de éxito: entorno funcional en **menos de 30 minutos** y `/health` en verde.

```bash
# 1. Detener la aplicación
docker compose -f /opt/otium/docker-compose.yml stop app

# 2. Restaurar el volcado cifrado de PostgreSQL desde restic
restic restore latest --tag db --target /tmp/otium-restore
age --decrypt --identity /root/age-identity.txt \
  /tmp/otium-restore/var/lib/otium/backup-staging/db/otium.dump.age \
  | docker compose -f /opt/otium/docker-compose.yml exec -T postgres \
      pg_restore --username=otium --dbname=otium --clean --if-exists \
      --no-owner --no-privileges

# 3. Restaurar archivos de libros y claves
restic restore latest --tag datos --target /tmp/otium-restore-datos
rsync -a --delete /tmp/otium-restore-datos/srv/otium/data/ /srv/otium/data/

# 4. Arrancar y verificar
docker compose -f /opt/otium/docker-compose.yml up -d app
curl -fsS https://<dominio>/health
```

Si se restaura un respaldo con más de 48 h, `/health` reflejará el respaldo caducado hasta
que se ejecute `backup.sh` de nuevo.

### Prueba mensual de restauración

Se ejecuta sobre una **base limpia** (no sobre producción): restaurar el último respaldo,
arrancar la aplicación, iniciar sesión, abrir un libro y confirmar que el progreso de lectura
coincide. Se anota fecha, duración y resultado.

| Fecha | Entorno | Resultado | Duración | Evidencia | Responsable |
|---|---|---|---|---|---|
| Pendiente | VPS Hetzner (R-04) | — | — | — | — |

## 7. Desarrollo local

- `Dotnet run` usa SQLite y `/health` consulta `Data/ultimo-respaldo.json`.
- Sin archivo de estado, la comprobación `respaldo` queda `Unhealthy`; para probar el flujo
  local se puede crear un archivo con `{"fechaUtc":"<UTC actual>"}` o apuntar
  `Respaldos__RutaEstado` a otro archivo.
- `BackupService.VerificarIntegridadAsync()` sigue disponible para SQLite y se cubre con
  pruebas automatizadas.

## 8. Notas operativas y seguridad

- La identidad privada de `age` no vive en el servidor: sin ella el volcado no se puede
  descifrar. Consérvala en un gestor de secretos o dispositivo seguro.
- `RESTIC_PASSWORD_FILE` y las claves de B2 se restringen a `root:root` con permisos `600`;
  rotarlas invalida el acceso a las copias antiguas si no se re-cifran.
- Los respaldos contienen datos personales: cifrados en origen, acceso restringido.
- Los scripts están versionados en `ops/respaldos`; cualquier cambio de retención o ruta debe
  reflejarse aquí y en `ROADMAP.md`.

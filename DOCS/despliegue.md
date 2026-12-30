# Despliegue y operación

- **Estado:** mixto. La sección 2 describe lo que corre hoy; el resto es el objetivo (Fases 0 y 4).
  R-03 dejó preparados `Dockerfile`, `docker-compose.yml` y `Caddyfile`; R-04 dejó preparados el
  script de host (`ops/host/preparar-vps.sh`) y la confianza del proxy. Falta ejecutarlo y
  validar TLS/SignalR en el VPS cuando esté disponible.
- **Última revisión:** 2026-12-30
- **Tareas:** R-02 a R-08, R-50 en [`../ROADMAP.md`](../ROADMAP.md)

---

## 1. Objetivo

Un VPS único, tres contenedores y un proxy con TLS automático. Portable a cualquier proveedor:
nada depende de una plataforma PaaS concreta.

```text
Internet ─► Caddy :80/:443 (TLS, HTTP/2, Range, WebSocket)
               │
               ├─► app :8080  (ASP.NET Core + Blazor Server)
               │      ├─► postgres :5432 (red interna, sin puerto público)
               │      └─► /data (libros, claves si aplica)
               └─► restic (cron del host) ─► Backblaze B2
```

| Elemento | Elección | Motivo |
|---|---|---|
| Servidor | Hetzner CX22 (2 vCPU / 4 GB / 40 GB) | Suficiente para 100 usuarios y 25 circuitos |
| Proxy | Caddy | TLS automático, HTTP/2, WebSocket, configuración mínima |
| Base de datos | PostgreSQL 16 en contenedor | Migraciones reales; SQLite queda para desarrollo |
| Copias | restic → Backblaze B2 | Cifrado en cliente, versionado, retención barata |
| CI/CD | GitHub Actions con staging y rollback | Sin pipelines manuales |

**Coste fijo estimado:** 5–7 €/mes (VPS + B2 + dominio), antes de IA y comisiones.

## 2. Estado actual (lo que corre hoy)

| Entorno | Cómo funciona |
|---|---|
| Local | `dotnet run`; SQLite en `Data/app.db`; `https://localhost:7111` |
| Tailscale | HTTP en la interfaz privada; `Seguridad__PermitirHttp=true` si corre en `Production` |
| Render | `Production`; PostgreSQL; esquema por migraciones Npgsql; claves en tabla `DataProtectionKeys` |
| Docker Compose (R-03) | `app` + `postgres` + `caddy` con imágenes por digest; pendiente de validar en Hetzner (R-04) |
| VPS Oracle (legado) | `Production`; Kestrel en loopback; Caddy/Nginx delante; pendiente de verificar |

> El despliegue en Render y el VPS Oracle son **transitorios**. La migración a Hetzner es R-04 y
> sustituye a ambos.

## 3. Contenedores

`docker-compose.yml` en la raíz levanta los tres servicios; `Caddyfile` define el proxy.

| Servicio | Imagen | Notas |
|---|---|---|
| `caddy` | `caddy:2-alpine` fijada por digest | Puertos 80/443; TLS automático; `reverse_proxy app:8080` con WebSocket |
| `app` | build multi-stage del `Dockerfile` | Usuario **no root** `app` (UID/GID 1654), `/data` propio, `PORT=8080`, `HEALTHCHECK` contra `/health` |
| `postgres` | `postgres:16-alpine` fijada por digest | Solo red `backend` interna, sin puerto publicado; volumen dedicado; contraseña por `.env` |

Reglas:

- Un solo volumen lógico `/data` para libros y claves: el host monta
  `${OTIUM_DATA_DIR:-/srv/otium/data}` en `/data`. El directorio debe pertenecer al UID/GID
  1654 (`app`) para que el proceso no root escriba.
- `app` no publica puertos al host: solo Caddy lo alcanza por la red `edge` (subred
  `172.30.0.0/24`, Caddy fijado en `172.30.0.2`). `postgres` solo está en la red `backend`
  (`internal: true`). La app confía en `Proxy__KnownProxies__0=172.30.0.2`; si esa subred
  colisiona con el host, cambiar subred, IP de Caddy y `Proxy__KnownProxies__0` a la vez.
- Límites de memoria y CPU declarados en los tres servicios; `restart: unless-stopped`.
- Logs con rotación (`json-file`, 10 MB × 5 archivos por servicio); sin logs dentro del contenedor.
- Imágenes fijadas por digest para que un `pull` no cambie el sistema sin querer.
- `Program.cs` respeta `ASPNETCORE_URLS` si está definido (host con proxy en loopback); si no,
  escucha en `http://0.0.0.0:{PORT}`. El compose usa `PORT=8080` y el healthcheck de la imagen
  comparte ese valor; no se define `ASPNETCORE_URLS` en el compose.

Arranque:

```bash
sudo install -d -m 0750 -o 1654 -g 1654 /srv/otium/data
cp .env.example .env && chmod 600 .env   # completar secretos
docker compose up -d --build
docker compose ps
```

En el primer arranque `/health` responde `503` porque todavía no existe
`/data/ultimo-respaldo.json`; tras el primer `ops/respaldos/backup.sh` la comprobación pasa a
`Healthy`. El `depends_on` de Caddy usa `service_started` para no bloquear ese primer arranque.

## 4. Configuración

Variables de entorno (nunca en el repositorio):

```bash
ASPNETCORE_ENVIRONMENT=Production
PORT=8080
ConnectionStrings__DefaultConnection="Host=postgres;Port=5432;Database=<bd>;Username=<usuario>;Password=<secreto>;Pooling=true"
DataProtection__KeysPath=/data/keys
Seguridad__PermitirHttp=false
Proxy__KnownProxies__0=172.30.0.2
Sitio__UrlPublica=https://<dominio>
Definiciones__ApiKey=<secreto>
Brevo__ApiKey=<secreto>
Sentry__Dsn=<opcional>
Respaldos__RutaEstado=/data/ultimo-respaldo.json
```

- `ForwardedHeaders` debe confiar en el proxy; si no, `exigirHttps`, HSTS y cookies `Secure` no
  funcionan con TLS terminado en Caddy. En el compose se confía únicamente en la IP estática de
  Caddy en `edge` (`172.30.0.2`); `app` no publica puertos. En un host sin Docker con Caddy en
  loopback, usar `Proxy__KnownProxies__0=127.0.0.1`.
- `SITE_ADDRESS` lo consume `Caddyfile`; `SITE_URL` alimenta `Sitio:UrlPublica`. Para un
  dominio real, ambos deben coincidir (`otium.example.com` / `https://otium.example.com`).
- Los secretos viven en `.env` en el host (`chmod 600`, ignorado por Git) o en el gestor de
  secretos del CI. `.env.example` solo contiene marcadores.
- Cambiar la contraseña de Postgres exige actualizar el `.env` y reiniciar `app`, no recrear el
  volumen. Evitar `;` en la contraseña porque la cadena de conexión va en el entorno.
- Los respaldos diarios los ejecuta el host con `ops/respaldos/backup.sh` (cron); el archivo
  de estado que lee `/health` se configura con `Respaldos__RutaEstado` y se crea en el mismo
  volumen que ve la aplicación. Ver [`respaldos.md`](respaldos.md).

### 4.1 Preparación del host (R-04)

Requiere un VPS Debian 13 (Hetzner CX22), acceso SSH por clave y Docker Engine con el plugin
`docker compose`. El script de host es idempotente y no instala Docker ni secretos:

```bash
# En el VPS, como root
bash ops/host/preparar-vps.sh
```

El script fija UTC, activa NTP, instala `unattended-upgrades`, `fail2ban` y `ufw` (solo
22/tcp, 80/tcp, 443/tcp y 443/udp), y desactiva el acceso SSH por contraseña **solo si ya existe
algún `authorized_keys`**. Después:

```bash
# 1. Datos y código
install -d -m 0750 -o 1654 -g 1654 /srv/otium/data
git clone <repo> /opt/otium && cd /opt/otium
# 2. Entorno (completar dominio y secretos)
cp .env.example .env && chmod 600 .env
# SITE_ADDRESS=otium.example.com
# SITE_URL=https://otium.example.com
# 3. Desplegar
docker compose up -d --build
curl -fsS https://otium.example.com/health
```

Pendiente de decidir con prueba real en el VPS:

- **Cloudflare:** usar primero solo DNS (nube gris) para evitar problemas con WebSocket; si se
  activa el proxy naranja, verificar WebSocket/SignalR, `X-Forwarded-For` y rate limiting antes
  de dejarlo. Si hay doble proxy (Cloudflare + Caddy), revisar `ForwardedHeaders` y la confianza
  del proxy en Caddy.
- **TLS/cookies/SignalR:** verificar HTTPS válido, cookies `Secure`, login y recuperación de
  contraseña, circuito SignalR estable 30 min y `/health` solo por HTTPS.
- **Staging Oracle:** repetir el mismo imagen y compose cuando la instancia esté disponible.

## 5. Migraciones

- **Decisión:** `MigrateAsync` al arrancar solo si hay una única instancia (es el caso).
- Un fallo de migración **detiene** la app: es preferible a servir con esquema inconsistente.
- Antes de migrar en producción: `pg_dump` + verificación de que el respaldo se puede restaurar.
- Cambios destructivos (renombrar/eliminar columnas) van en dos despliegues: primero compatibles,
  luego limpieza.
- El esquema se versiona con migraciones Npgsql propias en `Otium.Data.Migrations.PostgreSql`
  (R-01 completado), no con `EnsureCreated`.
- Para añadir una migración de PostgreSQL:

```bash
dotnet ef migrations add <Nombre> \
  --project Otium.Data.Migrations.PostgreSql \
  --startup-project Otium.Data.Migrations.PostgreSql \
  --output-dir Migrations
```

- Las migraciones de SQLite siguen en `Data/Migrations` (ensamblado web) y se usan en local.
  `AddBaseDeDatos` selecciona el ensamblado según el proveedor; `BaseDatosInicializador` aplica
  `MigrateAsync` en ambos casos al arrancar.

### Baseline de una base PostgreSQL existente (Render)

Si la base se creó con `EnsureCreatedAsync`, no tiene `__EFMigrationsHistory` ni las migraciones
aplicadas. Hay dos procedimientos:

1. **Base nueva (recomendado, sin ventana de mantenimiento):**
   - Aplicar las migraciones a una base vacía:
     ```bash
     dotnet ef database update \
       --project Otium.Data.Migrations.PostgreSql \
       --startup-project Otium.Data.Migrations.PostgreSql \
       --connection "<cadena_ado_net>"
     ```
   - Exportar los datos de la base antigua con `pg_dump --data-only --schema=public` y
     restaurarlos en la nueva (`psql ... < datos.sql`), sin tocar `__EFMigrationsHistory`.
   - Apuntar la aplicación a la base nueva y verificar login y datos.
2. **Base existente (corte breve):** verificar que el esquema coincide con el modelo actual
   (`dotnet ef migrations script` y comparación con `pg_dump --schema-only`). Crear el historial
   y registrar la migración inicial:
   ```sql
   CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
       "MigrationId" character varying(150) NOT NULL,
       "ProductVersion" character varying(32) NOT NULL,
       CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
   );
   INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
   VALUES ('20261219195302_InicialPostgreSql', '10.0.16');
   ```
   Si la base ya tiene la tabla `AspNetUserPasskeys` y las columnas de Identity v3
   (creadas por `EnsureCreatedAsync`), registrar también `20261228023500_IdentityVersion3`
   para evitar que `MigrateAsync` intente crear una tabla existente. Si no las tiene, dejar
   que `MigrateAsync` aplique esa migración automáticamente:
   ```sql
   INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
   VALUES ('20261228023500_IdentityVersion3', '10.0.16');
   ```
   Además, una base creada con `EnsureCreatedAsync` no tenía el índice único que usa
   `EntradaLecturaService`; si no existe, crearlo (limpiando antes posibles duplicados):
   ```sql
   CREATE UNIQUE INDEX IF NOT EXISTS "IX_EntradasLectura_LibroId_Numero"
   ON "EntradasLectura" ("LibroId", "Numero");
   ```
   `EnsureCreatedAsync` tampoco actualiza un esquema ya existente: si la base es antigua y le
   faltan tablas o columnas del modelo actual, usar el procedimiento 1 (base nueva + datos).
   Hacer respaldo con `pg_dump` antes de cualquiera de los dos procedimientos.

## 6. CI/CD

El flujo vive en `.github/workflows/ci.yml` (un solo workflow; F-09 resuelto).

```text
PR           → restore, build (Release, warnings as errors), test, cobertura ≥70%, auditoría
push main    → build imagen + push a GHCR (tag `staging` + semver + sha)
push tag v*  → build imagen + push a GHCR (tags semver) + GitHub Release
```

Variables del compose para elegir imagen:

```bash
# .env en el host
OTIUM_IMAGE=ghcr.io/miguel-0510/otium
OTIUM_IMAGE_TAG=staging        # staging; en producción usar v1.2.3 o sha-abc123
```

Despliegue en el VPS (staging o producción):

```bash
cd /opt/otium
docker compose pull
docker compose up -d --build migrate app
# El servicio migrate ejecuta `--migraciones` y debe terminar con éxito antes de app.
```

Rollback (producción):

```bash
# Cambiar la etiqueta en .env y recrear solo migrate + app
OTIUM_IMAGE_TAG=v1.2.2   # versión anterior conocida buena
docker compose up -d --build migrate app
```

- La base de datos **no** se revierte sola (por eso las migraciones destructivas van en dos pasos).
- Migración de datos con ventana de mantenimiento y aviso en `/soporte`.
- Ningún despliegue toca `/data` ni el volumen de Postgres.

## 7. Red y seguridad

- Firewall: solo 22 (clave, no contraseña), 80 y 443 (TCP; 443/UDP para HTTP/3). Postgres y app sin exposición pública.
- TLS obligatorio; HSTS una vez verificado el dominio; cookies `Secure`, `HttpOnly`, `SameSite=Lax`.
- CSP por entorno: `ws:` solo en desarrollo; `wss:` en producción para Blazor Server.
- `AllowedHosts` restringido al dominio real.
- `/.well-known/assetlinks.json` servido como `application/json` para la TWA.
- Actualizaciones del host: ventana mensual, reinicio avisado.

## 8. Observabilidad

| Señal | Herramienta |
|---|---|
| Errores | Sentry (solo si `Sentry:Dsn` está configurado, `SendDefaultPii=false`) |
| Salud | `/health` con comprobación de base de datos y antigüedad del último respaldo |
| Disponibilidad | Uptime Kuma o equivalente externo |
| Recursos | `docker stats` y alerta de disco > 80 % |
| Coste IA | Contador diario en `UsoMensual` + alerta de gasto |

## 9. Capacidad

| Recurso | Estimación |
|---|---|
| Circuitos concurrentes | 25 × ~200–400 KB ≈ 10 MB + runtime |
| Libros | 100 usuarios × 10 libros × 2 MB ≈ 2 GB |
| Catálogo cacheado | 5–20 GB con caché selectiva |
| Disco del VPS | 40 GB: suficiente con caché acotada y limpieza |

Si el disco supera el 80 %, primero se poda la caché del catálogo; después se amplía el volumen.

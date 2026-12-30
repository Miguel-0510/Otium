# Changelog - Otium

Todos los cambios notables de este proyecto se documentarán en este archivo.

## [No publicado] - 2026-12-30

### R-05 — CI/CD con staging y rollback
- Un solo workflow `.github/workflows/ci.yml` (`permissions: contents: read`, `concurrency: cancel-in-progress`); `build.yml` y `deploy.yml` eliminados (F-09).
- Job `calidad`: restore, build Release `-warnaserror`, test con cobertura (coverlet 70%), auditoría de paquetes; en PR y push a `main`.
- Job `imagen`: Docker Buildx + GHCR (`ghcr.io/miguel-0510/otium`), tags `staging` (main), semver (tags `v*`) y sha; cache GHA; `packages: write`.
- Job `release`: crea/actualiza GitHub Release en tags `v*` con el digest.
- Código: `Program.cs` respeta `--migraciones` y `BaseDatos:MigrarAlArrancar`; nuevo `Services/MigracionesCli.cs` y `BaseDatosInicializador.VerificarCompatibilidadAsync`.
- Compose: servicio `migrate` ejecuta `--migraciones` antes de `app` (depends_on `service_completed_successfully`); usa la misma imagen (`OTIUM_IMAGE:OTIUM_IMAGE_TAG`).
- `.env.example` incluye `OTIUM_IMAGE` y `OTIUM_IMAGE_TAG`; rollback documentado: cambiar tag en `.env` y `compose up -d migrate app`.
- Docs actualizadas (`DOCS/despliegue.md` §6, `ROADMAP.md`, `AGENTS.md`, `DOCS/hallazgos.md` F-09 [x]).

### R-04 — VPS y red (parcial, sin VPS todavía)
- Nuevo `ops/host/preparar-vps.sh` (Debian 13, idempotente): UTC/NTP, `unattended-upgrades`, `fail2ban`, SSH por clave si hay `authorized_keys` y `ufw` con 22/tcp, 80/tcp, 443/tcp y 443/udp.
- El compose deja de confiar en cualquier proxy: red `edge` con subred `172.30.0.0/24`, Caddy en `172.30.0.2` y `Proxy__KnownProxies__0=172.30.0.2`; se mantienen `Seguridad__PermitirHttp=false` y `Sitio__UrlPublica` por entorno.
- `Caddyfile` documenta WebSocket y `Range` mediante `reverse_proxy`.
- `DOCS/despliegue.md` §4.1 recoge el aprovisionamiento del host y lo que queda pendiente de verificar en VPS (TLS, cookies, SignalR, `/health`, Cloudflare y staging Oracle).
- Pendiente de ejecución real al no disponer todavía del VPS definitivo.

### R-03 — Docker endurecido
- `Dockerfile`: usuario no root `app` (UID/GID 1654) con `/data` propio, `curl` instalado para el healthcheck, SDK y runtime ASP.NET fijados por digest, publish con `--no-restore` y variables coherentes con el csproj.
- `docker-compose.yml`: servicios `app`, `postgres` y `caddy`; `app` sin puerto publicado, Postgres en red `backend` interna, Caddy en 80/443, imágenes por digest, `restart: unless-stopped`, límites de CPU/memoria y logs `json-file` rotados (10 MB × 5).
- `Caddyfile` con proxy TLS/WebSocket hacia `app:8080`; el compose usa `PORT=8080` y `Program.cs` respeta `ASPNETCORE_URLS` si existe o, si no, escucha en `0.0.0.0:{PORT}`.
- `app` monta `${OTIUM_DATA_DIR:-/srv/otium/data}` en `/data`; el script de respaldo ajusta el estado a permisos legibles por `app`.
- Nuevos `.env.example` y `.dockerignore` ampliado (excluye `.env*`, `ops/`, `DOCS/`, capturas y tests).
- Documentación actualizada en `DOCS/despliegue.md`, `DOCS/respaldos.md`, `DOCS/hallazgos.md` (F-06 cerrado), `ROADMAP.md` y `AGENTS.md`.

### R-02 — Respaldos y restauración verificada
- `BackupService` pasa a *wrapper* del estado del último respaldo: elimina `File.Copy`, la retención de 5 archivos y los `catch` silenciosos; lee `Respaldos:RutaEstado` y caduca a las 48 h.
- `/health` devuelve JSON con `db` y `respaldo` (`SaludRespaldoCheck`); si el respaldo falta, es inválido o supera 48 h responde `503`.
- Nuevos scripts de host en `ops/respaldos`: `backup.sh` (`pg_dump` custom + `age`, `restic` a Backblaze B2, retención 7/4/6, estado atómico y alerta a Sentry), `check.sh` semanal y entrada de cron.
- Documentación operativa actualizada en `DOCS/respaldos.md`, `DOCS/despliegue.md` y `DOCS/hallazgos.md` (F-02 cerrado).
- Pruebas: 78 (nuevas pruebas de vigencia, caducidad, estado corrupto y `/health`).

## [No publicado] - 2026-12-19

### R-01 — Migraciones PostgreSQL reales
- Extraída la capa de datos a `Otium.Data` (contexto, usuario, modelos, DTOs, inicializador y `ConfiguracionBaseDatos`) conservando los espacios de nombres existentes.
- Nuevo proyecto `Otium.Data.Migrations.PostgreSql` con `IDesignTimeDbContextFactory` y migración inicial `InicialPostgreSql` (`text`, `timestamp with time zone`, índices únicos incluidos).
- `AddBaseDeDatos` selecciona `MigrationsAssembly` según el proveedor (PostgreSQL o SQLite) y usa solo `AddDbContextFactory` scoped, resolviendo F-14.
- `BaseDatosInicializador` aplica `MigrateAsync` en ambos proveedores; desaparece `EnsureCreatedAsync`.
- Dependencias EF/Identity actualizadas a `10.0.16` y Npgsql a `10.0.4` para corregir la vulnerabilidad moderada NU1902; `dotnet list package --vulnerable` limpio.
- Pruebas: 70 (incluye verificación de ensamblado de migraciones por proveedor).

## [No publicado] - 2026-11-15

### Plan de producto y reorganización documental
- Nombre oficial del producto unificado en **Otium** en toda la documentación (`DOCS/marca.md`, `ROADMAP.md`, `README.md`, `AGENTS.md`).
- Añadida la Fase −1 (identidad de marca), la Fase 1.5 (hábito y retención, R-21..R-29) y la Fase 5 (lectura compartida, R-70..R-75) al plan.
- `ROADMAP.md` pasa a ser el **plan vigente** por fases (Fase −1 a 5). El backlog anterior se movió a `DOCS/hallazgos.md` y quedó marcado como histórico.
- Nuevos documentos: `DOCS/README.md` (índice y política), `DOCS/producto.md`, `DOCS/lector.md`, `DOCS/catalogo.md`, `DOCS/monetizacion.md`, `DOCS/despliegue.md`, `DOCS/licencias.md`.
- `DOCS/ficha-tecnica.md` y `DOCS/requerimientos_otium.md` marcados como históricos; `DOCS/respaldos.md` ampliado con el objetivo PostgreSQL + restic + B2.
- `AGENTS.md`: mapa documental al inicio y corrección de datos obsoletos (código de amigo de 6 caracteres, paquetes EF 10.0.14, 68 pruebas, README/CHANGELOG existentes).
- Sin cambios de código.

## [No publicado] - 2026-10-28

### Glosario: GLM-5.3-Flash y respuesta estructurada
- Sustituido el cliente de Gemini por `DefinicionesClient` (API OpenAI-compatible de Z.ai, `POST /chat/completions`, modelo por defecto `glm-5.3-flash`) para reducir la latencia de respuesta.
- Nueva configuración `Definiciones:ApiKey` (alias de entorno `GLM_API_KEY`/`ZAI_API_KEY`), `Definiciones:Endpoint` y `Definiciones:Modelo`; el diagnóstico de arranque registra el servicio de definiciones.
- El prompt exige respuesta solo en JSON: `{"definicion", "contexto_lectura"}`; la definición global es una frase de máximo 15 palabras y el contexto de lectura se emite solo si aporta un matiz relevante al libro.
- El texto guardado combina la definición global con la línea "En el contexto de la lectura: ..." solo cuando procede; el CSS del glosario conserva el salto de línea (`white-space: pre-line`).
- Ajustes de rendimiento: timeout de 15 s a 10 s, máximo 2 intentos de reintento y `max_tokens` limitado a 300.

## [No publicado] - 2026-10-26

### Correo por API HTTP de Brevo
- Sustituido MailKit/SMTP por `BrevoEnvioCorreo`, que usa `POST https://api.brevo.com/v3/smtp/email`.
- La petición envía `sender`, `to`, `subject` y `htmlContent`; autentica con la cabecera `api-key`.
- Se capturan el código HTTP y el mensaje de Brevo para registrarlos en logs.
- Nueva configuración `Brevo:ApiKey`, `Brevo:SenderEmail`, `Brevo:SenderName`, `Brevo:Endpoint`; se elimina la dependencia de MailKit.
- `Brevo:ApiKey` debe ser una API key v3 (`xkeysib-`), no una SMTP key. Se mantiene un respaldo temporal desde `Smtp:Password`.

## [No publicado] - 2026-10-25

### Despliegue en Render
- Servicio de correo unificado en SMTP de Brevo (`SmtpEnvioCorreo`) tras la abstracción `IEnvioCorreo`. Se eliminó la integración previa de correo por HTTP.
- `EmailSender` conserva las plantillas y delega el envío en el transporte SMTP.
- El transporte SMTP usa MailKit con STARTTLS en `smtp-relay.brevo.com` (587/2525) o SSL en 465, autenticación explícita, timeout, cancelación y captura de errores sin bloquear la petición. Corrige `5.7.0 Please authenticate first` de `System.Net.Mail.SmtpClient`.
- Data Protection persiste las claves en la tabla `DataProtectionKeys` de la base de datos cuando no se configura `DataProtection:KeysPath`; las sesiones y los enlaces de recuperación sobreviven a reinicios y despliegues en Render. Migración `AgregarClavesProteccionDatos` y creación idempotente para PostgreSQL.
- Gemini normaliza la API key (espacios) y acepta `GEMINI_API_KEY` como alias.
- Añadido `DiagnosticoConfiguracion`: al arrancar registra presencia y longitud de las claves, los valores de `Smtp:Host`, `Port`, `Username` y `SenderEmail`, y advierte de campos vacíos o inválidos sin exponer secretos.
- Añadida verificación de DI al arrancar para `IGeminiClient`, `IEnvioCorreo` e `IEmailSender<ApplicationUser>`.
- Gemini reintenta `429` y trata los timeouts como error controlado en el glosario. Los errores HTTP registran `StatusCode` y `ResponseBody`; los fallos de red, timeout y JSON inválido quedan detallados en el log.
- `SmtpEnvioCorreo` registra el mensaje exacto de Brevo y clasifica `SmtpCommandException`, `SmtpProtocolException`, `AuthenticationException`, `SslHandshakeException`, `SocketException`, fallos de autenticación, remitente/destinatario rechazado y bloqueo del puerto SMTP saliente.
- Eliminado `.github/workflows/docker.yml`.

### Telemetría y archivos estáticos
- Añadido `Sentry.AspNetCore` para telemetría de errores. Solo se activa si `Sentry:Dsn` está configurado (variables de entorno/User Secrets); en desarrollo y tests no envía nada.
- Añadido `wwwroot/robots.txt` (evita indexar rutas privadas: /Account/, /glosario, /amigos).
- Añadido `wwwroot/.well-known/security.txt` (contacto de seguridad RFC 9116).
- Añadida página `/terminos` (Términos de uso).
- Añadida página `/soporte` (contacto, reportar errores, vulnerabilidades, preguntas frecuentes).

### P2.8 - Manejo de errores y logging
- Añadido endpoint `/health` con comprobación de conexión a SQLite (`SaludDbCheck`).
- Corregido ciclo de vida de `SaludDbCheck` de `Singleton` a `Scoped` (depende de `IDbContextFactory` scoped).
- `ConfirmEmail.razor`: ya no expone el `UserId` interno al usuario; mensajes traducidos al español.

### P2.9 - Respaldos y operación
- Añadido `IBackupService` / `BackupService`: respaldo de SQLite con retención de 5 archivos, `PRAGMA wal_checkpoint` y verificación de integridad (`integrity_check` + `foreign_key_check`).

### P2.10 - Endurecer Docker
- `Dockerfile`: usuario no root (`otium`), `VOLUME /data`, `HEALTHCHECK` contra `GET /health` con `curl`, imágenes base `mcr.microsoft.com/dotnet/aspnet:10.0`.

### P2.11 - Accesibilidad e internacionalización
- `NotFound.razor` y `Error.razor` traducidos al español.
- Revisados `alt`, `aria-*` y botones sin texto (correctos).
- Contraste, foco y navegación por teclado revisados (estándar del navegador/Bootstrap).

### P2.12 - Rendimiento y resiliencia
- `Services/CircuitBreaker.cs` (nuevo): circuit breaker propio (estados Cerrado/Abierto/MedioAbierto) sin dependencias externas.
- Aplicado `CircuitBreaker` a `BuscadorLibros` (Open Library) y `GeminiClient` (Gemini) encima de los reintentos existentes.
- `GeminiClient`: caché de definiciones (7 días) mediante `IMemoryCache` para evitar llamadas repetidas y consumo de cuota.

### P3 bajo - Pulido de UX
- `Amigos.razor`: `CopiarCodigo` envuelve `navigator.clipboard.writeText` en try-catch y loguea fallos.
- `BotonInstalar.razor`: inyecta `ILogger` y protege las llamadas JS de la primera renderización con try-catch.

### Glosario (P3 bajo)
- `GlosarioService`: evita duplicados (consulta existente antes de llamar a Gemini, no consume cuota).
- `GlosarioService`: nuevo método `EditarDefinicionAsync` para modificar definiciones guardadas.
- `Glosario.razor`: botón "Editar" en cada entrada expandida, textarea para editar, guardar/cancelar.
- `Glosario.razor.css`: estilos para el área de edición y botones de guardar/cancelar.

## [0.1.0-beta] - 2026-10-23
- Versión base auditada. P0/P1 corregidos (código de amigo, recuperación de contraseña, secretos, eliminación/exportación de cuenta, autorización por propietario, rate limiting, códigos de amigo robustos, función social).
- Véase `AGENTS.md` para el detalle de hallazgos y estado.

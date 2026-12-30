#!/usr/bin/env bash
# Respaldo diario de Otium: PostgreSQL cifrado con age + /data con restic en B2.
# Se ejecuta en el host (cron), nunca dentro del contenedor de la aplicación.

set -Eeuo pipefail

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=ops/respaldos/lib.sh
source "${SCRIPT_DIR}/lib.sh"

instalar_trap_error "$(basename "$0")"
cargar_entorno

requerir_variable COMPOSE_FILE
requerir_variable POSTGRES_SERVICE
requerir_variable POSTGRES_USER
requerir_variable POSTGRES_DB
requerir_variable AGE_RECIPIENT
requerir_variable RESTIC_REPOSITORY
requerir_variable DATA_DIR
requerir_variable STATE_FILE

: "${STAGING_DIR:=/var/lib/otium/backup-staging}"
: "${RESTIC_HOST:=otium}"

export RESTIC_REPOSITORY

inicio_iso="$(date -u +%Y-%m-%dT%H:%M:%SZ)"
inicio_epoch="$(date +%s)"
tmp_dir="$(mktemp -d "${TMPDIR:-/tmp}/otium-backup.XXXXXX")"

limpiar() {
    if [[ -d "${tmp_dir}" ]]; then
        rm -rf -- "${tmp_dir}" || echo "Aviso: no se pudo eliminar ${tmp_dir}." >&2
    fi
}
trap limpiar EXIT

mkdir -p "${tmp_dir}/db" "${STAGING_DIR}/db" "${DATA_DIR}" "$(dirname -- "${STATE_FILE}")"

echo "[${inicio_iso}] Volcando PostgreSQL (${POSTGRES_DB}) en formato custom y cifrando con age."
docker compose -f "${COMPOSE_FILE}" exec -T "${POSTGRES_SERVICE}" \
    pg_dump --username="${POSTGRES_USER}" --dbname="${POSTGRES_DB}" \
    --format=custom --no-owner --no-privileges \
    | age --encrypt --recipient "${AGE_RECIPIENT}" --output "${tmp_dir}/db/otium.dump.age"

if [[ ! -s "${tmp_dir}/db/otium.dump.age" ]]; then
    echo "El volcado cifrado de PostgreSQL está vacío." >&2
    exit 1
fi

mv -f -- "${tmp_dir}/db/otium.dump.age" "${STAGING_DIR}/db/otium.dump.age"

echo "[${inicio_iso}] Subiendo volcado de base de datos a restic."
restic backup --host "${RESTIC_HOST}" --tag otium --tag db "${STAGING_DIR}/db/otium.dump.age"

echo "[${inicio_iso}] Respaldando archivos de libros y claves de ${DATA_DIR}."
restic backup --host "${RESTIC_HOST}" --tag otium --tag datos \
    --exclude "${STATE_FILE}" --exclude "${STATE_FILE}.tmp.*" "${DATA_DIR}"

echo "[${inicio_iso}] Aplicando retención: 7 diarios, 4 semanales, 6 mensuales."
restic forget --host "${RESTIC_HOST}" --group-by host,paths \
    --keep-daily 7 --keep-weekly 4 --keep-monthly 6 --prune

fin_iso="$(date -u +%Y-%m-%dT%H:%M:%SZ)"
estado_tmp="${STATE_FILE}.tmp.$$"
printf '{"fechaUtc":"%s","origen":"ops/respaldos/backup.sh","host":"%s"}\n' \
    "${fin_iso}" "$(hostname)" > "${estado_tmp}"
chmod 0644 "${estado_tmp}"
mv -f -- "${estado_tmp}" "${STATE_FILE}"

duracion="$(( $(date +%s) - inicio_epoch ))"
echo "[${fin_iso}] Respaldo completado en ${duracion} s."

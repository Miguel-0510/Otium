#!/usr/bin/env bash
# Utilidades compartidas por los scripts de respaldo de Otium.

set -Eeuo pipefail

: "${ENV_FILE:=/etc/otium/respaldos.env}"

cargar_entorno() {
    if [[ ! -r "${ENV_FILE}" ]]; then
        echo "No se puede leer el archivo de entorno ${ENV_FILE}." >&2
        return 1
    fi

    set -a
    # shellcheck disable=SC1090
    source "${ENV_FILE}"
    set +a
    umask 077
}

requerir_variable() {
    local nombre="$1"
    if [[ -z "${!nombre:-}" ]]; then
        echo "Falta la variable obligatoria ${nombre}." >&2
        return 1
    fi
}

notificar_sentry() {
    local mensaje="$1"
    if [[ -z "${SENTRY_DSN:-}" ]]; then
        echo "SENTRY_DSN no está configurado; no se envía alerta a Sentry." >&2
        return 0
    fi

    if ! command -v curl >/dev/null 2>&1; then
        echo "curl no está disponible; no se envía alerta a Sentry." >&2
        return 0
    fi

    local sin_esquema="${SENTRY_DSN#*://}"
    local clave="${sin_esquema%%@*}"
    clave="${clave%%:*}"
    local resto="${sin_esquema#*@}"
    local host="${resto%%/*}"
    local proyecto="${resto##*/}"

    if [[ -z "${clave}" || "${resto}" == "${sin_esquema}" || -z "${host}" || -z "${proyecto}" ]]; then
        echo "SENTRY_DSN no tiene el formato esperado; no se envía alerta." >&2
        return 0
    fi

    mensaje=${mensaje//\\/\\\\}
    mensaje=${mensaje//\"/\\\"}
    mensaje=${mensaje//$'\n'/ }

    local event_id
    event_id="$(od -An -N16 -tx1 /dev/urandom | tr -d ' \n')"
    local timestamp
    timestamp="$(date -u +%s)"
    local entorno="${ENTORNO_SENTRY:-production}"
    local carga
    carga="$(printf '{"event_id":"%s","timestamp":%s,"platform":"other","level":"error","logger":"otium.respaldos","environment":"%s","message":"%s"}' \
        "${event_id}" "${timestamp}" "${entorno}" "${mensaje}")"

    if ! curl --silent --show-error --max-time 15 --retry 2 --fail \
        -X POST "https://${host}/api/${proyecto}/store/" \
        -H "Content-Type: application/json" \
        -H "X-Sentry-Auth: Sentry sentry_version=7, sentry_key=${clave}, sentry_client=otium-respaldos/1.0" \
        --data "${carga}" >/dev/null; then
        echo "No se pudo enviar la alerta a Sentry." >&2
    fi
}

instalar_trap_error() {
    SCRIPT_ACTUAL="$1"
    trap 'codigo=$?; echo "[$(date -u +%Y-%m-%dT%H:%M:%SZ)] ERROR en ${SCRIPT_ACTUAL} línea ${LINENO} (código ${codigo})." >&2; notificar_sentry "Fallo ${SCRIPT_ACTUAL} en línea ${LINENO} (código ${codigo})"; exit "${codigo}"' ERR
}

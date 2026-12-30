#!/usr/bin/env bash
# Verificación semanal de integridad del repositorio restic en Backblaze B2.

set -Eeuo pipefail

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=ops/respaldos/lib.sh
source "${SCRIPT_DIR}/lib.sh"

instalar_trap_error "$(basename "$0")"
cargar_entorno

requerir_variable RESTIC_REPOSITORY
export RESTIC_REPOSITORY

inicio_iso="$(date -u +%Y-%m-%dT%H:%M:%SZ)"
echo "[${inicio_iso}] Verificando integridad de restic (lectura de ${RESTIC_CHECK_SUBSET:-5%} de los datos)."
restic check --read-data-subset="${RESTIC_CHECK_SUBSET:-5%}"
echo "[$(date -u +%Y-%m-%dT%H:%M:%SZ)] Verificación de restic completada."

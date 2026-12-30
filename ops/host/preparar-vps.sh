#!/usr/bin/env bash
# Prepara un host Debian 13 recien provisionado para Otium (R-04).
# Ejecutar como root en el VPS; es idempotente y no instala Docker ni secretos.
# Pasos: zona horaria UTC, unattended-upgrades, fail2ban, SSH por clave y ufw 22/80/443.

set -Eeuo pipefail

if [[ ${EUID} -ne 0 ]]; then
    echo "Este script debe ejecutarse como root." >&2
    exit 1
fi

if ! command -v apt-get >/dev/null 2>&1; then
    echo "Solo soportado en Debian/Ubuntu (apt-get no encontrado)." >&2
    exit 1
fi

export DEBIAN_FRONTEND=noninteractive

echo "[1/6] Instalando paquetes base."
apt-get update
apt-get install -y --no-install-recommends \
    ca-certificates \
    curl \
    fail2ban \
    openssh-server \
    ufw \
    unattended-upgrades

echo "[2/6] Zona horaria UTC y sincronizacion horaria."
timedatectl set-timezone UTC
timedatectl set-ntp true || echo "Aviso: no se pudo activar NTP automaticamente; revisar chrony/systemd-timesyncd." >&2

echo "[3/6] Actualizaciones de seguridad automaticas."
cat > /etc/apt/apt.conf.d/20auto-upgrades <<'EOF'
APT::Periodic::Update-Package-Lists "1";
APT::Periodic::Unattended-Upgrade "1";
APT::Periodic::AutocleanInterval "7";
EOF
systemctl enable --now unattended-upgrades

echo "[4/6] Endureciendo SSH (solo clave publica si ya hay authorized_keys)."
hay_claves=0
if [[ -s /root/.ssh/authorized_keys ]]; then
    hay_claves=1
fi
for archivo in /home/*/.ssh/authorized_keys; do
    if [[ -s "${archivo}" ]]; then
        hay_claves=1
    fi
done

if [[ ${hay_claves} -eq 1 ]]; then
    mkdir -p /etc/ssh/sshd_config.d
    cat > /etc/ssh/sshd_config.d/10-otium.conf <<'EOF'
PubkeyAuthentication yes
PasswordAuthentication no
KbdInteractiveAuthentication no
PermitRootLogin prohibit-password
EOF
    if sshd -t; then
        systemctl reload ssh 2>/dev/null || systemctl reload sshd
    else
        echo "Error de configuracion de sshd; se retira el drop-in para no bloquear el acceso." >&2
        rm -f /etc/ssh/sshd_config.d/10-otium.conf
        exit 1
    fi
else
    echo "Aviso: no hay authorized_keys; no se desactiva el acceso por contrasena." >&2
    echo "        Anade tu clave publica y vuelve a ejecutar este script." >&2
fi

echo "[5/6] Configurando fail2ban para sshd."
mkdir -p /etc/fail2ban/jail.d
cat > /etc/fail2ban/jail.d/sshd.local <<'EOF'
[sshd]
enabled = true
maxretry = 5
findtime = 10m
bantime = 1h
EOF
systemctl enable --now fail2ban
systemctl restart fail2ban

echo "[6/6] Configurando firewall ufw (22/tcp, 80/tcp, 443/tcp, 443/udp)."
ufw default deny incoming
ufw default allow outgoing
ufw allow 22/tcp comment 'SSH'
ufw allow 80/tcp comment 'HTTP Caddy'
ufw allow 443/tcp comment 'HTTPS Caddy'
ufw allow 443/udp comment 'HTTP/3 Caddy'
ufw --force enable
ufw status verbose

echo "Host preparado. Siguiente: instalar Docker Engine + compose plugin, clonar el repositorio y levantar docker compose up -d --build."

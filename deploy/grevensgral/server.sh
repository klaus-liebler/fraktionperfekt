#!/usr/bin/env bash
# Auf dem Server mit sudo: Spiel aus /tmp/grevensgral.tar.gz nach /var/www/grevensgral, nginx-Einbindung ohne Passwort.
set -euo pipefail
# Aufruf (von deploy.ps1): server.sh [--apps-d <ordner>] [--host <hostname>]
ZIEL=/var/www/grevensgral
APPS_D=/etc/nginx/apps.d          # Ordner, den der TLS-Server-Block per include <ordner>/*.conf einbindet (NGINX_APPS_D)
PAKET=/tmp/grevensgral.tar.gz
HOST_NAME=""
while [[ $# -gt 0 ]]; do
    case "$1" in
        --apps-d) APPS_D="${2:?--apps-d braucht einen Ordner}"; shift ;;
        --host) HOST_NAME="${2:?--host braucht einen Namen}"; shift ;;
        *) echo "Unbekannte Option: $1" >&2; exit 1 ;;
    esac
    shift
done
[[ -d "$APPS_D" ]] || { echo "nginx-Ordner $APPS_D fehlt – NGINX_APPS_D in deploy/server/konfiguration.lokal.env setzen" >&2; exit 1; }

neu=$(mktemp -d)
tar -xzf "$PAKET" -C "$neu"
[[ -f "$neu/index.html" ]] || { echo "Paket ohne index.html" >&2; exit 1; }
rm -rf "$ZIEL.vorher"
[[ -d "$ZIEL" ]] && mv "$ZIEL" "$ZIEL.vorher"
mv "$neu" "$ZIEL"
chown -R root:root "$ZIEL"; find "$ZIEL" -type d -exec chmod 755 {} +; find "$ZIEL" -type f -exec chmod 644 {} +
rm -f "$PAKET"

cat > "$APPS_D/grevensgral.conf" <<'EOF'
# Spiel „Joe & Chani und Grevens Gral der Demokratie“ – statisch, öffentlich, ohne Zugangspasswort (deploy/grevensgral)
location = /grevensgral { return 301 /grevensgral/; }
location ^~ /grevensgral/ {
    alias /var/www/grevensgral/;
    index index.html;
    add_header Cache-Control "no-cache" always;
    add_header X-Robots-Tag "noindex, nofollow" always;
}
EOF

if nginx -t; then
    systemctl reload nginx
    echo "Fertig: ${HOST_NAME:+https://$HOST_NAME}/grevensgral/"
else
    echo "nginx -t fehlgeschlagen – Einbindung wird entfernt" >&2
    rm -f "$APPS_D/grevensgral.conf"; nginx -t && systemctl reload nginx; exit 1
fi

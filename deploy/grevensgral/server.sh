#!/usr/bin/env bash
# Auf dem Server mit sudo: Spiel aus /tmp/grevensgral.tar.gz nach /var/www/grevensgral, nginx-Einbindung ohne Passwort.
set -euo pipefail
ZIEL=/var/www/grevensgral
APPS_D=/etc/nginx/liebler.d
PAKET=/tmp/grevensgral.tar.gz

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
    echo "Fertig: https://liebler.iui.hs-osnabrueck.de/grevensgral/"
else
    echo "nginx -t fehlgeschlagen – Einbindung wird entfernt" >&2
    rm -f "$APPS_D/grevensgral.conf"; nginx -t && systemctl reload nginx; exit 1
fi

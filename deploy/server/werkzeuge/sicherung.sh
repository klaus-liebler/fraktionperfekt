#!/usr/bin/env bash
# Sicherung der FraktionPerfekt-Datenbank, Plausibilitätsprüfung, Aufbewahrung. Ziel: /usr/local/sbin/fraktionperfekt-sicherung.sh (Schritt 01).
# Aufruf: fraktionperfekt-sicherung.sh [nacht|vor-update]   → gibt den Pfad der Sicherung aus
# Seit 25.11.2026 PostgreSQL (Container fraktionperfekt-db, Schritt 02): pg_dump im Archivformat → /var/backups/fraktionperfekt/<art>-<Zeit>.dump,
# geprüft mit pg_restore --list (Migrationstabelle muss enthalten sein). Solange es den Container noch nicht gibt (vor Schritt 02), sichert
# das Skript wie bisher die SQLite-Datei mit sqlite3 .backup.
# Zurückspielen (Beispiel): systemctl stop fraktionperfekt; docker exec fraktionperfekt-db dropdb -U fraktionperfekt --force fraktionperfekt;
#   docker exec fraktionperfekt-db createdb -U fraktionperfekt fraktionperfekt;
#   docker exec -i fraktionperfekt-db pg_restore -U fraktionperfekt -d fraktionperfekt --no-owner < <sicherung>.dump; systemctl start fraktionperfekt
set -euo pipefail
DIENST="fraktionperfekt"
CONTAINER="$DIENST-db"
DB="/var/lib/$DIENST/fraktionperfekt.db"
ZIEL="/var/backups/$DIENST"
art="${1:-nacht}"
install -d -o "$DIENST" -g "$DIENST" -m 0750 "$ZIEL"

if docker ps --format '{{.Names}}' 2>/dev/null | grep -qx "$CONTAINER"; then
    datei="$ZIEL/$art-$(date +%Y%m%d-%H%M%S).dump"
    docker exec "$CONTAINER" pg_dump -U "$DIENST" -d "$DIENST" --format=custom --no-owner --no-privileges > "$datei"
    # Plausibel? Archiv lesbar und enthält die Migrationstabelle
    docker exec -i "$CONTAINER" pg_restore --list < "$datei" | grep -q '__EFMigrationsHistory' \
        || { echo "Sicherung unplausibel: $datei"; exit 1; }
else
    [[ -f "$DB" ]] || { echo "keine Datenbank (weder Container $CONTAINER noch $DB)"; exit 0; }
    datei="$ZIEL/$art-$(date +%Y%m%d-%H%M%S).db"
    sqlite3 "$DB" ".backup '$datei'"
    n=$(sqlite3 -readonly "$datei" "SELECT count(*) FROM __EFMigrationsHistory;")
    [[ "$n" -ge 1 ]] || { echo "Sicherung unplausibel: $datei"; exit 1; }
fi

chown "$DIENST:$DIENST" "$datei"; chmod 0640 "$datei"
find "$ZIEL" -maxdepth 1 \( -name 'nacht-*.db' -o -name 'nacht-*.dump' \) -mtime +14 -delete
find "$ZIEL" -maxdepth 1 \( -name 'vor-update-*.db' -o -name 'vor-update-*.dump' \) -mtime +30 -delete
echo "$datei"

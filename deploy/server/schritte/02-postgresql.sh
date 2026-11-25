#!/usr/bin/env bash
# Schritt 02: PostgreSQL 17 für FraktionPerfekt (Umstellung von SQLite, 25.11.2026) – eigener Container, Werkzeuge pg_dump/pg_restore 17 auf dem Host.
# Vor dem ersten Ausrollen einer Version mit PostgreSQL ausführen; danach normal .\deploy\server\deploy.ps1 – der erste Start legt die
# Datenbank neu an. Die SQLite-Datei /var/lib/fraktionperfekt/fraktionperfekt.db (nur Testdaten) wird nicht übernommen und bleibt liegen.
# Start:   ssh -t srvadmin@liebler.iui.hs-osnabrueck.de "sudo bash /tmp/fraktionperfekt-kit/schritte/02-postgresql.sh"
# Rückweg: sudo bash /tmp/fraktionperfekt-kit/schritte/02-zurueck.sh (Container anhalten, Unit und Umgebung von vorher; Daten im Volume bleiben)
#
# - Container „fraktionperfekt-db“ (postgres:17), nur auf 127.0.0.1:$DB_PORT, Daten im Docker-Volume „fraktionperfekt-db“, Neustart automatisch.
#   Eigener Container statt Mitbenutzung von „vibevhs-db“: die Anwendungen bleiben unabhängig (Version, Sicherung, Rückweg).
# - Zufälliges Passwort, nur in /etc/fraktionperfekt/postgres.env (root, 0600) und als Verbindung in der Umgebungsdatei (root:fraktionperfekt, 0640).
# - pg_dump/pg_restore 17 für die Sicherung der Anwendung (läuft als Dienstbenutzer ohne Docker-Rechte): Paket postgresql-client-17
#   (aus apt.postgresql.org; VibeVHS-Schritt 10 richtet es ebenfalls ein, auf liebler am 24.11.2026 schon geschehen).
source "$(dirname "$0")/gemeinsam.sh"
als_root

CONTAINER="$DIENST-db"
PGENV="/etc/$DIENST/postgres.env"

command -v docker >/dev/null || fehler "docker fehlt (auf liebler als snap installiert) – erst Docker einrichten. Nichts geändert."
[[ -d "/etc/$DIENST" && -f "$UMGEBUNG" ]] || fehler "Schritt 01 fehlt (/etc/$DIENST, $UMGEBUNG). Nichts geändert."
if ss -ltn | grep -qE "127\.0\.0\.1:$DB_PORT\b" && ! docker ps --format '{{.Names}}' | grep -qx "$CONTAINER"; then
    fehler "Port $DB_PORT ist schon belegt (nicht von $CONTAINER) – DB_PORT in konfiguration.env ändern. Nichts geändert."
fi

# 1. Passwort (einmalig)
if [[ ! -f "$PGENV" ]]; then
    umask 077
    printf 'POSTGRES_PASSWORD=%s\n' "$(openssl rand -hex 24)" > "$PGENV"
    chmod 0600 "$PGENV"
    ok "Passwort erzeugt: $PGENV"
fi
# shellcheck disable=SC1090
source "$PGENV"

# 2. Container
if docker ps -a --format '{{.Names}}' | grep -qx "$CONTAINER"; then
    docker start "$CONTAINER" >/dev/null
    ok "Container $CONTAINER läuft (vorhanden)"
else
    docker run -d --name "$CONTAINER" --restart unless-stopped \
        -p "127.0.0.1:$DB_PORT:5432" \
        -v "$DIENST-db:/var/lib/postgresql/data" \
        -e POSTGRES_USER="$DIENST" -e POSTGRES_PASSWORD="$POSTGRES_PASSWORD" -e POSTGRES_DB="$DIENST" \
        postgres:17 >/dev/null
    ok "Container $CONTAINER angelegt (postgres:17, 127.0.0.1:$DB_PORT)"
fi
for _ in $(seq 1 60); do docker exec "$CONTAINER" pg_isready -U "$DIENST" >/dev/null 2>&1 && break; sleep 1; done
docker exec "$CONTAINER" pg_isready -U "$DIENST" >/dev/null || fehler "PostgreSQL antwortet nicht – docker logs $CONTAINER"
ok "PostgreSQL bereit: $(docker exec "$CONTAINER" psql -U "$DIENST" -d postgres -tAc 'SHOW server_version')"

# 3. Verbindung für die Anwendung (ersetzt eine frühere Zeile; ganze Zeichenfolge in Anführungszeichen wegen systemd)
sichern "$UMGEBUNG"
sed -i '/^ConnectionStrings__FraktionPerfekt=/d' "$UMGEBUNG"
printf 'ConnectionStrings__FraktionPerfekt=Host=127.0.0.1;Port=%s;Database=%s;Username=%s;Password=%s\n' "$DB_PORT" "$DIENST" "$DIENST" "$POSTGRES_PASSWORD" >> "$UMGEBUNG"
chown "root:$DIENST" "$UMGEBUNG"; chmod 0640 "$UMGEBUNG"
ok "Verbindung in $UMGEBUNG eingetragen"

# 4. Unit (ohne SQLite-Verbindung, mit Sicherungsordner und pg_dump-Pfad) und nächtliche Sicherung auf PostgreSQL
neu=0
if vorlage_einspielen systemd/fraktionperfekt.service "/etc/systemd/system/$DIENST.service"; then neu=1; fi
vorlage_einspielen werkzeuge/sicherung.sh "/usr/local/sbin/$DIENST-sicherung.sh" 0755 || true
if [[ $neu -eq 1 ]]; then systemctl daemon-reload; fi
install -d -o "$DIENST" -g "$DIENST" -m 0750 "$SICHERUNGEN/anwendung"

# 5. pg_dump/pg_restore 17 auf dem Host
if ! [[ -x /usr/lib/postgresql/17/bin/pg_dump ]]; then
    apt-get update -qq
    if ! apt-cache show postgresql-client-17 >/dev/null 2>&1; then
        info "postgresql-client-17 nicht in der Distribution – Paketarchiv apt.postgresql.org einrichten"
        apt-get install -y -qq postgresql-common >/dev/null
        /usr/share/postgresql-common/pgdg/apt.postgresql.org.sh -y >/dev/null
        apt-get update -qq
    fi
    apt-get install -y -qq postgresql-client-17 >/dev/null
fi
/usr/lib/postgresql/17/bin/pg_dump --version | grep -q " 17" || fehler "pg_dump 17 fehlt"
ok "Werkzeuge: $(/usr/lib/postgresql/17/bin/pg_dump --version)"

# 6. Probe als Dienstbenutzer: Verbindung und Sicherung ohne Docker-Rechte
sudo -u "$DIENST" env PGPASSWORD="$POSTGRES_PASSWORD" /usr/lib/postgresql/17/bin/pg_dump -h 127.0.0.1 -p "$DB_PORT" -U "$DIENST" -d "$DIENST" --schema-only >/dev/null \
    && ok "Probe: $DIENST kann sichern" || fehler "Probe-Sicherung als $DIENST fehlgeschlagen"

if [[ -f "$DATEN/fraktionperfekt.db" ]]; then
    info "Die alte SQLite-Datei $DATEN/fraktionperfekt.db (Testdaten) wird nicht übernommen; sie bleibt liegen und kann später weg."
fi
ok "Schritt 02 fertig – jetzt ausrollen: .\\deploy\\server\\deploy.ps1 (der Prüflauf zeigt vorher „Neu“)"

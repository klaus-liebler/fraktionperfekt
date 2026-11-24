#!/usr/bin/env bash
# Neue FraktionPerfekt-Version einspielen (von deploy.ps1 aufgerufen). Die Datenbank wird NIE übertragen oder ersetzt: Sie liegt in
# /var/lib/fraktionperfekt, ausgetauscht wird nur /opt/fraktionperfekt. Vorher Sicherung der Datenbank, danach Gesundheitsprüfung;
# antwortet die neue Version nicht, kommt die vorige automatisch zurück. Migrationen laufen beim Start der Anwendung.
# Aufruf: sudo bash /tmp/fraktionperfekt-kit/schritte/ausrollen.sh [--nur-pruefen] /tmp/fraktionperfekt.tar.gz
# Rückweg von Hand: sudo bash /tmp/fraktionperfekt-kit/schritte/ausrollen.sh --zurueck
#
# Ablauf (seit 25.11.2026 „mitdenkend“, Muster wie VibeVHS; Datenbank PostgreSQL im Container fraktionperfekt-db, Schritt 02):
#   1. Prüflauf: Die NEUE Version liest als Dienstbenutzer mit der Umgebung des Dienstes die Migrationstabelle jeder Datenbank
#      (FraktionPerfekt.Web --datenbankstand, schreibgeschützt) und meldet Aktuell / Neu / Migrierbar (welche) / Fremd / NichtLesbar –
#      solange die alte Version noch läuft. „Fremd“ (die Datenbank kennt Migrationen, die die neue Version nicht hat: ältere Version
#      oder neu erzeugte Initial-Migration) und „NichtLesbar“ brechen ab, bevor etwas geändert ist.
#   2. Sicherung, Austausch, Start (Migrationen laufen beim Start).
#   3. Warten auf /gesund mit Blick auf den Prozess (endet er oder startet systemd ihn neu, wird nicht weiter gewartet; Fortschritt alle 10 s).
#   4. Scheitert der Start: Log deuten (bekannte Meldungen → Ursache), Datenbank aus der Sicherung zurück, WENN Migrationen anstanden
#      (sonst passte sie nicht mehr zur vorigen Version), dann vorige Version zurück.
#   5. Läuft die neue Version, nennt es Fehlermeldungen (ERR/FTL) aus dem Start.
source "$(dirname "$0")/gemeinsam.sh"
source "$(dirname "$0")/liebler-dotnet.sh"
als_root

CONTAINER="$DIENST-db"                   # PostgreSQL (Schritt 02)
psql_admin() { docker exec "$CONTAINER" psql -U "$DIENST" -d postgres -v ON_ERROR_STOP=1 -tAc "$1"; }
dienst() { systemctl show "$DIENST" -p "$1" --value; }

# Prüflauf der Version in $1 als Dienstbenutzer, mit Umgebung und Umgebungsdatei des Dienstes; liest nur.
datenbankstand() {
    systemd-run --quiet --wait --pipe --collect -p User="$DIENST" -p Group="$DIENST" -p WorkingDirectory="$1" -p RuntimeMaxSec=120 \
        -p EnvironmentFile=-"$UMGEBUNG" -p "Environment=$(dienst Environment)" \
        "$1/FraktionPerfekt.Web" --datenbankstand
}

# Bekannte Meldungen im Startlog → Ursache und nächster Schritt (Text auf stdin).
deuten() {
    local log; log=$(cat)
    local -a hinweise=()
    [[ "$log" =~ (__EFMigrationsHistory|already\ exists|duplicate\ column|no\ such\ (table|column)) ]] \
        && hinweise+=("Migration passt nicht zur Datenbank → Migrationen prüfen; „Initial“ nie neu erzeugen (docs/deploy.md), gegen Kopie einer Server-Sicherung testen")
    [[ "$log" =~ (Failed\ to\ connect\ to\ 127\.0\.0\.1|Connection\ refused) ]] && hinweise+=("PostgreSQL nicht erreichbar → sudo docker ps -a | grep $CONTAINER; sudo docker start $CONTAINER (Schritt 02)")
    [[ "$log" == *"password authentication failed"* ]] && hinweise+=("Anmeldung an PostgreSQL abgelehnt → ConnectionStrings__FraktionPerfekt in $UMGEBUNG (Schritt 02 setzt sie)")
    [[ "$log" == *"ConnectionStrings:FraktionPerfekt"* ]] && hinweise+=("Verbindung fehlt oder ist unvollständig → $UMGEBUNG (Schritt 02)")
    [[ "$log" =~ (Access\ to\ the\ path|Permission\ denied|UnauthorizedAccess) ]] \
        && hinweise+=("Rechte → $DATEN, $LOGS und $SICHERUNGEN müssen $DIENST gehören (Schritt 01/02)")
    [[ "$log" =~ (address\ already\ in\ use|Failed\ to\ bind) ]] && hinweise+=("Port $PORT belegt → sudo ss -ltnp | grep $PORT")
    [[ "$log" =~ (You\ must\ install|framework\ was\ not\ found|Microsoft\.AspNetCore\.App) ]] \
        && hinweise+=("ASP.NET-Core-Runtime fehlt oder passt nicht → deploy.ps1 -MitRuntime oder Runtime einrichten (liebler-dotnet.sh)")
    [[ "$log" == *"TestanmeldungErlaubt"* ]] && hinweise+=("Anmeldung__TestanmeldungErlaubt fehlt in $UMGEBUNG (docs/deploy.md)")
    [[ "$log" =~ (OutOfMemory|oom-kill|Killed) ]] && hinweise+=("Speicher knapp → free -m")
    [[ "$log" == *"status=203/EXEC"* ]] && hinweise+=("Programm nicht ausführbar → Archiv beschädigt oder falsche Plattform (linux-x64)")
    [[ "$log" == *"Unhandled exception"* ]] && hinweise+=("Absturz beim Start → erste Ausnahme im Log oben lesen")
    if (( ${#hinweise[@]} )); then
        for h in "${hinweise[@]}"; do warn "Ursache: $h"; done
    else
        warn "Keine bekannte Meldung erkannt – letzte Fehlerzeilen:"
        grep -E '(FTL|ERR)\]|Exception|exited' <<<"$log" | tail -n 8 | sed 's/^/   /' || true
    fi
}

warten_auf_start() {   # $1 = Sekunden, $2 = Startzeit (epoch), $3 = Neustarts vor dem Start
    local letzte="" i zeile
    for (( i = 1; i <= $1; i++ )); do
        curl -fsS -o /dev/null "$GESUND" && return 0
        if [[ "$(dienst ActiveState)" =~ ^(failed|inactive)$ || "$(dienst SubState)" == "auto-restart" ]] || (( $(dienst NRestarts) > $3 )); then
            warn "Der Dienst hat sich nach ${i} s beendet ($(dienst ActiveState)/$(dienst SubState), Exitcode $(dienst ExecMainStatus)) – warte nicht weiter."
            return 1
        fi
        if (( i % 10 == 0 )); then
            zeile=$(journalctl -u "$DIENST" --since "@$2" -n 1 -o cat --no-pager 2>/dev/null || true)
            [[ -n "$zeile" && "$zeile" != "$letzte" ]] && info "  ${i} s: ${zeile:0:160}"
            letzte=$zeile
        fi
        sleep 1
    done
    warn "Keine Antwort von /gesund nach $1 s."
    return 1
}

nur_pruefen=0
if [[ "${1:-}" == "--nur-pruefen" ]]; then nur_pruefen=1; shift; fi

if [[ "${1:-}" == "--zurueck" ]]; then
    [[ -d "$PROGRAMM.vorher" ]] || fehler "Keine vorige Version vorhanden."
    systemctl stop "$DIENST"
    rm -rf "$PROGRAMM.defekt" && mv "$PROGRAMM" "$PROGRAMM.defekt" && mv "$PROGRAMM.vorher" "$PROGRAMM"
    n0=$(dienst NRestarts); start=$(date +%s)
    if systemctl start "$DIENST" && warten_auf_start 120 "$start" "$n0"; then
        ok "vorige Version läuft wieder"
    else
        journalctl -u "$DIENST" --since "@$start" --no-pager -o cat | deuten
        fehler "auch die vorige Version startet nicht – journalctl -u $DIENST"
    fi
    exit 0
fi

# Voraussetzungen aus Schritt 01 – sonst vor jeder Änderung abbrechen
id "$DIENST" >/dev/null 2>&1 && [[ -f "/etc/systemd/system/$DIENST.service" && -d "$DATEN" && -d "$SICHERUNGEN" ]] \
    || fehler "Schritt 01 fehlt (Dienstbenutzer, $DATEN, $DIENST.service) – erst einrichten, dann erneut ausrollen. Nichts geändert."
# Ohne echte Anmeldung nie ohne Zugangspasswort
zugangsschutz_aktiv || fehler "Zugangspasswort nicht aktiv ($HTPASSWD, include in $NGINX_SITE) – Schritt 01 ausführen. Nichts geändert."
grep -qE '^\s*Anmeldung__TestanmeldungErlaubt=true' "$UMGEBUNG" \
    || fehler "In $UMGEBUNG fehlt die bewusste Entscheidung Anmeldung__TestanmeldungErlaubt=true (siehe docs/deploy.md). Nichts geändert."
# PostgreSQL (seit 25.11.2026): Container und Verbindung aus Schritt 02
grep -qE '^ConnectionStrings__FraktionPerfekt=Host=' "$UMGEBUNG" && docker exec "$CONTAINER" pg_isready -U "$DIENST" >/dev/null 2>&1 \
    || fehler "Schritt 02 fehlt oder Container $CONTAINER läuft nicht (PostgreSQL) – sudo docker start $CONTAINER bzw. Schritt 02, dann erneut ausrollen. Nichts geändert."

archiv="${1:?Pfad zum Archiv fehlt}"
[[ -f "$archiv" ]] || fehler "Archiv $archiv fehlt"
neu=$(mktemp -d "$PROGRAMM.neu.XXXX")
trap '[[ -n "${neu:-}" && -d "$neu" ]] && rm -rf "$neu"' EXIT
tar -xzf "$archiv" -C "$neu" --strip-components=1
[[ -f "$neu/FraktionPerfekt.Web" ]] || fehler "Archiv enthält kein FraktionPerfekt.Web"
# Framework-abhängiges Paket: passende gemeinsame Runtime vorhanden? – sonst nichts ändern
dotnet_pruefen "$neu" "FraktionPerfekt.Web" || fehler "Ausrollen abgebrochen: Runtime fehlt (siehe oben). Nichts geändert."
# Sicherheitsnetz: Daten gehören nie ins Programm (würden sonst mit ausgerollt)
if find "$neu" \( -name '*.db' -o -name '*.db-wal' -o -name '*.db-shm' -o -path '*/data/*' \) | grep -q .; then
    fehler "Archiv enthält Datenbank- oder data-Dateien – abgebrochen, nichts geändert."
fi
# Unter Windows gebaute Archive tragen keine Unix-Rechte: Rechte hier festlegen
chown -R root:root "$neu"
find "$neu" -type d -exec chmod 755 {} +
find "$neu" -type f -exec chmod 644 {} +
chmod 755 "$neu/FraktionPerfekt.Web"
if [[ -f "$neu/createdump" ]]; then chmod 755 "$neu/createdump"; fi

# 1. Prüflauf der neuen Version (die laufende bleibt unberührt)
info "Prüflauf der neuen Version: Was würde ein Start mit den Datenbanken tun?"
set +e; stand=$(datenbankstand "$neu" 2>&1); code=$?; set -e
zeilen=$(grep '^DATENBANKSTAND|' <<<"$stand" || true)
migrationen=0
while IFS='|' read -r _ mandant datei zustand eingespielt offen hinweis; do
    [[ -z "$mandant" ]] && continue
    [[ "$zustand" == "Migrierbar" || "$zustand" == "Neu" ]] && migrationen=1
    printf '   %-12s %-12s %s\n' "$mandant" "$zustand" "$hinweis"
done <<<"$zeilen"
case "$code" in
    0) if (( migrationen )); then ok "Datenbanken passen – der Start spielt neue Migrationen ein (Sicherung kommt vorher)"
       else ok "Datenbanken passen zur neuen Version"; fi ;;
    3) fehler "Die Datenbank kennt Migrationen, die die neue Version nicht hat (siehe oben) – ältere Version oder neu erzeugte Initial-Migration? Nichts geändert." ;;
    5) fehler "Die neue Version kann die Datenbank nicht lesen (siehe Hinweis oben; Rechte, Pfad). Nichts geändert." ;;
    *) [[ -z "$zeilen" ]] && tail -n 20 <<<"$stand" | sed 's/^/   /'
       deuten <<<"$stand"
       fehler "Prüflauf der neuen Version scheitert (Exitcode $code) – sie würde so auch nicht starten. Nichts geändert." ;;
esac
if (( nur_pruefen )); then
    ok "Nur geprüft – nichts geändert."
    exit 0
fi

# 2. Datenbank vor dem Update sichern (Migrationen laufen beim Start): pg_dump
sicherung=""
if sicherung=$("/usr/local/sbin/$DIENST-sicherung.sh" vor-update) && [[ -f "$sicherung" ]]; then
    ok "Datenbank gesichert: $sicherung"
elif [[ -n "$sicherung" && ! -f "$sicherung" ]]; then
    info "$sicherung"; sicherung=""
else
    fehler "Sicherung fehlgeschlagen – nichts geändert."
fi

systemctl stop "$DIENST" 2>/dev/null || true
rm -rf "$PROGRAMM.vorher"
if [[ -d "$PROGRAMM" ]]; then mv "$PROGRAMM" "$PROGRAMM.vorher"; fi
mv "$neu" "$PROGRAMM"; neu=""

# 3. Start und Warten mit Blick auf den Prozess
n0=$(dienst NRestarts)
start=$(date +%s)
systemctl start "$DIENST"
if warten_auf_start 120 "$start" "$n0"; then
    ok "neue Version läuft nach $(( $(date +%s) - start )) s · $(curl -fsS "$GESUND")"
    rm -f "$archiv"
    fehlerzeilen=$(journalctl -u "$DIENST" --since "@$start" --no-pager -o cat 2>/dev/null | grep -E '(FTL|ERR)\]' || true)
    if [[ -n "$fehlerzeilen" ]]; then
        warn "$(wc -l <<<"$fehlerzeilen") Fehlermeldung(en) seit dem Start (die Anwendung läuft trotzdem):"
        head -n 5 <<<"$fehlerzeilen" | cut -c1-200 | sed 's/^/   /'
    fi
else
    # 4. Log deuten, Datenbank zurück (falls migriert wurde), vorige Version zurück
    startlog=$(journalctl -u "$DIENST" --since "@$start" --no-pager -o cat 2>/dev/null || true)
    tail -n 25 <<<"$startlog" | cut -c1-220 | sed 's/^/   /'
    deuten <<<"$startlog"
    systemctl stop "$DIENST"
    ts=$(date +%Y%m%d_%H%M%S)
    if (( migrationen )) && [[ "$sicherung" == *.dump && -f "$sicherung" ]]; then
        # Migrationen gelaufen: Datenbank aus der Sicherung von eben zurück (die teilweise migrierte bleibt beiseitegelegt)
        psql_admin "SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = '$DIENST'" >/dev/null || true
        psql_admin "ALTER DATABASE \"$DIENST\" RENAME TO \"${DIENST}_defekt_$ts\"" >/dev/null
        psql_admin "CREATE DATABASE \"$DIENST\"" >/dev/null
        docker exec -i "$CONTAINER" pg_restore -U "$DIENST" -d "$DIENST" --no-owner --exit-on-error < "$sicherung" \
            && ok "Datenbank aus der Sicherung zurückgelegt (Stand vor den Migrationen; die teilweise migrierte heißt ${DIENST}_defekt_$ts)" \
            || warn "Zurückspielen gescheitert – Sicherung liegt in $sicherung, teilweise migrierte Datenbank ${DIENST}_defekt_$ts"
    fi
    bash "$0" --zurueck || true
    fehler "Ausrollen fehlgeschlagen (vorige Version läuft wieder; Datenbank-Sicherung in $SICHERUNGEN)."
fi

#!/usr/bin/env bash
# Rückweg zu Schritt 02: Container „fraktionperfekt-db“ anhalten, Umgebung und Unit aus der letzten Sicherung von Schritt 02 zurück.
# Die Daten im Volume „fraktionperfekt-db“ bleiben erhalten. Eine ältere SQLite-Version danach mit „ausrollen.sh --zurueck“ zurückholen
# (sie findet ihre unveränderte Datei /var/lib/fraktionperfekt/fraktionperfekt.db wieder).
# Start: sudo bash /tmp/fraktionperfekt-kit/schritte/02-zurueck.sh
source "$(dirname "$0")/gemeinsam.sh"
als_root

letzte=$(ls -1d /root/"$DIENST"-sicherung/*-02-postgresql 2>/dev/null | tail -1 || true)
[[ -n "$letzte" ]] || fehler "Keine Sicherung von Schritt 02 gefunden."
systemctl stop "$DIENST" 2>/dev/null || true
docker stop "$DIENST-db" >/dev/null 2>&1 && ok "Container $DIENST-db angehalten" || warn "Container $DIENST-db lief nicht"
for f in "$UMGEBUNG" "/etc/systemd/system/$DIENST.service"; do
    if [[ -f "$letzte$f" ]]; then cp -a "$letzte$f" "$f" && ok "zurück: $f"; fi
done
systemctl daemon-reload
ok "Rückweg fertig – vorige Version: sudo bash /tmp/$DIENST-kit/schritte/ausrollen.sh --zurueck"

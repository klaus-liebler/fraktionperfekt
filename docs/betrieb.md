# Betrieb: Sicherung und Wiederherstellung

Übernommen aus VhsPerfekt, angepasst auf FraktionPerfekt.

## Datensicherung (PostgreSQL, seit 25.11.2026)

- Täglich um **01:30 Uhr** (`Sicherung:Zeitplan`, Quartz-Cron) sichert FraktionPerfekt die Datenbank mit **`pg_dump`** im Archivformat.
  Die Sicherung ist konsistent, auch während jemand arbeitet. Werkzeuge: `Sicherung:PgBin` (Server: `/usr/lib/postgresql/17/bin`) oder
  `Sicherung:Werkzeug=docker` (im Container `Sicherung:Container`, Standard `fraktionperfekt-db-1` – so in der Entwicklung und in Tests).
- Ziel ist `Sicherung:Ordner` (Standard: `data/sicherung` im Programmordner; Server: `/var/backups/fraktionperfekt/anwendung`). Je
  Sicherung entstehen `fraktionperfekt-JJJJMMTT-HHMMSS.dump` und eine `.json` mit **SHA-256**, Größe, Migrationsstand und Testergebnis.
- Direkt danach läuft der **Wiederherstellungstest**:
  - Prüfsumme vergleichen.
  - Sicherung mit `pg_restore` in eine **Wegwerf-Datenbank** auf demselben Server zurückspielen.
  - Migrationsstand mit der laufenden Datenbank vergleichen.
  - Zeilen der Kerntabellen zählen (Personen, Gremien, Mitgliedschaften, Termine, Abwesenheiten, Vertretungsfälle, Protokoll).
  - Wegwerf-Datenbank löschen.

  Das Ergebnis steht im Protokoll und auf der Seite **Betrieb und Sicherung** (`/betrieb`, nur Administration). Dort
  gibt es auch „Jetzt sichern“ und „Erneut prüfen“.
- Es bleiben die letzten `Sicherung:Behalten` Sicherungen (Standard 14). `Sicherung:Aktiv=false` schaltet den Job ab.
- Auf dem Server sichert zusätzlich `fraktionperfekt-sicherung.timer` (01:45 Uhr, `pg_dump` im Container) nach `/var/backups/fraktionperfekt`.
- **Wichtig:** Der Sicherungsordner liegt standardmäßig auf demselben Datenträger. Für echten Schutz den Ordner auf ein
  anderes Laufwerk legen oder von einer Dateisicherung erfassen lassen. Das Konzept verlangt tägliche, verschlüsselte
  Backups an einem zweiten Ort.

## Wiederherstellung im Notfall

1. Anwendung beenden.
2. Auf der Seite **Betrieb und Sicherung** die jüngste Sicherung mit „ok“ wählen (oder „Erneut prüfen“).
3. Prüfsumme vergleichen: `Get-FileHash fraktionperfekt-….dump -Algorithm SHA256` (bzw. `sha256sum`) muss dem Wert in der `.json` entsprechen.
4. Die laufende Datenbank umbenennen (`ALTER DATABASE fraktionperfekt RENAME TO fraktionperfekt_defekt`), eine leere anlegen
   (`createdb fraktionperfekt`) und die Sicherung zurückspielen (`pg_restore -d fraktionperfekt --no-owner <sicherung>.dump`).
5. Anwendung starten. Ist die Sicherung älter, laufen die Migrationen beim Start automatisch nach.
6. Im Protokoll vermerken, was verloren ist (Zeitraum seit der Sicherung). Den Postausgang prüfen: Vertretungsanfragen
   aus diesem Zeitraum gegebenenfalls neu anstoßen.

## Hintergrundjobs (Quartz)

| Job | Takt |
|---|---|
| Postausgang zustellen | alle 15 s (`Postausgang:TaktSekunden`) |
| Vertretungsfristen prüfen (weitergeben, eskalieren, abschließen) | alle 5 min |
| RIS-Abgleich | täglich 02:30 |
| Sicherung mit Wiederherstellungstest | täglich 01:30 (`Sicherung:Zeitplan`) |

`Hintergrundjobs:Aktiv=false` schaltet alle Jobs ab (für Tests).

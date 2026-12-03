# Bereitstellung auf dem Webserver (Testsystem)

> **Seit 01.12.2026: ein Aufruf für Erstinstallation und Update.** `deploy.ps1 -Server <ziel>` ist Pflicht; der Lauf lädt das Kit
> einmal hoch, prüft auf dem Server umfassend vor (ändert nichts), zeigt den Plan und setzt ihn nach „ja“ um – Einrichten und
> Datenbank-Container nur, wenn sie fehlen. Trockenlauf: `-NurPruefen`; Tests nur noch mit `-Tests`. Alle Optionen:
> [`extern/webkern/deploy/server/README.md`](../extern/webkern/deploy/server/README.md) bzw. `Get-Help .\extern\webkern\deploy\server\deploy.ps1 -Detailed`.

Ziel: **https://liebler.iui.hs-osnabrueck.de/fraktionperfekt/** auf demselben Server wie VhsPerfekt, ProfOMat und Podium. Ausgerollt wird
mit dem **gemeinsamen Deploy-Kit** aus webkern (Submodul `extern/webkern`, Beschreibung:
[`extern/webkern/deploy/server/README.md`](../extern/webkern/deploy/server/README.md)); FraktionPerfekt-eigen sind nur `konfiguration.env`, `umgebung.kit`,
`umgebung.beispiel` und `nginx/locations.conf`. Drei Betriebsarten (framework-abhängig mit der gemeinsamen ASP.NET-Core-Runtime 11,
self-contained, Docker), Datenbank PostgreSQL 17 im eigenen Container, nginx davor mit Zugangspasswort.

| | FraktionPerfekt |
|---|---|
| Pfad | `/fraktionperfekt` |
| Kestrel bzw. Container | `127.0.0.1:5081` (VhsPerfekt 5080, ProfOMat 5082, Podium 5090) |
| Programm | `/opt/fraktionperfekt` (vorige Version: `/opt/fraktionperfekt.vorher`); Docker: `/opt/fraktionperfekt-docker/compose.yml` |
| Datenbank | Container `fraktionperfekt-db` (postgres:17), nur `127.0.0.1:5442`; je Mandant bzw. Übungsinstanz eine Datenbank |
| Daten | `/var/lib/fraktionperfekt` (`dateien/`, `schluessel/` – beide mitgesichert) |
| Sicherungen | `/var/backups/fraktionperfekt` (pg_dump mit Rücksicherungsprobe, vor jedem Update und nachts; dazu `anwendung/` aus der App) |
| Umgebung | `/etc/fraktionperfekt/fraktionperfekt.env` (root:fraktionperfekt 0640), `/etc/fraktionperfekt/postgres.env` (0600) |
| Zugangspasswort | `/etc/nginx/fraktionperfekt.htpasswd` (Benutzer `fraktion-test`) |
| Schema | EF-Migrationen beim Start; Vorabprüfung `FraktionPerfekt.Web --datenbankstand` |

## Sicherheitsstand – bitte zuerst lesen

- **Anmeldung** (seit 11/2026): ASP.NET Core Identity – Passwort + zweiter Faktor (Pflicht für Administration, Vorstand, Kassier),
  Passkeys, auf Wunsch SAML/OIDC eines Identitätsdienstes. Die Klick-Anmeldung („Übungszugang“) gibt es auf dem Server nur noch in
  der Übungsinstanz; `Anmeldung__TestanmeldungErlaubt=true` in der Umgebungsdatei bricht das Ausrollen ab.
- **Erster Zugang:** Nach dem ersten Ausrollen mit der neuen Anmeldung einen Zugangslink für eine Person der Administration erzeugen
  (siehe unten), Passwort setzen, zweiten Faktor einrichten; weitere Zugänge unter **Zugänge**.
- **Zugangspasswort** (nginx Basic Auth) bleibt vorerst davor, weil die **Demodaten** echte Namen der Fraktion und die echten
  Mailadressen des Vorstands enthalten (alle Vorgänge erfunden; der Postausgang verschickt mit Demodaten nichts). Ohne Demodaten
  können die `auth_basic`-Zeilen in `nginx/locations.conf` entfallen. Ohne Passwort erreichbar sind die Kalender-Abos (Token in der
  Adresse) und `/gesund` (nur „ok“).
- **Vor echtem Betrieb fehlt:** Import der echten Personen ohne Demodaten, ein echter Mailkanal, Löschkonzept für Testdaten.

## Erstinstallation (neuer Server)

Voraussetzung: nginx mit TLS-Server-Block (`NGINX_SITE`), Docker, ASP.NET-Core-Runtime 11 (für `framework`), `apache2-utils`.

```powershell
.\deploy\server\deploy.ps1 -Server <ziel> -Schritt einrichten    # Benutzer, Verzeichnisse, Unit, Sicherung, nginx-Einbindung
.\deploy\server\deploy.ps1 -Server <ziel> -Schritt postgresql    # Datenbank-Container, Passwort, Verbindung
ssh -t liebler "sudo htpasswd -cB /etc/nginx/fraktionperfekt.htpasswd fraktion-test"   # Zugangspasswort (solange Demodaten)
.\deploy\server\deploy.ps1 -Server <ziel>                        # testen, bauen, hochladen, einspielen
```

**Ersten Zugang erzeugen** (Kennung einer Person mit Rolle Administration; der Link gilt einmal, einige Tage):

```bash
sudo -u fraktionperfekt bash -c 'set -a; . /etc/fraktionperfekt/fraktionperfekt.env; cd /opt/fraktionperfekt; \
  ASPNETCORE_ENVIRONMENT=Testsystem PathBase=/fraktionperfekt Fraktion__OeffentlicheAdresse=https://liebler.iui.hs-osnabrueck.de/fraktionperfekt/ \
  Speicher__Schluessel=/var/lib/fraktionperfekt/schluessel ./FraktionPerfekt.Web --zugangslink <kennung>'
```

## Umstellung auf das gemeinsame Kit (11/2026, einmalig auf liebler)

Der Server lief mit dem früheren Kit (Schritte `01`/`02`). Das neue Kit übernimmt vorhandene Unit, Container `fraktionperfekt-db`,
Volume und Umgebungsdatei; es ergänzt nur (Drop-in, eigene nginx-Dateien):

```powershell
.\deploy\server\deploy.ps1 -Server <ziel> -Schritt einrichten    # neue Sicherung mit Rücksicherungsprobe, Prüferkonto-Werkzeug, Unit-Ergänzungen
.\deploy\server\deploy.ps1 -Server <ziel> -Schritt postgresql    # übernimmt den Container, verbindet ihn mit dem Netz fraktionperfekt-netz
.\deploy\server\deploy.ps1 -Server <ziel> -NurPruefen               # Trockenlauf
.\deploy\server\deploy.ps1 -Server <ziel>                        # ausrollen (Migration „Anmeldung“ legt die Identity-Tabellen an)
```

Danach `Anmeldung__TestanmeldungErlaubt=true` aus `/etc/fraktionperfekt/fraktionperfekt.env` entfernen (das Kit bricht sonst ab) und
den ersten Zugang erzeugen (oben). Die alte Datei `/etc/nginx/snippets/fraktionperfekt-ohne-passwort.conf` wird nicht mehr eingebunden
und kann weg.

## Update

```powershell
.\deploy\server\deploy.ps1 -Server <ziel> -NurPruefen          # Trockenlauf: bauen, hochladen, auf dem Server alles prüfen – ändert nichts
.\deploy\server\deploy.ps1 -Server <ziel>                   # Tests, Build, Upload, Einspielen mit Startbeobachtung
.\deploy\server\deploy.ps1 -Server <ziel> -Modus docker     # dasselbe als Container
.\deploy\server\deploy.ps1 -Server <ziel> -Zurueck          # letzten Lauf zurücknehmen (Programm, Konfiguration, Datenbanken)
.\deploy\server\deploy.ps1 -Server <ziel> -Neustart         # nach Änderungen an /etc/fraktionperfekt/fraktionperfekt.env
```

Ablauf, Prüfungen, Konfigurationsabgleich, Rückweg und Betriebsarten: [`extern/webkern/deploy/server/README.md`](../extern/webkern/deploy/server/README.md). Der
Prüflauf zeigt je Mandant, ob neue Migrationen anstehen; eine Datenbank mit Migrationen, die das Paket nicht kennt (ältere Version),
bricht vor jeder Änderung ab (Exitcode 4). Simulation des Kits: `extern/webkern/deploy/test/simulation.sh` (48 Prüfungen, echtes PostgreSQL).

## Sicherung und Rücksicherung

- Nachts (`fraktionperfekt-sicherung.timer`, Kit) und vor jedem Update: `pg_dump` jeder Datenbank des Containers (Mandanten und
  Übungsinstanzen), jede in eine Wegwerf-Datenbank zurückgespielt (Rücksicherungsprobe), dazu `schluessel/` und `dateien/` als tar.gz;
  Aufbewahrung 14 Tage (vor Updates 30 Tage). Zusätzlich die Sicherung der Anwendung (Seite `/betrieb`) in
  `/var/backups/fraktionperfekt/anwendung`.
- Rücksicherung: `sudo systemctl stop fraktionperfekt` →
  `sudo docker exec fraktionperfekt-db psql -U fraktionperfekt -d postgres -c 'ALTER DATABASE fraktionperfekt RENAME TO fraktionperfekt_defekt'` →
  `sudo docker exec fraktionperfekt-db createdb -U fraktionperfekt fraktionperfekt` →
  `sudo docker exec -i fraktionperfekt-db pg_restore -U fraktionperfekt -d fraktionperfekt --no-owner < /var/backups/fraktionperfekt/<sicherung>.dump` →
  `sudo systemctl start fraktionperfekt`.
- Letzten Lauf zurück (Programm, Konfiguration, ggf. Datenbanken): `.\deploy\server\deploy.ps1 -Server <ziel> -Zurueck`.
- Alles aus (Daten bleiben): `.\deploy\server\deploy.ps1 -Server <ziel> -Schritt einrichten-zurueck`.

## Betriebsdetails

- **Pfad-Basis:** `PathBase=/fraktionperfekt` (Unit). Die Anwendung setzt `<base href>`, Routing läuft nach der Pfad-Basis; der
  Service Worker ermittelt die Basis aus seinem Geltungsbereich (Cache-Version `fp-huelle-v3`, das Spiel wird nie gecacht).
- **Geführte Touren** auf der Hilfeseite: Schalter `Abnahmemodus:Aktiv`, Standard **an**. Sie arbeiten mit Demodaten und Testanmeldung (Kontowechsel) – vor dem Echtbetrieb ausschalten (`Abnahmemodus__Aktiv=false` in der Umgebungsdatei) oder überarbeiten (siehe `docs/konzept.md`).
- **Proxy:** `ReverseProxy__Aktiv=true`, Weiterleitungs-Header nur von Loopback und nur für den eigenen Host.
- **Data-Protection-Schlüssel** (Anmelde-Cookies) in `/var/lib/fraktionperfekt/schluessel` (0700, nur der Dienst); neue Dateien des
  Dienstes entstehen mit `UMask=0027`.
- **Zeitzone:** Die Anwendung rechnet mit der Zeitzone des Mandanten (`Mandant:Zeitzone`, Europe/Berlin) und speichert UTC – die
  Serverzeitzone ist egal, die Uhr muss stimmen (`timedatectl`, das Kit warnt sonst).
- **Mandanten:** vorbereitet über den Hostnamen (`Mandant__Hosts__0` aus der Unit; weitere Mandanten als `Mandanten__N__…` in der
  Umgebungsdatei, jeweils mit eigener Datenbank).
- **Datenbank von Hand:** `sudo docker exec -it fraktionperfekt-db psql -U fraktionperfekt` – alle Spalten haben lesbare Typen (uuid,
  date, timestamptz), die Collation `DIN5007_2` ist eine ICU-Collation des Servers und funktioniert auch dort.

## Übungsinstanz (seit 24.11.2026)

Eine Übungsinstanz ist ein zweiter Mandant im selben Prozess mit eigener Datenbank und eigenem Host. Beispiel für
`/etc/fraktionperfekt/appsettings.Testsystem.json` (Hosts anpassen; nginx muss beide Namen an die Anwendung weiterreichen):

```json
"Mandanten": [
  { "Kennung": "greven", "Name": "CDU-Fraktion Greven", "Zusatz": "im Rat der Stadt Greven", "Hosts": [ "fraktion.example.de" ] },
  { "Kennung": "uebung", "Name": "CDU-Fraktion Greven (Übung)", "Uebung": true,
    "Datenbank": "fraktionperfekt_uebung", "Hosts": [ "uebung.example.de" ] }
]
```

Beim Start wird eine leere Übungsdatenbank mit frischen Demodaten gefüllt; **Übung zurücksetzen** steht auf der Hilfeseite der Übungsinstanz
(Administration, Vorstand). Dort sind Touren und Testanmeldung an und Mails gesperrt; im Echtbetrieb sind die Touren dann aus.
`Anmeldung__TestanmeldungNurInUebung=true` schaltet die Testanmeldung im Echtbetrieb ab – erst setzen, wenn es eine echte Anmeldung gibt.
Die tägliche Sicherung betrifft nur die Hauptdatenbank; die Übungsdatenbank braucht keine.

## Spiel öffentlich unter /grevensgral (seit 01.12.2026)

Das Spiel aus `src/FraktionPerfekt.Web/Spiel3d` ist rein statisch und läuft auch ohne die Anwendung. `.\deploy\grevensgral\ausrollen.ps1 -Server liebler`
packt es (mit `data-eigenstaendig`, also ohne „Zurück zu FraktionPerfekt“), legt es nach `/var/www/grevensgral` (vorige Fassung:
`/var/www/grevensgral.vorher`) und bindet `/etc/nginx/liebler.d/grevensgral.conf` ohne Zugangspasswort ein:
**https://liebler.iui.hs-osnabrueck.de/grevensgral/**. Fragt einmal nach dem sudo-Passwort; nach Änderungen am Spiel einfach erneut aufrufen.

# Bereitstellung

FraktionPerfekt läuft auf einem Linux-Server hinter nginx als Reverse Proxy. Ausgerollt wird mit dem **Deploy-Kit aus webkern**
(Submodul `extern/webkern`, Beschreibung und Vertrag: [`extern/webkern/deploy/server/README.md`](../extern/webkern/deploy/server/README.md)).
Ausführlich (Sicherheitsstand, erster Zugang, Übungsinstanz): [`docs/deploy.md`](../docs/deploy.md).

- `server/deploy.ps1` – ruft das Kit auf (alle Optionen: `Get-Help .\extern\webkern\deploy\server\deploy.ps1 -Detailed`)
- FraktionPerfekt-eigen: `server/konfiguration.env`, `server/umgebung.kit`, `server/umgebung.beispiel`, `server/nginx/locations.conf`
- Werte des eigenen Servers: `server/konfiguration.lokal.env` (nicht im Repository, Vorlage im Kit: `konfiguration.lokal.env.beispiel`)
- Simulation des Kits ohne Server: `extern/webkern/deploy/test/simulation.sh` (Aufruf im README des Kits)
- `docker-compose.yml` – PostgreSQL 17 für Entwicklung und Tests (`127.0.0.1:5442`)

Datenbank und Schlüssel werden **nie** übertragen. Geheimnisse (Passwörter, Schlüssel, SAML/OIDC-Geheimnisse) stehen nie im
Repository, sondern nur auf dem Server (`/etc/fraktionperfekt/fraktionperfekt.env`, `/etc/nginx/fraktionperfekt.htpasswd`).

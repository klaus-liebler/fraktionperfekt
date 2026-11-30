# Bereitstellung

Testsystem auf **https://liebler.iui.hs-osnabrueck.de/fraktionperfekt** – derselbe Server wie VhsPerfekt, ProfOMat und Podium.

- `server/` – **gemeinsames Deploy-Kit** der vier Systeme (ProfOMat, FraktionPerfekt, VhsPerfekt, SchulPerfekt), beschrieben in
  [`server/README.md`](server/README.md); FraktionPerfekt-eigen sind `konfiguration.env`, `umgebung.kit`, `umgebung.beispiel`,
  `nginx/locations.conf`. Kit-Dateien nie hier allein ändern: `server/kit-abgleich.ps1`.
- `test/` – Simulation des Kits ohne Server (echtes PostgreSQL im Wegwerf-Container)
- `docker-compose.yml` – PostgreSQL 17 für Entwicklung und Tests (`127.0.0.1:5442`)

Ausführlich (Sicherheitsstand, erster Zugang, Umstellung auf das Kit, Übungsinstanz): [`docs/deploy.md`](../docs/deploy.md).
Datenbank und Schlüssel werden **nie** übertragen; Geheimnisse und Schalter stehen nur auf dem Server
(`/etc/fraktionperfekt/fraktionperfekt.env`, `/etc/nginx/fraktionperfekt.htpasswd`).

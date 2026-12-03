# FraktionPerfekt – Sicherheit und Betrieb

> **Für Technik, Datenschutz und IT-Betrieb.** Zielbild, Anforderungen und Präsentation stehen gemeinsam für alle Systeme auf
> Basis von webkern:
> [Präsentation (PDF)](https://github.com/klaus-liebler/webkern/blob/main/docs/praesentation/sicherheit-datenschutz-betrieb/sicherheit-datenschutz-betrieb.pdf) ·
> [Zielbild](https://github.com/klaus-liebler/webkern/blob/main/docs/sicherheit-und-betrieb/zielbild.md) ·
> [Anforderungen WK-…](https://github.com/klaus-liebler/webkern/blob/main/docs/sicherheit-und-betrieb/anforderungen.md).
> Diese Seite nennt nur, was in FraktionPerfekt anders ist (Systemprofil), und wie weit das Zielbild umgesetzt ist (Ist-Stand).
> OWASP-Einzelheiten: [sicherheit.md](sicherheit.md), Notfallablauf: [betrieb.md](betrieb.md), Servereinrichtung: [deploy.md](deploy.md).

Besonderheit: politische Meinungen (Art. 9 DSGVO), nichtöffentliche Sitzungsinhalte und Abwesenheitsgründe als mögliche
Gesundheitsdaten. **Vor einem Echtbetrieb** fehlen vor allem Feldverschlüsselung, Löschkonzept für Art.-9-Daten und Prüfbarkeit
(NFA-01 bis NFA-08 im [Konzept](konzept.md#anforderungen-an-sicherheit-und-betrieb)).

## Systemprofil

| Punkt | In FraktionPerfekt |
|---|---|
| Öffentliche Teile (WK-106) | Kalender-Abos (Token, widerrufbar), Anmeldung |
| Typischer Identitätsdienst | keiner; Passkeys bzw. Passwort mit TOTP, Zugangslinks per Mail; optional SSO der Partei oder Kommune (SAML/OIDC) |
| Privilegierte Rollen (WK-308) | Administration, Vorstand, Kassier |
| Vier-Augen-Schritte (WK-314) | Auslagen und Kasse, Pressemitteilungen, Löschläufe, Exporte |
| Mandanten (WK-402) | eine Fraktion je Mandant mit eigener Datenbank (vorbereitet, Auswahl über den Hostnamen); Übungsinstanz als eigener Mandant |
| Besonders schutzbedürftige Daten (WK-401, WK-403) | Abwesenheitsgründe, nichtöffentliche Protokolle und Sitzungsunterlagen, Abstimmungsdetails, interne Antragsentwürfe |
| Löschfristen nach (WK-409) | DSGVO, Parteiengesetz (Kassenunterlagen), Fristen je Modul (Kampagnen, Bürgeranliegen) |
| Freigeschaltete Fremddienste (WK-107) | keine |

## Ist-Stand

Stand: 03.12.2026, abgeglichen mit Code und Konfiguration im Repository (nicht mit einem laufenden Server).
✅ umgesetzt · ⚠️ teilweise · ❌ nicht umgesetzt.

### 1. Infrastruktur

| Nr. | Stand | Umsetzung / offen |
|---|---|---|
| WK-101 | ✅ | Deploy-Kit aus webkern, eigene Dateien in `deploy/server`: framework, self-contained, docker. |
| WK-102 | ✅ | PostgreSQL 17 im eigenen Container, kein veröffentlichter Port (seit 11/2026; vorher SQLite). |
| WK-103 | ✅ | Kestrel bzw. Container nur auf `127.0.0.1`. |
| WK-104 | ✅ | `X-Forwarded-*` nur aus konfigurierten Proxy-Netzen. |
| WK-105 | ✅ | nginx-Vorlagen und Einrichtungsskript. |
| WK-106 | ❌ | Keine Netzbeschränkung in der Anwendung. → NFA-01 |
| WK-107 | ✅ | Keine Telemetrie; Push-Mitteilungen ohne vertrauliche Details. |

### 2. Webschutz

| Nr. | Stand | Umsetzung / offen |
|---|---|---|
| WK-201 | ✅ | HSTS außerhalb der Entwicklung. |
| WK-202 | ✅ | `Webkern.Sicherheit` (Webschutz, eingestellt in `Program.cs`): CSP ohne `unsafe-inline` für Skripte, `frame-ancestors 'none'`, nosniff, Referrer- und Permissions-Policy. |
| WK-203 | ✅ | Rate-Limit je Pfad und IP für Anmeldung und Kalender-Abos (`Sicherheit:RateLimitProMinute`). |
| WK-204 | ✅ | Anmeldebremse je IP und Kennung. |
| WK-205 | ✅ | EF Core mit Parametern, Antiforgery auch für statische Handy-Formulare. |
| WK-206 | ⚠️ | Uploads mit Größenlimit, Dateisignatur teilweise geprüft; CSV-Formelschutz und DTD-Sperre nicht gefunden. → NFA-02 |
| WK-207 | ✅ | nginx-Vorlage und Konfigurationsprüfung im Kit. |

### 3. Anmeldung und Rechte

| Nr. | Stand | Umsetzung / offen |
|---|---|---|
| WK-301 | ✅ | ASP.NET Core Identity über den Baustein `Webkern.Sicherheit`; systemeigen nur `Zugang/FraktionBruecke.cs`. |
| WK-302 | ✅ | `Anmeldung:Verfahren` (Saml, Oidc, Passwort, Passkey), getrennte Kacheln. |
| WK-303 | ✅ | Sustainsys.Saml2. Nicht gegen einen echten Identitätsdienst geprüft. |
| WK-304 | ✅ | OpenID Connect mit Code-Flow. Nicht gegen einen echten Anbieter geprüft. |
| WK-305 | ✅ | Mindestlänge 12; Zugangslinks einmalig, befristet, Token nur als SHA-256 und nur hinter `#`. |
| WK-306 | ✅ | Identity-Sperre nach Fehlversuchen. |
| WK-307 | ✅ | TOTP mit Wiederherstellungscodes. |
| WK-308 | ✅ | Pflicht für Administration, Vorstand, Kassier (`FraktionBruecke.PflichtZumZweitenFaktor`). |
| WK-309 | ✅ | Passkeys mit Nutzerprüfung im Gerät. |
| WK-310 | ✅ | `Anmeldung:MfaBeiSsoVerlangen`. |
| WK-311 | ✅ | Sicherheitsstempel; Rollen- oder Passwortwechsel und Sperre beenden Sitzungen binnen einer Minute. |
| WK-312 | ✅ | Klick-Anmeldung nur in Übungsinstanz und Entwicklung (`Anmeldung:TestanmeldungNurInUebung`); das Ausrollen bricht bei eingeschalteter Testanmeldung ab. |
| WK-313 | ✅ | Rechte im Dienst; Abwesenheitsgrund nur für die Person selbst und die Administration. |
| WK-314 | ⚠️ | Vier-Augen-Prinzip für Auslagen und Pressemitteilungen; für Löschläufe und Exporte nicht vorhanden. → NFA-03 |
| WK-315 | ⚠️ | Passwortkonto mit TOTP möglich, aber kein ausgewiesenes Notfallkonto. → NFA-03 |
| WK-316 | ❌ | Kein Einrichtungscode für das erste Konto. → NFA-03 |
| WK-317 | ✅ | Zugangslinks per Mail. |

### 4. Daten

| Nr. | Stand | Umsetzung / offen |
|---|---|---|
| WK-401 | ⚠️ | Datenarten im Konzept benannt, keine Klassifizierung im Code. → NFA-04 |
| WK-402 | ⚠️ | Eigene Datenbank je Mandant vorbereitet, im Betrieb ein Mandant. |
| WK-403 | ❌ | Keine Feldverschlüsselung: Abwesenheitsgründe, nichtöffentliche Protokolle und Abstimmungsdetails im Klartext. → NFA-04 |
| WK-404 | ❌ | → NFA-04 |
| WK-405 | ⚠️ | Data-Protection-Schlüssel im Schlüsselordner, nicht als systemd-Credential bzw. Docker Secret. → NFA-04 |
| WK-406 | ✅ | `pg_dump` nachts und vor jedem Update, `age` und Kopie außer Haus per Konfiguration (Kit). |
| WK-407 | ✅ | Rücksicherungsprobe bei jeder Sicherung, Seite `/betrieb`. |
| WK-408 | ❌ | Keine Auskunft nach Art. 15 auf Knopfdruck. → NFA-05 |
| WK-409 | ⚠️ | Fristenprüfung für Kampagnen und Bürgeranliegen; kein Löschkonzept für Art.-9-Daten, kein Vier-Augen-Löschlauf. → NFA-05 |
| WK-410 | ✅ | Pseudonyme (Hash der Id) in Protokoll und Logs, per Test geprüft. |

### 5. Betrieb

| Nr. | Stand | Umsetzung / offen |
|---|---|---|
| WK-501 | ✅ | Deploy-Kit mit Prüfphase, Sicherung, Countdown und Rückweg. Kit aus webkern (Submodul `extern/webkern`), hier nur die eigenen Dateien. |
| WK-502 | ✅ | EF-Migrationen (`Infrastructure/Datenbank/Migrationen`), `--datenbankstand` vor dem Ausrollen. |
| WK-503 | ✅ | systemd-Härtung bzw. Container ohne Root (Kit). |
| WK-504 | ✅ | SHA-256 und SBOM je Paket. |
| WK-505 | ⚠️ | Runtime-Updates per Timer; Abhängigkeitsprüfung nur von Hand. → NFA-06 |
| WK-506 | ⚠️ | Serilog-Dateien und Journal; kein JSON-Format. → NFA-06 |
| WK-507 | ❌ | Kein OpenTelemetry. → NFA-06 |
| WK-508 | ❌ | Kein `/metrics`. → NFA-06 |
| WK-509 | ⚠️ | Nur `/gesund` mit Datenbankprüfung. → NFA-06 |
| WK-510 | ⚠️ | Testanmeldung wird beim Start und beim Ausrollen geprüft; keine allgemeine Meldung von Lockerungen. → NFA-07 |

### 6. Audit

| Nr. | Stand | Umsetzung / offen |
|---|---|---|
| WK-601 | ❌ | Fachliches Protokoll, aber kein getrenntes, hash-verkettetes Sicherheitsprotokoll. → NFA-07 |
| WK-602 | ❌ | → NFA-07 |
| WK-603 | ❌ | Keine Rolle „Revision“. → NFA-07 |
| WK-604 | ❌ | Kein Sicherheitsbericht. → NFA-07 |
| WK-605 | ❌ | → NFA-07 |
| WK-606 | ✅ | `deploy/server/werkzeuge/pruefer-konto.sh`. |
| WK-607 | ❌ | Kein `security.txt`. → NFA-07 |
| WK-608 | ⚠️ | OWASP-Checkliste in [sicherheit.md](sicherheit.md); Verarbeitungsverzeichnis, TOM und DSFA fehlen. → NFA-07 |

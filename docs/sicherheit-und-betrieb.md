# FraktionPerfekt – Sicherheit und Betrieb

> **Für Technik, Datenschutz und IT-Betrieb.** Wer sich nur für die Funktionen interessiert, springt direkt zur
> [README](../README.md#starten). Die OWASP-Einzelheiten stehen in [sicherheit.md](sicherheit.md), der Notfallablauf in
> [betrieb.md](betrieb.md), die Servereinrichtung in [deploy.md](deploy.md).

Stand: 26.11.2026, abgeglichen mit Code und Konfiguration im Repository (nicht mit einem laufenden Server).
✅ umgesetzt · ⚠️ teilweise · ❌ nicht umgesetzt · 🔜 geplant

Besonderheit: politische Meinungen (Art. 9 DSGVO), nichtöffentliche Sitzungsinhalte, Abwesenheitsgründe als mögliche
Gesundheitsdaten. Deshalb ist der heutige Stand **ein Testsystem hinter einem Zugangspasswort**, kein Echtbetrieb.

## Auf einen Blick

| Ebene | Stand in einem Satz |
|---|---|
| Netz | Über `https://liebler.iui.hs-osnabrueck.de/fraktionperfekt/` erreichbar, aber vollständig hinter nginx-Basic-Auth; SSH nur aus dem VPN. |
| Webserver (nginx) | TLS 1.2/1.3, HTTPS-Umleitung, `server_tokens off`, Basic Auth (bcrypt), `noindex`; HSTS und CSP setzt die Anwendung. |
| Anwendung | Rechte im Dienst, EF Core, Antiforgery auch für statische Handy-Formulare, strenge CSP; Kestrel nur auf `127.0.0.1:5081`. |
| Anmeldung | **Noch keine echte Anmeldung**: Testanmeldung ohne Passwort hinter dem Zugangspasswort. Passkeys, Mail-Link und 2FA geplant. |
| Daten | SQLite nur für den Dienstbenutzer; **keine Feldverschlüsselung**, Sicherungen unverschlüsselt. |
| Betrieb | systemd mit Härtung, tägliche Sicherung mit Wiederherstellungstest, Rückweg beim Ausrollen; Logs nur lokal. |

## 1. Netz und Erreichbarkeit

| Punkt | Stand | Umsetzung / offen |
|---|---|---|
| Nur intern / VPN | ⚠️ | Kein VPN, aber alles hinter Basic Auth (`deploy/server/nginx/fraktionperfekt-locations.conf`). Ohne Passwort nur Kalender-Abos (Token, widerrufbar) und `/gesund`. |
| Host-Firewall | ✅ | ufw: 80/443 offen, SSH nur aus dem VPN (VhsPerfekt-Kit, Schritt 07). |
| Kestrel nur lokal | ✅ | `127.0.0.1:5081` (`fraktionperfekt.service`). |
| Datenbank nicht im Netz | ✅ | SQLite-Datei in `/var/lib/fraktionperfekt`. |

## 2. Webserver (nginx)

| Punkt | Stand | Umsetzung / offen |
|---|---|---|
| TLS 1.2/1.3, HTTP → HTTPS | ✅ | Gemeinsames `liebler.conf`. |
| HSTS | ⚠️ | In `liebler.conf` auskommentiert; die Anwendung setzt HSTS außerhalb der Entwicklung. |
| CSP, X-Frame-Options, nosniff | ✅ | In der Anwendung (`Sicherheitsheader.cs`), CSP ohne `unsafe-inline` für Skripte. |
| `server_tokens off` | ✅ | `liebler.conf`. |
| Rate-Limit | ⚠️ | In der Anwendung (`/anmelden`, `/kalender/abo`, 60/min). Kein `limit_req` in nginx, keine Bremse für Basic Auth. |
| IP-Allowlist | ❌ | Nicht gesetzt. |

## 3. Anwendung

| Punkt | Stand | Umsetzung / offen |
|---|---|---|
| Rechte im Dienst | ✅ | `Rechte`; Abwesenheitsgrund nur für die Person selbst und die Administration. |
| SQL-Injection, CSRF | ✅ | EF Core mit Parametern; Antiforgery für alle Formulare. |
| Push-Mitteilungen | ✅ | Ohne vertrauliche Details (Sperrbildschirm). |

## 4. Anmeldung

| Verfahren | Stand | Umsetzung / offen |
|---|---|---|
| Testanmeldung | ⚠️ | Jede Person mit dem Zugangspasswort kann sich als **jedes Konto** anmelden. Start außerhalb der Entwicklung nur mit bewusster Freigabe `Anmeldung__TestanmeldungErlaubt=true`. |
| Passkeys, Mail-Link, 2FA | 🔜 | Vorgesehen (`docs/sicherheit.md`, A07). |
| Mehrere Verfahren je Instanz | 🔜 | Gemeinsamer Baustein für alle vier Systeme in Planung. |

## 5. Daten und Verschlüsselung

| Punkt | Stand | Umsetzung / offen |
|---|---|---|
| Feldverschlüsselung | ❌ | Abwesenheitsgründe, nichtöffentliche Protokolle und Abstimmungsdetails liegen im Klartext in SQLite. Geplant nach SchoolCraft-Muster. |
| Laufwerks- und Sicherungsverschlüsselung | ❌ | Nur als Konzept genannt. |
| Personendaten im Protokoll und in Logs | ✅ | Pseudonyme (Hash der Id), per Test geprüft. |
| Tokens | ✅ | 256 Bit, nur als SHA-256 gespeichert. |

## 6. Betrieb

| Punkt | Stand | Umsetzung / offen |
|---|---|---|
| Dienst | ✅ | systemd mit Härtung, Daten getrennt vom Programm. |
| Ausrollen | ✅ | `deploy/server/deploy.ps1` mit Sicherung, Gesundheitsprüfung, Rückweg; bricht ab, wenn Passwortdatei, nginx-Einbindung oder Freigabe fehlen. **Kein Docker.** |
| Datenbankschema | ⚠️ | `EnsureCreated` mit Prüfwert, **keine EF-Migrationen**. |
| Sicherung | ✅ | Täglich (SQLite-Online-Backup, SHA-256) mit automatischem Wiederherstellungstest, Seite `/betrieb`. |
| Patch-Management | ⚠️ | Runtime per Timer (VhsPerfekt-Kit); NuGet-Prüfung nur von Hand. |
| Logs und Monitoring | ⚠️ | Serilog-Dateien und journald, `/gesund`. Kein zentraler Log-Server, keine Metriken. |

## Vor einem Echtbetrieb nötig

Echte Anmeldung mit zweitem Faktor, Feldverschlüsselung für Art.-9-Daten, verschlüsselte Sicherungen, Löschkonzept,
EF-Migrationen, Log-Versand an den Betrieb, Penetrationstest.

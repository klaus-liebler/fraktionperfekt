# FraktionPerfekt

Webbasiertes System für eine kommunalpolitische Fraktion (Stadt Greven, NRW): Termine, Sitzungen, Vertretungen,
Anträge, Protokolle, Wissen, politische Arbeit, Kampagnen und Finanzen an einem Ort statt in Messenger-Gruppen,
Verteilern und Tabellen. Internes
Werkzeug, auf dem Handy genauso nutzbar wie am Rechner.

Architektur, Leitlinien und Bausteine folgen **VhsPerfekt** (`C:\repos\vhsperfekt`).

| Dokument | Link |
|---|---|
| Konzept (führend) | [`docs/konzept.md`](docs/konzept.md) – maßgeblich; das frühere Claude-Dokument (https://claude.ai/artifact/F6Ln4qK4YndXtGJrB8F7Mb) ist nur noch Archiv |
| Abnahme (Klick-Drehbücher) | [`docs/abnahme-1.md`](docs/abnahme-1.md), [`docs/abnahme-2.md`](docs/abnahme-2.md), [`docs/abnahme-3.md`](docs/abnahme-3.md), [`docs/abnahme-4.md`](docs/abnahme-4.md), [`5`](docs/abnahme-5.md), [`6`](docs/abnahme-6.md), [`7`](docs/abnahme-7.md), [`8`](docs/abnahme-8.md), [`9`](docs/abnahme-9.md); **Gesamt:** [`docs/abnahme-gesamt.md`](docs/abnahme-gesamt.md) |
| Betrieb, Sicherung, Wiederherstellung | [`docs/betrieb.md`](docs/betrieb.md) |
| **Sicherheit und Betrieb (Systemprofil, Ist-Stand; Zielbild und Präsentation in webkern)** | [`docs/sicherheit-und-betrieb.md`](docs/sicherheit-und-betrieb.md) |
| Sicherheit (OWASP-Checkliste) | [`docs/sicherheit.md`](docs/sicherheit.md) |
| Hilfe zur Bedienung (auch in der App unter `/hilfe`) | [`docs/hilfe.md`](docs/hilfe.md) |
| Schnittstellen nach außen mit Stand | [`docs/schnittstellen.md`](docs/schnittstellen.md) |
| Handy-Test im LAN (HTTPS) | [`docs/handy-test.md`](docs/handy-test.md) |

## Sicherheit und Betrieb (für Technik)

> Für IT-Betrieb, Datenschutz und technisch Interessierte – ehrlicher Stand mit ✅/⚠️/❌. Wer nur die Funktionen sehen will,
> springt weiter zu [Voraussetzungen](#voraussetzungen).

| Ebene | Stand in einem Satz |
|---|---|
| Netz | Anwendung und PostgreSQL 17 nur lokal bzw. im Container-Netz; Verwaltung noch nicht in der Anwendung auf Netze beschränkbar. |
| Webschutz | Strenge CSP, HSTS, Rate-Limit und Anmeldebremse in der Anwendung, Antiforgery auch für statische Handy-Formulare. |
| Anmeldung | ASP.NET Core Identity: Passkeys, Passwort + TOTP, Zugangslinks, optional SAML/OIDC; zweiter Faktor Pflicht für Administration, Vorstand, Kassier. |
| Daten | **Noch keine Feldverschlüsselung** für Art.-9-Daten; Sicherungen mit Rücksicherungsprobe, mit `age` verschlüsselbar. |
| Betrieb | Deploy-Kit mit Prüfphase und Rückweg, EF-Migrationen; noch keine Metriken und kein Sicherheitsprotokoll. |

[Präsentation Sicherheit, Datenschutz und Betrieb (PDF)](https://github.com/klaus-liebler/webkern/blob/main/docs/praesentation/sicherheit-datenschutz-betrieb/sicherheit-datenschutz-betrieb.pdf),
gemeinsam für alle Anwendungen auf Basis von webkern.

Systemprofil und Stand je Anforderung mit Fundstellen im Code: [sicherheit-und-betrieb.md](docs/sicherheit-und-betrieb.md).

## Voraussetzungen

- .NET 11 SDK (`winget install --id Microsoft.DotNet.SDK.11 -e`)
- Git; nach dem Klonen `git submodule update --init` (gemeinsame Bausteine in `extern/webkern`, MIT)

## Befehlssuche und Tastenkürzel (webkern)

Die Alles-Suche (Strg+K) zeigt zuerst die Gruppe „Befehle“: Ansichten und Formulare (früher „Funktionen“), unscharf und nur, was die
aktive Rolle darf. Jede Ansicht hat eine feste Nummer: Alt halten, Nummer tippen, Alt loslassen. 1–10 wie im Menü oben (Heute,
Kalender, Hilfe, Aufgaben, Abwesenheit melden, Offene Vertretungen, Anträge, Abstimmungen und Umfragen, Wahlen und Ämter, Sitzungen
und Protokolle), 11–12 Suche und Impressum, 20er Fraktion, 30er Politik, 40er Wissen, 50er Kampagnen, 60er Finanzen, 70er Persönlich,
90er Verwaltung, 101–119 Formulare. „?“ zeigt alle Kürzel.
Registrierung: `src/FraktionPerfekt.Web/FraktionPerfektBefehle.cs`, Menü: `Components/Layout/Hauptmenue.cs`. Neue Seite = Befehl
mit neuer Nummer eintragen oder ausnehmen (Test `BefehleTests`); vergebene Nummern nie ändern.

## Starten

```powershell
cd C:\repos\fraktionperfekt
dotnet run --project src\FraktionPerfekt.Web --launch-profile http
```

Dann <http://localhost:5290> öffnen und beim **Übungszugang** ein Konto wählen (Klick-Anmeldung, nur in der Entwicklung mit
`Anmeldung:TestanmeldungErlaubt` und in der Übungsinstanz). Wer mehrere Rollen hat, wechselt die aktive Rolle oben rechts.

**Anmeldung** (seit 11/2026, ASP.NET Core Identity, gemeinsamer Baustein mit VhsPerfekt, Vorbild ProfOMat und Podium): Verfahren je Instanz
als Kacheln – SAML 2.0 (`Saml__IdpEntityId`), OpenID Connect (`Oidc__Authority`, `Oidc__ClientId`), Kennung + Passwort, Passkey
(`Anmeldung__Verfahren`, ohne Angabe Passwort und Passkey plus konfiguriertes SSO). Administration, Vorstand und Kassier brauchen einen
zweiten Faktor (Authenticator-App; bei SSO genügt der Nachweis des Identitätsdienstes). Zugänge vergibt die Administration unter
**Zugänge** per Zugangslink (Passwort setzen, einmal gültig); den ersten Zugang auf einem neuen Server erzeugt
`FraktionPerfekt.Web --zugangslink <kennung>`. Jede Person verwaltet Passwort, zweiten Faktor, Passkeys und Verknüpfungen unter
**Anmeldung und Sicherheit**. Code: `src/FraktionPerfekt.Web/Zugang` (Brücke zum Fachmodell: `FraktionBruecke.cs`),
Seiten `Components/Zugang`. Die schlanke Handy-Ansicht liegt unter <http://localhost:5290/handy>.

Vorher einmal die Datenbank starten: `docker compose -f deploy/docker-compose.yml up -d` (PostgreSQL 17 auf 127.0.0.1:5442, seit
25.11.2026; vorher SQLite). Beim ersten Start legt die Anwendung die Datenbank `fraktionperfekt` an (Migrationen automatisch).

> **Regel seit dem ersten Ausrollen auf den Server (17.11.2026):** Die Migration „Initial“ wird nicht mehr neu erzeugt oder geändert.
> Schemaänderungen nur als **zusätzliche** Migrationen – die Datenbank auf dem Testsystem muss erhalten bleiben (siehe `docs/deploy.md`).

In der Entwicklungsumgebung kommen die **Demodaten** dazu (`Demodaten:Anlegen` in `appsettings.Development.json`).
Zurücksetzen: Anwendung beenden und den Ordner `src/FraktionPerfekt.Web/data` löschen. Dieselben Daten für eine beliebige
Datei:

```powershell
dotnet run --project tools\Testdaten -- C:\temp\demo.db
```

### Testkonten

Die Demodaten enthalten die **echten Mitglieder der CDU-Fraktion Greven** (Name und Funktion laut Personenübersicht im RIS,
November 2026; zentrale Liste `Adapters.Mocks/Testdaten/FraktionGreven.cs`). Ausschusssitze und alle Vorgänge sind erfunden
und neutral gehalten (keine Krankheitsgründe, keine Geldbeträge auf echte Personen); E-Mail-Adressen nur, soweit geliefert,
sonst `…@demo.invalid`. Wegen der echten Namen gehen Mails im Demobetrieb nie über echte Kanäle. Katrin Albers, Felix Bäumer
und Nora Feldhaus sind fiktiv.

| Konto | Rollen | Gut zum Ausprobieren |
|---|---|---|
| Katrin Albers (fiktiv) | Administration | Rollen und Vertretungsrang pflegen, RIS-Abgleich, Postausgang, Protokoll, Betrieb, Impressum |
| Johannes Wilp | Vorstand (Vorsitz), Mitglied | Aufgabe „Vertretung offen“ (SozA, eskaliert), Vertretung selbst eintragen, Fraktionssitzung |
| Eike Brinkhaus | Vorstand, Mitglied | Abwesenheit melden → Vertretung anfragen, Abstimmung starten |
| Philipp Nientiedt, Martinus Benning | Vorstand, Mitglied | |
| Dames Joud | Kassier (Schatzmeister), Mitglied | ist als Vertretung für den HFWA gefragt (Startseite und `/handy`); Kasse und Budget, Auslagen prüfen und auszahlen, Spenden |
| Liz Kühlert | Mitglied | Antrag „Elternbefragung“, Themenpatin Schule und Bildung, abwesend um die ASKU-Sitzung |
| Michael Gries | Mitglied | Themenpate Stadtentwicklung und Verkehr (Bürgeranliegen), fehlt im RPA (Vertretung besetzt) |
| Chantal Sluka | Mitglied (Medienbeauftragte) | Pressearbeit |
| Steve Sterthues, Bettina Kurney, Thomas Horstmann, Silke Eisenrichter, Klaus Schwenken, Dr. Tim Schubert, Dr. Klaus Liebler, Alfons Schulte Jochmaring, Anika Stöcker, Christa Waschkowitz-Biggeleben | Mitglied | |
| Uta Ahrens, Hüseyin Akkus, Alexandra Cleve | Sachkundige Bürger:innen | Alexandra Cleve fehlt im SozA (Vertretung eskaliert) |
| Felix Bäumer, Nora Feldhaus (fiktiv) | Kampagnenteam | Kampagnen: Plakate am Handy, Gebiete, Infostand, Auslagen |

Demodaten: die Grevener Gremien aus dem RIS-Mock (Rat, HFWA, ASKU, Schulausschuss, Sozialausschuss, AKSF, RPA, ACI, JHA)
mit ordentlichen Mitgliedern und Stellvertretungen in Rangfolge, Sitzungen im festen Rhythmus, die Fraktion selbst und ein
Arbeitskreis, 14-tägliche Fraktionssitzungen und öffentliche Termine. Themen echt (Stand November 2026: Grundschulplanung
inkl. Martin-Luther-Grundschule, Ganztag ab 2026, Haushalt 2026, Prioritätenliste Bauinvestitionen, Badsanierung durch die
Stadtwerke, Radfahrstreifen Rathausstraße), alle Inhalte erfunden. Vertretungen in allen Zuständen: angefragt (HFWA),
abwesend aber noch nicht angefragt (ASKU), beim Vorstand eskaliert (SozA), besetzt (RPA).

## Bauen und testen

```powershell
dotnet build FraktionPerfekt.slnx
dotnet test --solution FraktionPerfekt.slnx
```

Tests laufen mit xUnit v3 auf Microsoft.Testing.Platform (`global.json`). Die Infrastrukturtests arbeiten gegen echte
PostgreSQL-Datenbanken (je Test eine Kopie einer migrierten Vorlage, `tests/Gemeinsam/Wegwerfdatenbanken.cs`; der Container muss laufen)
und eine Testuhr, die bei jedem Abruf weiterläuft. Der Webtest startet die gebaute
Anwendung als eigenen Prozess und prüft Anmeldung, alle Seiten und die Ein-Tipp-Antwort auf dem Handy per HTTP.

Abfragen mit `Skip`/`Take` oder `First` ohne Filter müssen eindeutig sortiert sein; in Entwicklung und Tests bricht eine
solche Abfrage ab (`Abfragewarnungen.Konfigurieren`), im Betrieb wird sie protokolliert.

## Aufbau

| Projekt | Inhalt |
|---|---|
| `src/FraktionPerfekt.Domain` | Fachkern ohne Abhängigkeiten: bitemporale Versionen (`BitemporaleVersion`, `ZeitlicheHistorie`), `Person` mit versionierten Rollen, `Gremium`, `Mitgliedschaft` (Funktion + Rang bitemporal), `Termin`, `Teilnahme`, `KalenderAbo`, `Abwesenheit`, `Vertretungsfall` (Ablauf in Rangfolge), `Aufgabe` |
| `src/FraktionPerfekt.Application` | Anwendungsfälle und Ports: `Freigabe`/`Rechte`, `NaechsterSchritt`, Postausgang (Mail + Push), Protokoll, `StammdatenDienst`, `RisAbgleich` + Port `IRisSchnittstelle` (OParl), `KalenderDienst` (inkl. ICS-Abo), `VertretungDienst`, `AufgabenDienst`, `HeuteDienst` |
| `src/FraktionPerfekt.Infrastructure` | EF Core + PostgreSQL (Npgsql), Migrationen, Speicher, Quartz-Jobs (Postausgang alle 15 s, Vertretungsfristen alle 5 min, RIS-Abgleich nachts) |
| `src/FraktionPerfekt.Adapters.Mocks` | Testanmeldung, simulierte Mail-/Push-Kanäle, RIS-Mock mit Grevener Gremien, Demodaten |
| `src/FraktionPerfekt.Web` | Blazor Web App (Interactive Server, Radzen), deutsche Oberfläche; Handy-Seiten statisch gerendert; PWA-Manifest |
| `tests/*` | xUnit v3 + Shouldly |
| `tools/Testdaten` | Demodaten-Generator (Bogus, fester Startwert) |

## Leitlinien

- **Gesperrt heißt erklärt:** Nicht klickbare Schaltflächen (`BegruendeterButton`) und Navigationspunkte zeigen per Tooltip
  den Grund (Rolle fehlt, Termin vorbei, „folgt in Stufe 2“ …).
- **Nächste sinnvolle Schritte:** Nach jeder Aktion bietet `NaechsteSchritte` die Folgeschritte an, z. B. nach einer
  Abwesenheit „In 2 Sitzungen fehlt dann jemand: Vertretung anfragen“, nach einer Absage als ordentliches Mitglied
  „Vertretung anfragen“. Die Regeln sind fest, keine KI.
- **Nichts geht unbemerkt raus:** Jede Mail und jede Push-Mitteilung läuft über den Postausgang, wird mit der fachlichen
  Änderung gespeichert, per Quartz-Job zugestellt (in der Entwicklung simuliert) und protokolliert.
- **Nichts wird überschrieben:** Rollen und Mitgliedschaften (Funktion, Vertretungsrang) sind bitemporal; Änderungen gelten
  ab einem Datum, der Verlauf ist über das Uhr-Symbol sichtbar.
- **Protokoll nur mit Pseudonymen:** „Person #ABCD1234“ statt Namen; Abwesenheitsgründe erscheinen nie in Protokoll oder
  Nachrichten und sind nur für die Person selbst und die Administration sichtbar.
- **Eindeutige Sortierung** bei begrenzten Abfragen (siehe oben).
- **Rückfrage vor Folgenreichem** (aus SchoolCraft FA-3230): Löschen, Stornieren, Widerrufen, Zurückziehen, Absagen einer
  Vertretung, Sitzung beenden, Protokoll freigeben, Abstimmung abschließen und die geheime Stimmabgabe fragen vorher nach –
  die Frage nennt Objekt und Folge, die Schaltfläche heißt wie die Folge, ein Klick daneben schließt nicht
  (`Rueckfragen.cs`, Radzen `DialogService`). Auf den statischen Handy-Seiten übernimmt das `data-rueckfrage` in
  `verhalten.js` (Browser-Rückfrage, CSP ohne Inline-Skript). Ein Test prüft alle Schaltflächen (`RueckfrageTests`).

## Aus VhsPerfekt übernommen (Betrieb und Sicherheit)

- **Sicherheitsheader** mit strenger CSP (Skripte nur eigene Dateien plus Hash der Import-Map), `no-store` für Seiten mit
  Personendaten, **Rate-Limits** auf Anmeldung und Kalender-Abo (`docs/sicherheit.md`).
- **Tägliche Sicherung** (`pg_dump`) mit SHA-256 und automatischem **Wiederherstellungstest**, Seite
  `/betrieb` (Administration), Notfallablauf in `docs/betrieb.md`.
- **LAN-Profil** mit selbst erzeugtem Zertifikat für den Handy-Test über HTTPS (`docs/handy-test.md`).
- **Abnahme-Drehbuch** mit Think-aloud, Richtzeiten und Nachgespräch (`docs/abnahme-1.md`).
- Bewusst nicht übernommen, weil für eine Fraktion mit 10 bis 40 Personen unnötig: virtuelle Listen mit Keyset-Nachladen
  und FTS5-Suche, Webshop-API mit Proof-of-Work. Das Muster „Anmeldelink per Mail“ (15 Minuten, einmalig, Bestätigung
  per POST) ist für die echte Anmeldung vorgemerkt.

### Übertragung vom 17.11.2026: Hilfe, Doku, Impressum, Touren

Übernommen aus VhsPerfekt (dort FA-159/160, QA-56/57), inhaltlich angepasst:

- **Hilfe** `/hilfe` für alle Rollen (`docs/hilfe.md`, aus Konzept, Leitlinien und Gesamt-Drehbuch), Link oben, in der
  Navigation und in der Handy-Fußzeile.
- **Impressum** `/impressum` ohne Anmeldung, verlinkt in den Fußzeilen; gepflegt von der Administration unter
  **Betrieb → Impressum** (Markdown, Vorlage nach § 5 DDG, solange leer ein markierter Platzhalter).
- **Dokumentation** `/dokumentation` für Administration und Vorstand: Doku aus `docs/` und README mit **Kommentaren je
  Abschnitt** (Antworten, offen/erledigt, Übersicht, Export `/dokumentation/kommentare.md`); Rechte im
  `DokumentationDienst`. Das Konzept (`docs/konzept.md`, führend) steht dort mit Kommentarfunktion.
- **Geführte Touren** auf der Hilfeseite (`Abnahmemodus:Aktiv`, Standard an): acht Touren nach dem Gesamt-Drehbuch
  mit Kontowechsel (`wwwroot/tour.js`, `wwwroot/touren/abnahme.json`); `node tests/Touren/tourpruefung.mjs
  http://localhost:5290` spielt sie durch.
- **Schnittstellenübersicht** `docs/schnittstellen.md`.

Bewusst anders als in VhsPerfekt: Kommentare und Impressum liegen in der **Hauptdatenbank** (Zusatzmigration
`HilfeImpressumKommentare`), weil sie hier dank Migrationen erhalten bleibt – keine eigene `kommentare.db`. Verfasser als
`PersonId`, Namen zur Laufzeit (Datenbankregeln). Nicht übernommen: `deploy.ps1 -DbNeu` (Migrationen statt Neuaufbau) und
der Leerzeichen-Fix bei „Rolle“ (hier schon über `column-gap` gelöst). Die Touren brauchen Demodaten und Testanmeldung;
vor dem Echtbetrieb ausschalten oder überarbeiten (`docs/konzept.md`, „Vor dem Echtbetrieb“).

## Iteration 1: was es gibt

- **Personen, Gremien, Mandate** (`/personen`, `/gremien`): Gremien und Mitgliedschaften kommen aus dem RIS (Port
  `IRisSchnittstelle`, derzeit `MockRis`); Funktion folgt dem RIS, der Vertretungsrang ist fraktionsintern und ab Datum
  änderbar. Rollen je Person ab Datum. RIS-Abgleich nachts oder auf Knopfdruck, idempotent.
- **Kalender** (`/kalender`): Monats- und Listenansicht, Filter nach Gremium und Person („Nur meine“), Zusage/Absage,
  Termine anlegen (Rats-/Ausschusssitzungen nur aus dem RIS). Termindetail mit Besetzung und Rückmeldungen.
- **Kalender-Abo** (`/kalender-abo`): persönlicher webcal-Link, Token nur als SHA-256 gespeichert, widerrufbar; ein neuer
  Link widerruft den alten. Abruf ohne Anmeldung unter `/kalender/abo/{token}.ics`.
- **Startseite „Heute“** (`/`, Handy: `/handy`): Vertretungsanfragen und offene Zusagen mit Ein-Klick-Antwort, nächste
  Termine, für den Vorstand die Aufgaben; Schnellaktionen „Abwesenheit melden“ und „Termin anlegen“.
- **Abwesenheit und Vertretung** (`/abwesenheit`, `/vertretungen`): Abwesenheit eintragen (Grund optional, privat) →
  betroffene Sitzungen als ordentliches Mitglied → „Vertretung anfragen“ → Stellvertretungen in Rangfolge
  (Push + Mail; abwesende werden übersprungen) → Zusage trägt ein und benachrichtigt; Ablehnung oder Fristablauf (24 h,
  spätestens 2 h vor Beginn) geht zur nächsten Person → ohne Zusage Aufgabe an den Vorstand, der selbst eintragen kann.
  „Ich bin doch da“ zieht alles zurück. Übersicht „Sitzungen mit offener Vertretung“ (auch: abwesend, noch nicht angefragt).

## Iteration 2: Sitzungen, Protokolle, Aufgaben

- **Sitzungen** (`/sitzungen`): eine Protokoll-Engine für Fraktionssitzungen, Arbeitskreise und eigene Ausschuss- und
  Ratsprotokolle.
  - Vorbereiten aus einer Vorlage mit festen TOPs; bei Gremienprotokollen kommen die TOPs aus der RIS-Tagesordnung.
  - Vertagte TOPs früherer Sitzungen desselben Gremiums werden übernommen.
  - Mitglieder melden TOPs bis zur Frist an (drei Tage vorher).
  - Tagesordnung: umsortieren, einfügen, vertagen, zusammenlegen.
  - Einladung mit Tagesordnung und Zu-/Absage-Link über den Postausgang (Mail und Push).
  - Sitzungsmodus: Anwesenheit aus den Rückmeldungen vorbelegt, Notizen je TOP, Beschlüsse mit Stimmen, Aufgaben an
    Personen mit Frist.
  - Ablauf: Entwurf → Freigabe durch Sitzungsleitung oder Vorstand → Versand per Mail; danach unveränderlich.
  - PDF im Fraktionslayout mit Logo (`/sitzungen/{id}/protokoll.pdf`, PDFsharp/MigraDoc).
  - Volltextsuche über freigegebene Protokolle.
- **Aufgaben** (`/aufgaben`, Modul 12, wie in VhsPerfekt):
  - Listen „Meine“, „Im Korb“ (aktive Rolle), „Bei anderen“, „Kürzlich erledigt“.
  - Übernehmen, Zuweisen (mit Push), Zurück in den Korb, Erledigen mit Vermerk; gesperrte Knöpfe erklären den Grund.
  - Fristen mit einmaliger Erinnerung 24 Stunden vorher (stündlicher Fristen-Job).
  - **Themenpaten** je Politikfeld bekommen passende Aufgaben direkt.
- Startseite: „Meine Aufgaben“. Termin- und Kalenderseiten führen zu Tagesordnung und Protokoll.
- Technisch:
  - Allgemeiner Datenport `IDaten` (Abfragen als `IQueryable`, ausgeführt in der Infrastruktur).
  - Fristen-Job mit `IFristenpruefung` je Modul.
  - Logo aus `CDU-Gesamtlogo_transparent_RGB.png` (nur skaliert) in Kopfzeile, Favicon, PWA-Icons (192/512) und
    PDF-Briefkopf (`wwwroot/marke`).

## Iteration 3: Anträge, Abstimmungen, Umfragen, Terminfindung

- **Anträge** (`/antraege`, Modul 3):
  - Status-Ablauf mit erlaubten Übergängen: Idee → Entwurf → in Abstimmung → beschlossen/abgelehnt → eingereicht →
    im Gremium beraten → erledigt, dazu zurückziehen.
  - Der Text ist Markdown in **Fassungen** (nie überschrieben), mit wortweisem **Vergleich**.
  - **Kommentare** mit Zitat. **Änderungsvorschläge**: Die Stelle muss eindeutig vorkommen; Annehmen erzeugt eine neue
    Fassung; entscheiden dürfen Autor:in oder Vorstand.
  - **Fraktionsabstimmung** mit Frist und Quorum: stimmberechtigt sind die Ratsmitglieder. Das Ergebnis setzt den Status
    und legt einen Fraktionsbeschluss an.
  - Einreichen mit Nummer `A-JJJJ-NNN`, Zuordnung zu Gremium und Sitzung, **PDF im Fraktionslayout**
    (`/antraege/{id}/antrag.pdf`).
  - Anstehende Anträge hängen automatisch als TOP an der nächsten Fraktionssitzung.
- **Abstimmungen und Umfragen** (`/abstimmungen`, Modul 13):
  - Arten: Meinungsbild (Ja/Nein/Enthaltung), Umfrage (eigene Antworten, optional Mehrfachauswahl), Terminfindung
    (Zeitpunkte).
  - Stimmen bis zur Frist änderbar; das Protokoll vermerkt nur, *dass* abgestimmt wurde.
  - Abschluss durch die Erstellerin bzw. den Ersteller oder den Vorstand, sonst automatisch bei Fristablauf (Fristen-Job).
  - Nach einer Terminfindung schlagen die nächsten Schritte „Termin anlegen“ mit vorausgefülltem Kalender vor.
- Startseite: „Bitte abstimmen“ und Schnellaktionen „Antrag starten“, „Fraktionssitzung einladen“.

## Iteration 4: Terminbesetzung, Räume und Ressourcen

- **Räume und Ressourcen** (`/ressourcen`, Modul 2):
  - Ressourcen: Fraktionsbüro, Besprechungsraum, Beamer, Infostand mit Pavillon, Lastenrad, Dienstwagen.
  - Wochen-Belegungsplan. Buchungen mit **Konfliktprüfung**; die Meldung nennt, wer gebucht hat und wofür.
  - Optionale **Freigabe** durch die Geschäftsführung: Die Anfrage blockiert bereits und erzeugt eine Aufgabe im Korb
    Administration; die Entscheidung geht per Push an die buchende Person.
  - Buchung am Termin mit Vorbelegung (± 30 Minuten), z. B. als Folgeschritt „Raum buchen“ nach dem Anlegen einer
    Fraktionssitzung.
- **Terminbesetzung** (`/besetzung`, Modul 5):
  - Eine Einladung mit N Plätzen geht per Push an alle; Mitglieder melden Interesse mit einem Klick (Startseite
    „Wer geht hin?“).
  - Verfahren „Vorstand bestätigt“ oder „wer zuerst kommt“ mit Warteliste und automatischem Nachrücken.
  - Bestätigte haben den Termin als Zusage im Kalender.
  - Nach dem Termin erscheint der Folgeschritt **„Kurzbericht anlegen“** auf der Startseite.

## Iteration 8: Feinschliff

- **Startseite „Heute“**: neuer Block **„Steht an“** mit Hinweisen aus allen Modulen, die nicht schon als Aufgabe im Korb
  liegen (eigene Infostand-Schichten und Gebiete, überfällige Anfragen, Pressemitteilungen kurz vor dem Termin ohne
  Freigabe, offene KI-Vorschläge, Plakate nach der Wahl, offene Zuwendungsbestätigungen). **Schnellaktionen** für alle
  Module (Anfrage, Bürgeranliegen, Pressemitteilung, Wiki, Datei, Plakat, Auslage …), gesperrte mit Begründung.
- **Folgeschritte**: Jede Aktion, die jemand anderes erledigen muss, legt eine Aufgabe mit Frist in den passenden Korb
  und schließt sie automatisch, sobald es erledigt ist (Übersicht in `docs/abnahme-gesamt.md`).
- **Globale Suche** in der Kopfzeile (`/suche`): Termine, Personen, Gremien, Anträge, Beschlüsse, Anfragen, Anliegen,
  Presse, Kontakte, Wiki, Dateien – mit den Rechten des jeweiligen Moduls. Seit 24.11.2026 (aus SchoolCraft): Vorschläge beim
  Tippen mit Funktionen, Pfeiltasten und Strg+K am Rechner (`suche.js`, `/suche/vorschlaege`), fehlertolerant für Namen.
- **PWA**: Service Worker (`wwwroot/sw.js`) hält die App-Hülle vor (Stil, Logo, Leaflet), Seiten kommen immer frisch
  vom Server, ohne Netz erscheint `offline.html`. App-Shortcuts: Heute, Abwesenheit, Plakat, Auslage, Suche.
- **Web Push (VAPID)** als echter Adapter neben dem Mock: `Push:Art=WebPush`. Verschlüsselung nach RFC 8291
  (aes128gcm) und VAPID (RFC 8292) ohne Fremdbibliothek; Schlüssel aus `Push:Vapid:Oeffentlich/Privat` oder einmalig
  erzeugt in `data/vapid.json`. Geräte melden sich unter **Kalender-Abo und Push** an; abgelaufene Abos (404/410)
  werden entfernt.
- **ICS für alle Terminarten**: „In meinen Kalender“ an jedem Termin (`/termine/{id}/termin.ics`); das Kalender-Abo
  enthält zusätzlich die eigenen Infostand-Schichten (auch für Helfer:innen).
- **Erinnerung vor Sitzungen**: etwa 24 Stunden vorher eine Push-Mitteilung an alle, die dabei sind (ordentlich,
  vertretend, zugesagt), genau einmal, nicht bei Absage oder Abwesenheit.
- **Löschfristen** (stündliche Fristenprüfung): Abwesenheitsgrund 3 Monate nach Ende, Abwesenheit ohne Vertretungsfall
  12 Monate nach Ende; Bürgeranliegen (Name, Kontakt) 12 Monate nach Erledigung; Wahlkampfdaten (abgehängte Plakate mit
  Foto, Schichteinträge) nach einem halben Jahr.

## Iteration 7: Wahlkampf und Finanzen

- **Kampagnen** (`/kampagnen`, früher „Wahlkampf“; das Kampagnenteam arbeitet voll mit; Details in `docs/kampagnen.md`):
  - Beliebig viele Kampagnen mit Zeitraum, Status und optionalem **Wahltag**; je Kampagne Plakate, Gebiete, Termine, Tickets.
  - **Plakatkarte** mit Leaflet 1.9.4 (lokal unter `wwwroot/lib/leaflet`, BSD-2) und OpenStreetMap-Kacheln (CSP
    erlaubt nur `tile.openstreetmap.org` zusätzlich); Farbe je Status (geplant, hängt, beschädigt, abgehängt), Foto im
    Popup; „beschädigt“ legt ein Ticket an.
  - **Handy-Erfassung** (`/handy/plakat`, ohne SignalR): „Standort übernehmen“ (GPS), Ort, Art, Status, Foto direkt
    mit der Kamera (`capture`); das Plakat landet in der laufenden Kampagne.
  - **Abhängliste** (`/handy/plakat?abhaengen=1`): alle noch hängenden Plakate, sortiert nach Entfernung vom eigenen
    Standort; Frist = Wahltag der Kampagne + `Fraktion:AbhaengenTage` (Standard 14). Nach der Wahl legt die
    Fristenprüfung einmal die Aufgabe „Plakate abhängen“ für den Vorstand an.
  - **Gebiete** (Plakatieren, Haustür, Flyer) zuteilen (Vorstand/Geschäftsführung, Push) und abhaken (zugeteilte Person).
  - **Termine** sind Kalendertermine mit Kampagnenbezug und Plätzen; Einbuchen = Zusage; ToDo-Liste je Termin, ToDo-Vorlagen.
  - **Löschfrist:** abgehängte Plakate (mit Fotos) und Zusagen vergangener Kampagnentermine nach einem halben Jahr.
  - Demo: „Kommunalwahl 2030“ (Kommunalwahl NRW, Wahltag 15.09.2030 nur angenommen – Termin noch nicht festgelegt) und
    eine nahe Kampagne „Infostände Haushalt 2027“, damit Termine und ToDos in den nächsten Wochen liegen.
- **Finanzen** (`/finanzen`, Modul 18; sichtbar für Kassier, Vorstand, Geschäftsführung):
  - Zwei Kassen: **Fraktion** (Zuwendungen der Stadt) und **Wahlkampf**. Budget je Posten mit Ist und Balken,
    Kassenbuch, Kassenstand.
  - Buchen, Spenden erfassen und auszahlen nur durch den **Kassier**.
  - **Spenden** nur in der Wahlkampfkasse; anonym höchstens 500 € (§ 25 PartG); ab 300 € Hinweis
    „Zuwendungsbestätigung offen“.
  - **Auslagen** (`/auslagen`, am Handy `/handy/auslage`): Beleg fotografieren → Aufgabe im Korb Kassier → Freigabe
    durch Kassier oder Vorstand, **nie die eigene**, ohne Beleg keine Freigabe → Auszahlung bucht automatisch.
  - **Kassenbericht** als PDF mit Briefkopf (`/finanzen/kassenbericht.pdf?kasse=…&jahr=…`).

## Iteration 6: Politische Arbeit

- **Anfragen an die Verwaltung** (`/anfragen`, Modul 13): Entwurf → Einreichen durch Vorstand oder Geschäftsführung mit
  Antwortfrist (Standard 4 Wochen) → Antwort erfassen (Push an die Autor:in). Überfällig: einmalige Erinnerung und
  Aufgabe „Bei der Verwaltung nachhaken“ im Korb Administration.
- **Beschlusslage** (`/beschluesse`, Modul 12): Beschlüsse der Fraktion (aus Protokollen und Fraktionsabstimmungen) und
  von Rat/Ausschüssen (aus dem RIS, nächtlicher Abgleich, idempotent über die RIS-Id); Suche, Filter nach Quelle,
  Gremium, Jahr; Verweise auf Protokoll und Antrag.
- **Bürgeranliegen** (`/anliegen`, Modul 15): Erfassen (Kanal, Politikfeld) → Aufgabe „zuweisen“ im Korb
  Administration → Zuweisung, vorgeschlagen ist die Themenpatin/der Themenpate → Aufgabe und Push an die Person →
  Antwort. **Löschfrist:** Name und Kontaktweg 12 Monate nach Erledigung entfernen (Fristenprüfung).
- **Pressearbeit** (`/presse`, Modul 16): Redaktionskalender, Entwurf → zur Freigabe (Aufgabe im Korb Vorstand) →
  Freigabe durch den Vorstand nach dem **Vier-Augen-Prinzip** (nie die eigene Mitteilung) → versendet. Textänderungen
  nach der Freigabe setzen auf Entwurf zurück. **Pressespiegel** mit Tonlage und Bezug zur eigenen Mitteilung.
- **Kontakte** (`/kontakte`, Modul 14): gemeinsames Adressbuch mit Suche; Löschen durch Anlegende oder Geschäftsführung.
- **OParl-Adapter** (echtes RIS): `Ris:Art=OParl`, `Ris:OParl:Endpunkt` (System- oder Body-URL), optional
  `Ris:OParl:Body`. Liest Organization, Person (mit Mitgliedschaften), Meeting mit öffentlichen AgendaItems;
  Listen seitenweise über `links.next`. Ohne Einstellung bleibt das simulierte RIS aktiv.

## Iteration 5: Wissen und Dateien

- **Dateien** (`/dateien`, Modul 8):
  - Ordner „Fraktion“, „Anträge“, „Protokolle“, je Gremium und Arbeitskreis, „Wahlkampf“. Rechte aus den
    Mitgliedschaften; **vertrauliche** Dateien nur für Gremienmitglieder, Vorstand und Geschäftsführung; Helfer:innen nur
    „Wahlkampf“.
  - Upload (mehrere Dateien, höchstens 20 MB, PDF/Office/Text/Bild), Download, Löschen durch Hochladende oder
    Geschäftsführung, Prüfsumme SHA-256, Audit.
  - **Anhänge** an Anträgen, Sitzungen (Protokoll), Terminen und Wiki-Seiten.
  - Speicher über den Port `IDateiablage`: Standard lokal (`Dateiablage:Pfad`, `data/dateien`); mit
    `Dateiablage:Art=WebDav` und `Dateiablage:WebDav:Adresse/Benutzer/Passwort` in **Nextcloud** (WebDAV, Ordner im
    Desktop-Client sichtbar).
- **Wiki** (`/wiki`, Modul 20):
  - Bereiche Abläufe, Politikfelder, Gremien, Positionen, Hintergrund; Vorlagen (Ablauf, Politikfeld, Gremium).
  - Jede Änderung ist eine **Version** (wer, wann, Kommentar); Vergleich jeder Version mit dem aktuellen Stand.
  - **Verlinkung** mit `[[Titel]]`, Rückverweise, „fehlende Seiten“ mit Anlegen-Link; Dubletten beim Anlegen werden
    abgewiesen (Titelvergleich ohne Groß-/Kleinschreibung und Satzzeichen).
  - **Volltextsuche** mit der PostgreSQL-Volltextsuche (deutsche Stammformen, Präfixsuche, Ausschnitt mit Markierung).
  - Rechte: vertrauliche Seiten nur für Vorstand, Geschäftsführung und das zugeordnete Gremium.
- **KI-Schnittstelle** (Port `IKiAssistent`, vorerst regelbasierter Mock):
  - Eigenes Konto „ki“, sieht **nur nicht vertrauliche** Seiten, ändert **nie direkt**.
  - „KI jetzt prüfen lassen“ (`/wiki/vorschlaege`): findet Dubletten, veraltete Angaben (alte Jahreszahlen mit
    „aktuell/derzeit/geplant“), Lücken (neuere Fraktionsbeschlüsse zum Thema) und verwaiste Seiten.
  - Vorschläge mit **Vorher-nachher**; Vorstand oder Geschäftsführung nehmen an (neue Version „KI-Vorschlag“) oder
    lehnen ab. Hat sich die Seite seitdem geändert, ist Annehmen gesperrt (mit Begründung).
  - „KI fragen“: Antwort aus den gefundenen Seiten mit **Quellen**.
  - **REST-API** `/api/wiki/seiten`, `/api/wiki/seiten/{id}`, `/api/wiki/suche?q=`, `POST /api/wiki/vorschlaege` und
    **MCP-Server** `POST /mcp` (Werkzeuge `wiki_liste`, `wiki_lesen`, `wiki_suchen`, `wiki_vorschlagen`), jeweils mit
    `Authorization: Bearer <Ki:Schluessel>` (Entwicklung: `demo-ki-schluessel`).

## Gestaltung

Farben und Schrift stehen zentral als CSS-Variablen in `src/FraktionPerfekt.Web/wwwroot/app.css` (`:root`, oben), das
Radzen-Theme liest sie mit. Angelehnt an das CDU-Corporate-Design: „Cadenabbia“ (Türkis, `--fp-cadenabbia`) als Fläche,
„Rhöndorf“ (Dunkelblau, `--fp-rhoendorf`) für Text und Schaltflächen, Schwarz-Rot-Gold nur als dünner Streifen
(`.fp-streifen`). **Die Hex-Werte sind vorläufig** und mit dem offiziellen Markenhandbuch abzugleichen. Kontraste nach
WCAG 2.2 AA: Text auf Türkis immer dunkel. Die Hausschrift ist lizenzpflichtig und nicht eingebunden; Ersatz über
`--fp-font` (Tahoma, Helvetica, Arial).

Logo: Die Fraktion hat `CDU-Gesamtlogo_transparent_RGB.png` (dunkle Schrift, für hellen Grund) und zwei EPS-Dateien
abgelegt. Verwendet wird nur das PNG, unverändert und nur skaliert:

| Datei in `src/FraktionPerfekt.Web/wwwroot/marke` | Verwendung |
|---|---|
| `logo.png` (600 px breit) | Kopfzeile (`Fraktion:Logo`) |
| `favicon.png` (64 px) | Favicon |
| `icon-192.png`, `icon-512.png` | PWA-Symbol, Apple-Touch-Icon (Logo zentriert auf weißer Fläche) |
| `logo-druck.png` (1200 px breit) | Briefkopf der PDFs (Protokolle, Anträge) |

Die EPS-Dateien kann der Browser nicht darstellen; sie bleiben als Quelle im Projektordner.

## Bibliotheken

Erlaubt: Radzen.Blazor, EF Core + PostgreSQL (Npgsql), Serilog, Quartz.NET, xUnit, Shouldly, Bogus, Verify.
Nicht verwenden: QuestPDF, Nager.Date, MediatR, AutoMapper, FluentAssertions. Versionen zentral in `Directory.Packages.props`.

## Offen / nächste Schritte

- ~~Echte Anmeldung~~ (11/2026: Identity mit SAML, OIDC, Passwort + TOTP, Passkey); offen: Anmeldelink per Mail als Rückfall,
  Sicherheitsprüfung vor dem Echtbetrieb.
- **Echte Mail** (SMTP-Adapter); Web Push, OParl, WebDAV/Nextcloud sind als echte Adapter vorhanden, aber nur gegen
  Testdaten geprüft: OParl-Freischaltung beim Grevener RIS, Nextcloud-Zugang und VAPID-Kontakt klären.
- **Echte KI** als weiterer Adapter für `IKiAssistent` (Anbieter mit AVV oder selbst gehostet); bisher regelbasierter Mock.
- Personen und Gremien in der Oberfläche anlegen/bearbeiten (bisher Demodaten und RIS-Abgleich).
- App-Hülle für die Stores (Capacitor) und iOS-Push über die installierte PWA testen.
- Fachlich prüfen: Spenden (nur Wahlkampfkasse, Grenzen nach PartG), Abhängfristen der Sondernutzungserlaubnis,
  Löschfristen mit dem Datenschutz abstimmen.

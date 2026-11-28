# Datenbank – Tabellen und Spalten

Automatisch erzeugt aus dem EF-Modell (`DatenbankArchitekturTests`), nicht von Hand ändern; die Einleitung steht in
`docs/datenbank-einleitung.md`. Einstufung siehe `Spalteneinstufung.cs`: S = Stammdatum, V = Version, G = Vorgang, B = Beleg (eingefroren),
A = Anonymisierungsrest; **K** = Kopie und **J** = JSON/Liste sind verboten und nur während des Umbaus vorhanden.

## Bitemporale Datenhaltung

Alle veränderlichen Angaben zu Personen (Name mit Titel, Anrede, Geschlecht, Funktion, Rollen, Adressen, E-Mails, Rufnummern,
Einwilligungen) und zu Gremienmitgliedschaften werden **bitemporal** gespeichert. Es gibt zwei Zeitachsen:

| Achse | Spalten | Bedeutung |
|---|---|---|
| **Gültigkeitszeit** | `GueltigVon`, `GueltigBis` | Wann galt die Angabe in der Welt? Halboffen: `GueltigVon` einschließlich, `GueltigBis` ausschließlich (leer = offen). |
| **Erfassungszeit** | `Aenderungsvorgaenge.Am`, `ErsetztAm` | Wann wusste das System das? Ebenfalls halboffen: ab dem Zeitpunkt des Änderungsvorgangs bis `ErsetztAm` (leer = aktueller Wissensstand). |

**Änderungsvorgänge:** Wann, von wem, wie (Ersterfassung, Änderung ab Datum, Korrektur, Beendet, Abgrenzung) und warum stehen nicht an jeder
Versionszeile, sondern einmal in `Aenderungsvorgaenge`; jede Version verweist per `VorgangId` darauf. Ein Speichervorgang ist ein
Vorgang (technische Abgrenzungen bekommen einen eigenen Vorgang mit gleicher Zeit, Person und Grund). `ProtokollId` verbindet den Vorgang mit
dem Eintrag im Audit-Protokoll desselben Speichervorgangs.

**Versionen werden nie geändert oder gelöscht.** Jede Änderung – auch das Beenden einer Gültigkeit (Umzug, Rolle endet) – setzt
`ErsetztAm` an der alten Zeile und legt neue Zeilen an. So bleibt beantwortbar, was das System zu einem früheren Zeitpunkt wusste.

**Stabile Identität und Version:** `Id` ist die Zeilen-Id einer *Version*. Gegenstände, von denen eine Person mehrere haben kann, tragen
eine stabile Identität über alle Versionen: `AdressId` (eine Adresse), `NummerId` (eine Rufnummer), `AdressId` in `PersonEMails`.

**Änderung ab Datum und Korrektur:** Eine *Änderung ab Datum* (Heirat, Umzug, neues Amt) lässt die Vergangenheit stehen. Eine
*Korrektur* (Tippfehler, falsches Umzugsdatum) ersetzt die betroffenen Versionen für ihren ganzen Zeitraum; die alten bleiben mit
früherem Wissensstand abrufbar.

### Beispiel: Umzug mit nachträglicher Korrektur

Frau Muster wohnt seit 2020 in der Lindenstraße. Am 15.03.2026 meldet sie einen Umzug zum 01.08. in den Bergweg. Am 10.07. geht ein
Brief raus. Am 20.09. kommt er zurück, und sie sagt, sie sei schon zum 01.07. umgezogen.

| Zeile | Adresse | gültig von | gültig bis (einschl.) | erfasst | ersetzt | Vorgang |
|---|---|---|---|---|---|---|
| A | Lindenstr. 5 | 2020-01-01 | offen | 2020-01-10 | 2026-03-15 | Ersterfassung |
| B | Lindenstr. 5 | 2020-01-01 | 2026-07-31 | 2026-03-15 | 2026-09-20 | Ende wegen gemeldetem Umzug |
| C | Bergweg 2 | 2026-08-01 | offen | 2026-03-15 | 2026-09-20 | Umzug ab 01.08. |
| D | Lindenstr. 5 | 2020-01-01 | 2026-06-30 | 2026-09-20 | – | Korrektur |
| E | Bergweg 2 | 2026-07-01 | offen | 2026-09-20 | – | Korrektur |

- **„Wo wohnte sie am 10.07.?“** (heutiger Wissensstand) → nur nicht ersetzte Zeilen D, E → **Bergweg**.
- **„Wohin hätten wir am 10.07. geschrieben?“** (Wissensstand 10.07.) → B, C → **Lindenstraße**.

Beide Fragen beantwortet dieselbe Abfrage mit Stichtag `:tag` und Wissensstand `:bekannt`:

```sql
SELECT a.* FROM PersonAdressen a JOIN Aenderungsvorgaenge v ON v.Id = a.VorgangId
WHERE a.PersonId = :person
  AND a.GueltigVon <= :tag AND (a.GueltigBis IS NULL OR a.GueltigBis > :tag)
  AND v.Am <= :bekannt AND (a.ErsetztAm IS NULL OR a.ErsetztAm > :bekannt);
```

Im Code übernimmt das `ZeitlicheHistorie.AlsStichtag(gueltigAm, bekanntAm)`; `Person.StandAm(tag, bekannt)` liefert den ganzen Stand.

### Sortierung nach DIN 5007-2 (Collation „DIN5007_2“)

Namenslisten sortieren nach DIN 5007-2 (ä = ae, ö = oe, ü = ue, ß = ss, ohne Groß-/Kleinschreibung; Nachname ohne Vorsatz, dann Vorname,
dann Namensvorsatz – „von Berg“ steht unter B; mehrteilige Nachnamen wie „Schulze Höping Pellengahr“ sind kein Vorsatz). Es gibt **keinen
gespeicherten Sortierschlüssel**: `PersonNamen.Nachname`, `Vorname` und `Namensvorsatz` tragen die Collation `DIN5007_2`, eine
ICU-Collation des PostgreSQL-Servers (`de-DE-u-co-phonebk`, Telefonbuch-Sortierung; angelegt per Migration). Der Index
`IX_PersonNamen_DIN5007` (Nachname, Vorname, Namensvorsatz) bedient `ORDER BY … LIMIT` direkt (geprüft per `EXPLAIN` in `Din5007Tests`).
Anders als früher die SQLite-Collation kennt jedes Werkzeug (psql, pg_dump, DBeaver) sie – Lesen, Sortieren und Schreiben gehen auch dort.

### Speicherformen (Datenbank-Regeln 4 und 5, PostgreSQL seit 25.11.2026)

| Art | Speicherform | Beispiel |
|---|---|---|
| Ids | `uuid` (16 Byte), UUIDv7 (zeitlich sortiert), zentral über `Ids.Neu()` | `019a9e63-02c7-7544-…` |
| Zeitpunkte (Erfassung, Protokoll, Fristen) | `timestamptz` in UTC, auf Millisekunden gekürzt | `2026-11-15 08:00:00.123+00` |
| Kalendertage (Gültigkeit, Beschlussdatum) | `date`, offenes Ende `infinity` (im Programm `DateOnly.MaxValue`) | `2025-11-01` |
| Termine mit Uhrzeit | `timestamptz` in UTC; je Termin mit dem an diesem Tag gültigen Versatz aus der Ortszeit umgerechnet | dienstags 19:00 → Winter 18:00 UTC, Sommer 17:00 UTC |

Umrechnungen zwischen Ortszeit und UTC laufen zentral über `Ortszeit` (Zeitzone aus der Mandanten-Konfiguration, ersatzweise die
Systemzeitzone). Weil die Spalten ihre eigenen Typen haben, sind sie mit jedem Werkzeug direkt lesbar; die früheren Sichten `v_…` (nötig
für BLOB-Ids und Zahlen-Tage in SQLite) gibt es nicht mehr.

**Volltextsuche im Wiki:** Tabelle `WikiSuche` (nicht im EF-Modell) mit berechnetem Suchvektor (`german`, Titel vor Text) und GIN-Index.

**Geheime Abstimmung:** Stimmzettel haben eine zufällige Id (UUIDv4), keine Person, keinen Zeitpunkt. Jede Stimmabgabe schreibt alle Zettel
der Abstimmung in derselben Transaktion neu und gemischt – danach tragen alle dieselbe Transaktionsnummer (`xmin`) und liegen in
zufälliger Reihenfolge; die Reihenfolge der Abgabe ist so weder an Zeilenposition noch Transaktion ablesbar (früher SQLite `WITHOUT ROWID`).

### Keine Kopien

Die Datenbank ist in 3. Normalform: Es gibt keine Spalten, die Werte aus anderen Tabellen oder Versionen kopieren. Der aktuelle Stand
wird zur Abfragezeit aus den Versionen berechnet. Ausnahmen sind ausdrücklich als **Beleg** eingestuft (eingefrorene Werte wie
Empfänger einer versandten Mail oder Spender auf der Quittung).

## Übersicht

- [Abwesenheiten](#abwesenheiten) – 7 Spalten
- [Aenderungsvorgaenge](#aenderungsvorgaenge) – 6 Spalten
- [Aenderungsvorschlaege](#aenderungsvorschlaege) – 10 Spalten
- [Amtszeiten](#amtszeiten) – 9 Spalten
- [Anfragen](#anfragen) – 13 Spalten
- [AnmeldeClaims](#anmeldeclaims) – 4 Spalten
- [AnmeldePasskeys](#anmeldepasskeys) – 2 Spalten
- [AnmeldeTokens](#anmeldetokens) – 4 Spalten
- [AnmeldeVerknuepfungen](#anmeldeverknuepfungen) – 4 Spalten
- [Anmeldekonten](#anmeldekonten) – 16 Spalten
- [Antraege](#antraege) – 13 Spalten
- [AntragFassungen](#antragfassungen) – 7 Spalten
- [AntragKommentare](#antragkommentare) – 10 Spalten
- [Aufgaben](#aufgaben) – 16 Spalten
- [Auslagen](#auslagen) – 15 Spalten
- [BeamerZugaenge](#beamerzugaenge) – 7 Spalten
- [Beschluesse](#beschluesse) – 19 Spalten
- [Besetzungsanfragen](#besetzungsanfragen) – 11 Spalten
- [Besetzungsmeldungen](#besetzungsmeldungen) – 5 Spalten
- [BildVerwendungen](#bildverwendungen) – 5 Spalten
- [Bilder](#bilder) – 11 Spalten
- [Buchungen](#buchungen) – 11 Spalten
- [Buergeranliegen](#buergeranliegen) – 13 Spalten
- [Dateien](#dateien) – 14 Spalten
- [Gebiete](#gebiete) – 11 Spalten
- [Gremien](#gremien) – 4 Spalten
- [GremiumVersionen](#gremiumversionen) – 9 Spalten
- [Haushaltsposten](#haushaltsposten) – 5 Spalten
- [Impressum](#impressum) – 4 Spalten
- [KalenderAbos](#kalenderabos) – 6 Spalten
- [Kampagnen](#kampagnen) – 9 Spalten
- [Kandidaturen](#kandidaturen) – 6 Spalten
- [Kassenbuchungen](#kassenbuchungen) – 11 Spalten
- [Kommentare](#kommentare) – 11 Spalten
- [Kontakte](#kontakte) – 11 Spalten
- [Mitgliedschaften](#mitgliedschaften) – 4 Spalten
- [MitgliedschaftsVersionen](#mitgliedschaftsversionen) – 10 Spalten
- [PersonAdressen](#personadressen) – 13 Spalten
- [PersonEMails](#personemails) – 10 Spalten
- [PersonEinwilligungen](#personeinwilligungen) – 8 Spalten
- [PersonMerkmale](#personmerkmale) – 8 Spalten
- [PersonNamen](#personnamen) – 11 Spalten
- [PersonRollen](#personrollen) – 7 Spalten
- [PersonRufnummern](#personrufnummern) – 12 Spalten
- [Personen](#personen) – 4 Spalten
- [Plakate](#plakate) – 14 Spalten
- [Postausgang](#postausgang) – 16 Spalten
- [Presseartikel](#presseartikel) – 10 Spalten
- [Pressemitteilungen](#pressemitteilungen) – 12 Spalten
- [Protokoll](#protokoll) – 10 Spalten
- [PushAbos](#pushabos) – 8 Spalten
- [Ressourcen](#ressourcen) – 6 Spalten
- [Rundschreiben](#rundschreiben) – 12 Spalten
- [Sitzungen](#sitzungen) – 14 Spalten
- [Sitzungsanwesenheiten](#sitzungsanwesenheiten) – 4 Spalten
- [SmartstatistikDimensionen](#smartstatistikdimensionen) – 4 Spalten
- [SmartstatistikFilter](#smartstatistikfilter) – 4 Spalten
- [Smartstatistiken](#smartstatistiken) – 9 Spalten
- [Smartstatistiklaeufe](#smartstatistiklaeufe) – 9 Spalten
- [SmartstatistiklaufPersonen](#smartstatistiklaufpersonen) – 3 Spalten
- [Spenden](#spenden) – 9 Spalten
- [Stimmberechtigungen](#stimmberechtigungen) – 3 Spalten
- [Stimmen](#stimmen) – 5 Spalten
- [Stimmvermerke](#stimmvermerke) – 4 Spalten
- [Stimmzettel](#stimmzettel) – 3 Spalten
- [Teilnahmen](#teilnahmen) – 6 Spalten
- [TerminErinnerungen](#terminerinnerungen) – 4 Spalten
- [TerminTodos](#termintodos) – 7 Spalten
- [Termine](#termine) – 14 Spalten
- [Themenpaten](#themenpaten) – 4 Spalten
- [TicketKommentare](#ticketkommentare) – 5 Spalten
- [Tickets](#tickets) – 15 Spalten
- [TodoVorlagen](#todovorlagen) – 2 Spalten
- [TodoVorlagenPunkte](#todovorlagenpunkte) – 4 Spalten
- [Tops](#tops) – 14 Spalten
- [UmfrageOptionen](#umfrageoptionen) – 6 Spalten
- [Umfragen](#umfragen) – 18 Spalten
- [Vertretungsanfragen](#vertretungsanfragen) – 8 Spalten
- [Vertretungsfaelle](#vertretungsfaelle) – 9 Spalten
- [Vertretungskandidaten](#vertretungskandidaten) – 4 Spalten
- [Wahlen](#wahlen) – 14 Spalten
- [WikiSeiten](#wikiseiten) – 7 Spalten
- [WikiVersionen](#wikiversionen) – 8 Spalten
- [WikiVorschlaege](#wikivorschlaege) – 12 Spalten

## Abwesenheiten

Klasse: `FraktionPerfekt.Domain.Vertretung.Abwesenheit`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| Bis | date | ja | Index | G |  |
| ErfasstAm | timestamp with time zone | ja |  | G |  |
| Grund | character varying(500)(500) |  |  | G |  |
| PersonId | uuid | ja | → Personen, Index | G |  |
| Von | date | ja | Index | G |  |
| ZurueckgezogenAm | timestamp with time zone |  |  | G |  |

Indizes: (PersonId, Von); (Von, Bis)

## Aenderungsvorgaenge

Klasse: `FraktionPerfekt.Domain.Gemeinsam.Erfassung`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel |
| Am | timestamp with time zone | ja | Index | G | Wissenszeit: erfasst am (für alle Versionen des Vorgangs) |
| Art | character varying(40)(40) | ja |  | G | Ersterfassung, Änderung ab Datum, Korrektur, Beendet, Abgrenzung |
| Grund | character varying(500)(500) | ja |  | G | Grund bzw. Nachweis |
| ProtokollId | uuid |  | Index | G | Eintrag im Audit-Protokoll desselben Speichervorgangs |
| Von | character varying(200)(200) | ja |  | B | wer erfasst hat (Name und Rolle bzw. Automatik), eingefroren wie im Audit-Protokoll |

Indizes: (Am); (ProtokollId)

## Aenderungsvorschlaege

Klasse: `FraktionPerfekt.Domain.Antraege.Aenderungsvorschlag`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| Alt | text | ja |  | G |  |
| Am | timestamp with time zone | ja |  | G |  |
| AntragId | uuid | ja | Index | G |  |
| Begruendung | text |  |  | G |  |
| EntschiedenVonPersonId | uuid |  |  | G |  |
| Fassung | integer | ja |  | G |  |
| Neu | text | ja |  | G |  |
| PersonId | uuid | ja |  | G |  |
| Status | character varying(40)(40) | ja |  | G |  |

Indizes: (AntragId)

## Amtszeiten

Klasse: `FraktionPerfekt.Domain.Abstimmungen.Amtszeit`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | B | Schlüssel (Zeilen-Id) |
| Amt | character varying(40)(40) | ja |  | B |  |
| Bezeichnung | character varying(200)(200) |  |  | B |  |
| Bis | date |  |  | B | letzter Tag; endet früher, wenn jemand anderes gewählt wird |
| GremiumId | uuid |  |  | B |  |
| NeuwahlErinnertAm | timestamp with time zone |  |  | G |  |
| PersonId | uuid | ja | Index | B | Amtsinhaber:in laut angenommener Wahl (Rolle und Funktion bitemporal an der Person) |
| Von | date | ja |  | B |  |
| WahlId | uuid | ja | Index | B |  |

Indizes: (PersonId); (WahlId)

## Anfragen

Klasse: `FraktionPerfekt.Domain.Politik.Anfrage`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| Antwort | text |  |  | G |  |
| AutorPersonId | uuid | ja |  | G |  |
| BeantwortetAm | date |  |  | G |  |
| EingereichtAm | date |  |  | G |  |
| ErinnertAm | timestamp with time zone |  |  | G |  |
| ErstelltAm | timestamp with time zone | ja |  | G |  |
| FristBis | date |  |  | G |  |
| GremiumId | uuid |  |  | G |  |
| Status | character varying(40)(40) | ja | Index | G |  |
| Text | text | ja |  | G |  |
| Thema | text |  |  | G |  |
| Titel | text | ja |  | G |  |

Indizes: (Status)

## AnmeldeClaims

Klasse: `Microsoft.AspNetCore.Identity.IdentityUserClaim`1[[System.Guid, System.Private.CoreLib, Version=11.0.0.0, Culture=neutral, PublicKeyToken=7cec85d7bea7798e]]`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | integer | ja | PK | S | Schlüssel (Zeilen-Id) |
| ClaimType | text |  |  | S | ASP.NET Core Identity (vorgegeben) |
| ClaimValue | text |  |  | S |  |
| UserId | uuid | ja | → Anmeldekonten, Index | S | Anmeldekonto |

Indizes: (UserId)

## AnmeldePasskeys

Klasse: `Microsoft.AspNetCore.Identity.IdentityUserPasskey`1[[System.Guid, System.Private.CoreLib, Version=11.0.0.0, Culture=neutral, PublicKeyToken=7cec85d7bea7798e]]`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| CredentialId | bytea(1024) | ja | PK | S | Schlüssel: Kennung des Passkeys (WebAuthn); Daten als JSON von ASP.NET Core Identity |
| UserId | uuid | ja | → Anmeldekonten, Index | S | Anmeldekonto |

Indizes: (UserId)

## AnmeldeTokens

Klasse: `Microsoft.AspNetCore.Identity.IdentityUserToken`1[[System.Guid, System.Private.CoreLib, Version=11.0.0.0, Culture=neutral, PublicKeyToken=7cec85d7bea7798e]]`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| LoginProvider | character varying(128)(128) | ja | PK | S | ASP.NET Core Identity (TOTP-Schlüssel geschützt, Wiederherstellungscodes) |
| Name | character varying(128)(128) | ja | PK | S |  |
| UserId | uuid | ja | PK, → Anmeldekonten | S | Anmeldekonto |
| Value | text |  |  | S |  |

## AnmeldeVerknuepfungen

Klasse: `Microsoft.AspNetCore.Identity.IdentityUserLogin`1[[System.Guid, System.Private.CoreLib, Version=11.0.0.0, Culture=neutral, PublicKeyToken=7cec85d7bea7798e]]`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| LoginProvider | character varying(128)(128) | ja | PK | S | SAML bzw. OIDC |
| ProviderKey | character varying(128)(128) | ja | PK | S | dauerhafte Kennung beim Identitätsdienst |
| ProviderDisplayName | text |  |  | S |  |
| UserId | uuid | ja | → Anmeldekonten, Index | S | Anmeldekonto |

Indizes: (UserId)

## Anmeldekonten

Klasse: `FraktionPerfekt.Infrastructure.Zugang.Anmeldekonto`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | S | Schlüssel = Id der Person |
| AccessFailedCount | integer | ja |  | S | Fehlversuche (Sperre) |
| ConcurrencyStamp | text |  |  | S |  |
| Email | character varying(256)(256) |  |  | S |  |
| EmailConfirmed | boolean | ja |  | S |  |
| LetzteAnmeldung | timestamp with time zone |  |  | S |  |
| LockoutEnabled | boolean | ja |  | S |  |
| LockoutEnd | timestamp with time zone |  |  | S | gesperrt bis |
| NormalizedEmail | character varying(256)(256) |  | Index | S |  |
| NormalizedUserName | character varying(100)(100) |  | eindeutig | S |  |
| PasswordHash | text |  |  | S | PBKDF2 (ASP.NET Core Identity) |
| PhoneNumber | character varying(256)(256) |  |  | S | ungenutzt (Identity) |
| PhoneNumberConfirmed | boolean | ja |  | S | ungenutzt (Identity) |
| SecurityStamp | text |  |  | S | Sicherheitsstempel: Änderung beendet Sitzungen |
| TwoFactorEnabled | boolean | ja |  | S | TOTP eingerichtet |
| UserName | character varying(100)(100) |  |  | S | Benutzerkennung der Person |

Indizes: (NormalizedEmail); (NormalizedUserName) eindeutig

## Antraege

Klasse: `FraktionPerfekt.Domain.Antraege.Antrag`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| AbstimmungId | uuid |  |  | G |  |
| AutorPersonId | uuid | ja |  | G |  |
| EingereichtAm | timestamp with time zone |  |  | G |  |
| ErstelltAm | timestamp with time zone | ja |  | G |  |
| GeaendertAm | timestamp with time zone | ja |  | G |  |
| Nummer | text |  | Index | G |  |
| SitzungTerminId | uuid |  |  | G |  |
| Status | character varying(40)(40) | ja | Index | G |  |
| Thema | text |  |  | G |  |
| Titel | text | ja |  | G |  |
| Vermerk | text |  |  | G |  |
| ZielGremiumId | uuid |  |  | G |  |

Indizes: (Nummer); (Status)

## AntragFassungen

Klasse: `FraktionPerfekt.Domain.Antraege.AntragFassung`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| Am | timestamp with time zone | ja |  | G |  |
| AntragId | uuid | ja | eindeutig | G |  |
| Notiz | text |  |  | G |  |
| Nummer | integer | ja | eindeutig | G |  |
| PersonId | uuid | ja |  | G |  |
| Text | text | ja |  | G |  |

Indizes: (AntragId, Nummer) eindeutig

## AntragKommentare

Klasse: `FraktionPerfekt.Domain.Antraege.AntragKommentar`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| Am | timestamp with time zone | ja |  | G |  |
| AntragId | uuid | ja | Index | G |  |
| Erledigt | boolean | ja |  | G |  |
| Fassung | integer | ja |  | G |  |
| Korrekturgrund | text |  |  | G | Begründung des Zurückziehens (Korrekturregel) |
| PersonId | uuid | ja |  | G |  |
| Text | text | ja |  | G |  |
| Zitat | text |  |  | G |  |
| ZurueckgezogenAm | timestamp with time zone |  |  | G |  |

Indizes: (AntragId)

## Aufgaben

Klasse: `FraktionPerfekt.Domain.Aufgaben.Aufgabe`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| Anlass | character varying(60)(60) | ja | Index | G |  |
| AnlassId | uuid | ja | Index | G |  |
| Beschreibung | character varying(2000)(2000) |  |  | G |  |
| ErinnertAm | timestamp with time zone |  |  | G |  |
| ErledigtAm | timestamp with time zone |  |  | G |  |
| ErledigtVonPersonId | uuid |  |  | G | wer erledigt hat; leer = Automatik |
| ErstelltAm | timestamp with time zone | ja |  | G |  |
| FaelligAm | timestamp with time zone |  |  | G |  |
| Status | character varying(40)(40) | ja | Index | G |  |
| Thema | text |  |  | G |  |
| Titel | character varying(300)(300) | ja |  | G |  |
| Vermerk | character varying(2000)(2000) |  |  | G |  |
| Ziel | character varying(300)(300) | ja |  | G |  |
| ZugewiesenPersonId | uuid |  |  | G |  |
| Zustaendig | character varying(40)(40) |  | Index | G |  |

Indizes: (Anlass, AnlassId); (Status, Zustaendig)

## Auslagen

Klasse: `FraktionPerfekt.Domain.Finanzen.Auslage` – Auslagenbeleg mit Datei (eingefroren nach Auszahlung)

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | B | Schlüssel (Zeilen-Id) |
| AusgezahltAm | timestamp with time zone |  |  | B |  |
| BelegName | text |  |  | B | Dateiname des Belegs (kein Personenname) |
| BelegSchluessel | text |  |  | B |  |
| BelegTyp | text |  |  | B |  |
| Betrag | numeric | ja |  | B |  |
| Datum | date | ja |  | B |  |
| EingereichtAm | timestamp with time zone | ja |  | B |  |
| EntschiedenVonPersonId | uuid |  |  | B |  |
| Kasse | character varying(40)(40) | ja |  | B |  |
| PersonId | uuid | ja |  | B |  |
| PostenId | uuid |  |  | B |  |
| Status | character varying(40)(40) | ja | Index | B |  |
| Vermerk | text |  |  | B |  |
| Zweck | text | ja |  | B |  |

Indizes: (Status)

## BeamerZugaenge

Klasse: `FraktionPerfekt.Domain.Sitzungen.BeamerZugang`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| ErstelltAm | timestamp with time zone | ja |  | G |  |
| ErstelltVonPersonId | uuid | ja |  | G |  |
| GesperrtAm | timestamp with time zone |  |  | G |  |
| GueltigBis | timestamp with time zone | ja |  | G |  |
| SitzungId | uuid | ja | Index | G |  |
| TokenHash | character varying(64)(64) | ja | eindeutig | G | SHA-256 des Beamer-Tokens (das Token selbst wird nicht gespeichert) |

Indizes: (SitzungId); (TokenHash) eindeutig

## Beschluesse

Klasse: `FraktionPerfekt.Domain.Sitzungen.Beschluss`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| AntragId | uuid |  |  | G |  |
| Datum | date | ja | Index | G |  |
| Enthaltung | integer | ja |  | G |  |
| ErfasstAm | timestamp with time zone |  |  | G |  |
| ErfasstVonPersonId | uuid |  |  | G |  |
| Ergebnis | character varying(40)(40) | ja |  | G |  |
| GremiumId | uuid |  |  | G |  |
| Ja | integer | ja |  | G |  |
| Korrekturgrund | text |  |  | G | Begründung des Zurückziehens (Korrekturregel) |
| Nein | integer | ja |  | G |  |
| Quelle | character varying(40)(40) | ja |  | G |  |
| RisId | text |  |  | G |  |
| SitzungId | uuid |  |  | G |  |
| Text | text | ja |  | G |  |
| Titel | text | ja |  | G |  |
| TopId | uuid |  |  | G |  |
| UmfrageId | uuid |  |  | G | Beschluss aus einer Abstimmung im Sitzungsmodus |
| ZurueckgezogenAm | timestamp with time zone |  |  | G |  |

Indizes: (Datum)

## Besetzungsanfragen

Klasse: `FraktionPerfekt.Domain.Termine.Besetzungsanfrage`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| Bericht | text |  |  | G |  |
| BerichtAm | timestamp with time zone |  |  | G |  |
| BerichtVonPersonId | uuid |  |  | G |  |
| ErstelltAm | timestamp with time zone | ja |  | G |  |
| ErstelltVonPersonId | uuid | ja |  | G |  |
| Frist | timestamp with time zone | ja |  | G |  |
| Hinweis | text |  |  | G |  |
| Modus | character varying(40)(40) | ja |  | G |  |
| Plaetze | integer | ja |  | G |  |
| TerminId | uuid | ja | eindeutig | G |  |

Indizes: (TerminId) eindeutig

## Besetzungsmeldungen

Klasse: `FraktionPerfekt.Domain.Termine.Besetzungsmeldung`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| Am | timestamp with time zone | ja |  | G |  |
| AnfrageId | uuid | ja | eindeutig | G |  |
| PersonId | uuid | ja | eindeutig | G |  |
| Status | character varying(40)(40) | ja |  | G |  |

Indizes: (AnfrageId, PersonId) eindeutig

## BildVerwendungen

Klasse: `FraktionPerfekt.Domain.Wissen.BildVerwendung`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| Am | timestamp with time zone | ja |  | G |  |
| BezugArt | text | ja | eindeutig | G |  |
| BezugId | uuid | ja | eindeutig | G |  |
| BildId | uuid | ja | eindeutig | G |  |

Indizes: (BezugArt, BezugId); (BildId, BezugArt, BezugId) eindeutig

## Bilder

Klasse: `FraktionPerfekt.Domain.Wissen.Bild`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| Am | timestamp with time zone | ja |  | G |  |
| Breite | integer | ja |  | G |  |
| GeloeschtAm | timestamp with time zone |  |  | G |  |
| Groesse | bigint | ja |  | G |  |
| HochgeladenVonPersonId | uuid | ja |  | G |  |
| Hoehe | integer | ja |  | G |  |
| OriginalName | text | ja |  | G | ursprünglicher Dateiname (kein Personenname) |
| Schluessel | text | ja |  | G |  |
| Sha256 | text | ja | Index | G |  |
| Typ | text | ja |  | G |  |

Indizes: (Sha256)

## Buchungen

Klasse: `FraktionPerfekt.Domain.Ressourcen.Buchung`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| Bis | timestamp with time zone | ja |  | G |  |
| EntschiedenVonPersonId | uuid |  |  | G |  |
| ErstelltAm | timestamp with time zone | ja |  | G |  |
| PersonId | uuid | ja |  | G |  |
| RessourceId | uuid | ja | Index | G |  |
| Status | character varying(40)(40) | ja |  | G |  |
| TerminId | uuid |  |  | G |  |
| Vermerk | text |  |  | G |  |
| Von | timestamp with time zone | ja | Index | G |  |
| Zweck | text | ja |  | G |  |

Indizes: (RessourceId, Von)

## Buergeranliegen

Klasse: `FraktionPerfekt.Domain.Politik.Buergeranliegen`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| Anonymisiert | boolean | ja |  | G | Kennzeichen: personenbezogene Angaben nach Löschfrist entfernt |
| Antwort | text |  |  | G |  |
| Betreff | text | ja |  | G |  |
| Eingang | timestamp with time zone | ja |  | G |  |
| ErledigtAm | timestamp with time zone |  |  | G |  |
| Kanal | character varying(40)(40) | ja |  | G |  |
| Kontaktweg | text |  |  | G |  |
| Name | text | ja |  | G | Name der Bürgerin bzw. des Bürgers (eigenes Datum des Anliegens, nach Frist anonymisiert) |
| Status | character varying(40)(40) | ja | Index | G |  |
| Text | text | ja |  | G |  |
| Thema | text |  |  | G |  |
| ZugewiesenPersonId | uuid |  |  | G |  |

Indizes: (Status)

## Dateien

Klasse: `FraktionPerfekt.Domain.Wissen.Datei`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| Am | timestamp with time zone | ja |  | G |  |
| BezugArt | text |  | Index | G |  |
| BezugId | uuid |  | Index | G |  |
| GeloeschtAm | timestamp with time zone |  |  | G |  |
| GremiumId | uuid |  |  | G |  |
| Groesse | bigint | ja |  | G |  |
| HochgeladenVonPersonId | uuid | ja |  | G |  |
| Name | text | ja |  | G | Dateiname (kein Personenname) |
| Ordner | text | ja | Index | G |  |
| Schluessel | text | ja |  | G |  |
| Sha256 | text | ja |  | G |  |
| Typ | text | ja |  | G |  |
| Vertraulich | boolean | ja |  | G |  |

Indizes: (Ordner); (BezugArt, BezugId)

## Gebiete

Klasse: `FraktionPerfekt.Domain.Kampagnen.Gebiet`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | S | Schlüssel (Zeilen-Id) |
| Art | character varying(40)(40) | ja |  | S |  |
| Beschreibung | text |  |  | S |  |
| Breite | double precision |  |  | S |  |
| ErledigtAm | timestamp with time zone |  |  | S |  |
| KampagneId | uuid | ja | → Kampagnen, Index | S |  |
| Laenge | double precision |  |  | S |  |
| Name | text | ja |  | S | Name des Plakatier-/Verteilgebiets |
| Status | character varying(40)(40) | ja |  | S |  |
| Vermerk | text |  |  | S |  |
| ZugeteiltPersonId | uuid |  |  | S |  |

Indizes: (KampagneId)

## Gremien

Klasse: `FraktionPerfekt.Domain.Gremien.Gremium`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | S | Schlüssel (Zeilen-Id) |
| Art | character varying(40)(40) | ja |  | S |  |
| RisId | character varying(200)(200) |  | eindeutig | S |  |
| Sortierung | integer | ja |  | S |  |

Indizes: (RisId) eindeutig

## GremiumVersionen

Klasse: `FraktionPerfekt.Domain.Gremien.GremiumVersion`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | V | Zeilen-Id = Version |
| Aktiv | boolean | ja |  | V | Gremium aktiv |
| ErsetztAm | timestamp with time zone |  |  | V | Wissenszeit: ersetzt am, leer = aktuell |
| GremiumId | uuid | ja | → Gremien, Index | V |  |
| GueltigBis | date | ja |  | V | Gültigkeit bis (ausschließlich), leer = offen |
| GueltigVon | date | ja | Index | V | Gültigkeit von (einschließlich) |
| Kurzname | character varying(60)(60) | ja |  | V | Kurzname laut RIS |
| Name | character varying(300)(300) | ja |  | V | Name laut RIS |
| VorgangId | uuid | ja | → Aenderungsvorgaenge, Index | V | Änderungsvorgang (wann, wer, wie, warum), Tabelle Aenderungsvorgaenge |

Indizes: (VorgangId); (GremiumId, GueltigVon)

## Haushaltsposten

Klasse: `FraktionPerfekt.Domain.Finanzen.Haushaltsposten`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | S | Schlüssel (Zeilen-Id) |
| Ansatz | numeric | ja |  | S |  |
| Bezeichnung | text | ja |  | S |  |
| Jahr | integer | ja | Index | S |  |
| Kasse | character varying(40)(40) | ja | Index | S |  |

Indizes: (Kasse, Jahr)

## Impressum

Klasse: `FraktionPerfekt.Domain.Dokumentation.Impressum`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (genau ein Eintrag) |
| GeaendertAm | timestamp with time zone | ja |  | G |  |
| GeaendertVonPersonId | uuid |  |  | G | wer zuletzt geändert hat |
| Text | character varying(8000)(8000) |  |  | G | Impressum als Markdown; leer = Platzhalter |

## KalenderAbos

Klasse: `FraktionPerfekt.Domain.Termine.KalenderAbo`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | S | Schlüssel (Zeilen-Id) |
| ErstelltAm | timestamp with time zone | ja |  | S |  |
| PersonId | uuid | ja | → Personen, Index | S |  |
| TokenHash | character varying(64)(64) | ja | eindeutig | S |  |
| WiderrufenAm | timestamp with time zone |  |  | S |  |
| ZuletztAbgerufenAm | timestamp with time zone |  |  | S |  |

Indizes: (PersonId); (TokenHash) eindeutig

## Kampagnen

Klasse: `FraktionPerfekt.Domain.Kampagnen.Kampagne`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| AngelegtAm | timestamp with time zone | ja |  | G |  |
| AngelegtVonPersonId | uuid |  |  | G |  |
| Beginn | date |  |  | G |  |
| Beschreibung | text |  |  | G |  |
| Ende | date |  |  | G |  |
| Name | character varying(200)(200) | ja |  | G | Name der Kampagne |
| Status | character varying(40)(40) | ja | Index | G |  |
| Wahltag | date |  |  | G |  |

Indizes: (Status)

## Kandidaturen

Klasse: `FraktionPerfekt.Domain.Abstimmungen.Kandidatur`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| Am | timestamp with time zone | ja |  | G |  |
| PersonId | uuid | ja | Index | G |  |
| VorgeschlagenVonPersonId | uuid | ja |  | G |  |
| WahlId | uuid | ja | Index | G |  |
| ZurueckgezogenAm | timestamp with time zone |  |  | G |  |

Indizes: (WahlId, PersonId)

## Kassenbuchungen

Klasse: `FraktionPerfekt.Domain.Finanzen.Kassenbuchung` – Kassenbuch: Buchungen (eingefroren, GoBD)

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | B | Schlüssel (Zeilen-Id) |
| Betrag | numeric | ja |  | B |  |
| Datum | date | ja | Index | B |  |
| Einnahme | boolean | ja |  | B |  |
| ErfasstAm | timestamp with time zone | ja |  | B |  |
| ErfasstVonPersonId | uuid | ja |  | B |  |
| Kasse | character varying(40)(40) | ja | Index | B |  |
| PostenId | uuid |  |  | B |  |
| Quelle | character varying(40)(40) | ja |  | B |  |
| QuelleId | uuid |  |  | B |  |
| Text | text | ja |  | B |  |

Indizes: (Kasse, Datum)

## Kommentare

Klasse: `FraktionPerfekt.Domain.Dokumentation.Kommentar`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| Abschnitt | character varying(200)(200) | ja | Index | G | Anker der Überschrift |
| AbschnittTitel | character varying(300)(300) | ja |  | B | Überschrift zum Zeitpunkt des Kommentars (kann sich im Dokument später ändern) |
| Am | timestamp with time zone | ja |  | G |  |
| AntwortAuf | uuid |  | Index | G |  |
| Dokument | character varying(200)(200) | ja | Index | G |  |
| Erledigt | boolean | ja |  | G |  |
| ErledigtAm | timestamp with time zone |  |  | G |  |
| ErledigtVonPersonId | uuid |  |  | G | wer als erledigt markiert hat |
| Text | character varying(4000)(4000) | ja |  | G |  |
| VerfasstVonPersonId | uuid |  |  | G | Verfasser; Name zur Laufzeit |

Indizes: (AntwortAuf); (Dokument, Abschnitt)

## Kontakte

Klasse: `FraktionPerfekt.Domain.Politik.Kontakt`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | S | Schlüssel (Zeilen-Id) |
| AngelegtAm | timestamp with time zone | ja |  | S |  |
| AngelegtVonPersonId | uuid | ja |  | S |  |
| EMail | text |  |  | S |  |
| Funktion | text |  |  | S |  |
| GeaendertAm | timestamp with time zone | ja |  | S |  |
| Name | text | ja | Index | S | Name des externen Kontakts (eigenes Datum) |
| Notiz | text |  |  | S |  |
| Organisation | text |  |  | S |  |
| Telefon | text |  |  | S |  |
| Themen | text |  |  | S |  |

Indizes: (Name)

## Mitgliedschaften

Klasse: `FraktionPerfekt.Domain.Gremien.Mitgliedschaft`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | S | Schlüssel (Zeilen-Id) |
| GremiumId | uuid | ja | → Gremien, Index | S |  |
| PersonId | uuid | ja | → Personen, Index | S |  |
| RisId | character varying(200)(200) |  | eindeutig | S |  |

Indizes: (GremiumId); (PersonId); (RisId) eindeutig

## MitgliedschaftsVersionen

Klasse: `FraktionPerfekt.Domain.Gremien.MitgliedschaftsVersion`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | V | Zeilen-Id = Version |
| Amt | character varying(40)(40) | ja |  | V | Vorsitz oder Stellvertretung des Vorsitzes (RIS) |
| ErsetztAm | timestamp with time zone |  |  | V | Wissenszeit: ersetzt am, leer = aktuell |
| Funktion | character varying(40)(40) | ja |  | V |  |
| FunktionText | character varying(200)(200) |  |  | V | Funktionsbezeichnung wie im RIS |
| GueltigBis | date | ja |  | V | Gültigkeit bis (ausschließlich), leer = offen |
| GueltigVon | date | ja | Index | V | Gültigkeit von (einschließlich) |
| MitgliedschaftId | uuid | ja | → Mitgliedschaften, Index | V |  |
| Rang | integer |  |  | V |  |
| VorgangId | uuid | ja | → Aenderungsvorgaenge, Index | V | Änderungsvorgang (wann, wer, wie, warum), Tabelle Aenderungsvorgaenge |

Indizes: (VorgangId); (MitgliedschaftId, GueltigVon)

## PersonAdressen

Klasse: `FraktionPerfekt.Domain.Personen.Postadresse`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | V | Zeilen-Id = Version |
| AdressId | uuid | ja | Index | V |  |
| Bereich | character varying(20)(20) | ja |  | V |  |
| Bevorzugt | boolean | ja |  | V |  |
| ErsetztAm | timestamp with time zone |  |  | V | Wissenszeit: ersetzt am, leer = aktuell |
| GueltigBis | date | ja |  | V | Gültigkeit bis (ausschließlich), leer = offen |
| GueltigVon | date | ja | Index | V | Gültigkeit von (einschließlich) |
| Ort | character varying(100)(100) | ja |  | V |  |
| PersonId | uuid | ja | → Personen, Index | V |  |
| Postleitzahl | character varying(10)(10) | ja |  | V |  |
| Strasse | character varying(200)(200) | ja |  | V |  |
| VorgangId | uuid | ja | → Aenderungsvorgaenge, Index | V | Änderungsvorgang (wann, wer, wie, warum), Tabelle Aenderungsvorgaenge |
| Zusatz | character varying(200)(200) |  |  | V |  |

Indizes: (AdressId); (VorgangId); (PersonId, GueltigVon)

## PersonEMails

Klasse: `FraktionPerfekt.Domain.Personen.EMailAdresse`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | V | Zeilen-Id = Version |
| AdressId | uuid | ja | Index | V |  |
| Adresse | character varying(320)(320) | ja |  | V |  |
| Bereich | character varying(20)(20) | ja |  | V |  |
| Bevorzugt | boolean | ja |  | V |  |
| ErsetztAm | timestamp with time zone |  |  | V | Wissenszeit: ersetzt am, leer = aktuell |
| GueltigBis | date | ja |  | V | Gültigkeit bis (ausschließlich), leer = offen |
| GueltigVon | date | ja | Index | V | Gültigkeit von (einschließlich) |
| PersonId | uuid | ja | → Personen, Index | V |  |
| VorgangId | uuid | ja | → Aenderungsvorgaenge, Index | V | Änderungsvorgang (wann, wer, wie, warum), Tabelle Aenderungsvorgaenge |

Indizes: (AdressId); (VorgangId); (PersonId, GueltigVon)

## PersonEinwilligungen

Klasse: `FraktionPerfekt.Domain.Personen.Einwilligung`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | V | Zeilen-Id = Version |
| ErsetztAm | timestamp with time zone |  |  | V | Wissenszeit: ersetzt am, leer = aktuell |
| Erteilt | boolean | ja |  | V |  |
| GueltigBis | date | ja |  | V | Gültigkeit bis (ausschließlich), leer = offen |
| GueltigVon | date | ja | Index | V | Gültigkeit von (einschließlich) |
| PersonId | uuid | ja | → Personen, Index | V |  |
| VorgangId | uuid | ja | → Aenderungsvorgaenge, Index | V | Änderungsvorgang (wann, wer, wie, warum), Tabelle Aenderungsvorgaenge |
| Zweck | character varying(40)(40) | ja |  | V |  |

Indizes: (VorgangId); (PersonId, GueltigVon)

## PersonMerkmale

Klasse: `FraktionPerfekt.Domain.Personen.PersonMerkmal`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | V | Zeilen-Id = Version |
| Art | character varying(20)(20) | ja |  | V |  |
| ErsetztAm | timestamp with time zone |  |  | V | Wissenszeit: ersetzt am, leer = aktuell |
| GueltigBis | date | ja |  | V | Gültigkeit bis (ausschließlich), leer = offen |
| GueltigVon | date | ja | Index | V | Gültigkeit von (einschließlich) |
| Inhalt | character varying(320)(320) | ja |  | V |  |
| PersonId | uuid | ja | → Personen, Index | V |  |
| VorgangId | uuid | ja | → Aenderungsvorgaenge, Index | V | Änderungsvorgang (wann, wer, wie, warum), Tabelle Aenderungsvorgaenge |

Indizes: (VorgangId); (PersonId, GueltigVon)

## PersonNamen

Klasse: `FraktionPerfekt.Domain.Personen.PersonName`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | V | Zeilen-Id = Version |
| ErsetztAm | timestamp with time zone |  |  | V | Wissenszeit: ersetzt am, leer = aktuell |
| GueltigBis | date | ja |  | V | Gültigkeit bis (ausschließlich), leer = offen |
| GueltigVon | date | ja | Index | V | Gültigkeit von (einschließlich) |
| Nachname | character varying(200)(200) | ja | Index | V |  |
| Namensvorsatz | character varying(60)(60) |  | Index | V | Namensvorsatz („von“, „van der“), Collation DIN5007_2; mehrteilige Nachnamen bleiben im Nachnamen |
| Namenszusatz | character varying(30)(30) |  |  | V | Namenszusatz („jun.“) |
| NurEinName | boolean | ja |  | V | laut Ausweis nur ein Name: Vorname bewusst leer |
| PersonId | uuid | ja | → Personen, Index | V |  |
| VorgangId | uuid | ja | → Aenderungsvorgaenge, Index | V | Änderungsvorgang (wann, wer, wie, warum), Tabelle Aenderungsvorgaenge |
| Vorname | character varying(200)(200) | ja | Index | V |  |

Indizes: (VorgangId); (PersonId, GueltigVon); (Nachname, Vorname, Namensvorsatz)

## PersonRollen

Klasse: `FraktionPerfekt.Domain.Personen.PersonRolle`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | V | Zeilen-Id = Version |
| ErsetztAm | timestamp with time zone |  |  | V | Wissenszeit: ersetzt am, leer = aktuell |
| GueltigBis | date | ja |  | V | Gültigkeit bis (ausschließlich), leer = offen |
| GueltigVon | date | ja | Index | V | Gültigkeit von (einschließlich) |
| PersonId | uuid | ja | → Personen, Index | V |  |
| Rolle | character varying(40)(40) | ja |  | V | eine Rolle je Zeilenreihe (Gegenstand) |
| VorgangId | uuid | ja | → Aenderungsvorgaenge, Index | V | Änderungsvorgang (wann, wer, wie, warum), Tabelle Aenderungsvorgaenge |

Indizes: (VorgangId); (PersonId, GueltigVon)

## PersonRufnummern

Klasse: `FraktionPerfekt.Domain.Personen.Rufnummer`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | V | Zeilen-Id = Version |
| Art | character varying(20)(20) | ja |  | V |  |
| Bevorzugt | boolean | ja |  | V |  |
| Dienste | character varying(40)(40) | ja |  | V |  |
| Einwilligung | boolean | ja |  | V |  |
| ErsetztAm | timestamp with time zone |  |  | V | Wissenszeit: ersetzt am, leer = aktuell |
| GueltigBis | date | ja |  | V | Gültigkeit bis (ausschließlich), leer = offen |
| GueltigVon | date | ja | Index | V | Gültigkeit von (einschließlich) |
| Nummer | character varying(40)(40) | ja |  | V |  |
| NummerId | uuid | ja | Index | V |  |
| PersonId | uuid | ja | → Personen, Index | V |  |
| VorgangId | uuid | ja | → Aenderungsvorgaenge, Index | V | Änderungsvorgang (wann, wer, wie, warum), Tabelle Aenderungsvorgaenge |

Indizes: (NummerId); (VorgangId); (PersonId, GueltigVon)

## Personen

Klasse: `FraktionPerfekt.Domain.Personen.Person`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | S | Schlüssel (Zeilen-Id) |
| AngelegtAm | timestamp with time zone | ja |  | S | Zeitpunkt der Anlage der Identität |
| Benutzerkennung | character varying(100)(100) |  | eindeutig | S | Anmeldename (Konto) |
| RisId | character varying(200)(200) |  | eindeutig | S | Kennung im Ratsinformationssystem |

Indizes: (Benutzerkennung) eindeutig; (RisId) eindeutig

## Plakate

Klasse: `FraktionPerfekt.Domain.Kampagnen.Plakat`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| Art | character varying(40)(40) | ja |  | G |  |
| Breite | double precision | ja |  | G |  |
| ErfasstAm | timestamp with time zone | ja |  | G |  |
| ErfasstVonPersonId | uuid | ja |  | G |  |
| FotoSchluessel | text |  |  | G |  |
| FotoTyp | text |  |  | G |  |
| GeaendertAm | timestamp with time zone | ja |  | G |  |
| GeaendertVonPersonId | uuid | ja |  | G |  |
| KampagneId | uuid | ja | → Kampagnen, Index | G |  |
| Laenge | double precision | ja |  | G |  |
| Motiv | text |  |  | G |  |
| Standort | text | ja |  | G |  |
| Status | character varying(40)(40) | ja | Index | G |  |

Indizes: (KampagneId, Status)

## Postausgang

Klasse: `FraktionPerfekt.Application.Postausgang.AusgehendeNachricht` – Versandbeleg: Empfänger, Text und Auslöser so, wie die Nachricht hinausging (eingefroren)

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | B | Schlüssel (Zeilen-Id) |
| Aktion | character varying(100)(100) |  |  | B |  |
| AusgeloestVon | character varying(200)(200) | ja |  | B | wer den Versand ausgelöst hat, so wie beim Versand (eingefroren) |
| Betreff | character varying(300)(300) | ja |  | B |  |
| Empfaenger | character varying(320)(320) | ja |  | B | Adresse wie beim Versand (eingefroren) |
| EmpfaengerAnzeige | character varying(200)(200) |  |  | B | Empfängername wie beim Versand (eingefroren) |
| ErstelltAm | timestamp with time zone | ja | Index | B |  |
| Fehler | character varying(2000)(2000) |  |  | B |  |
| Inhalt | text | ja |  | B |  |
| Kanal | character varying(40)(40) | ja |  | B |  |
| Link | character varying(500)(500) |  |  | B |  |
| PersonId | uuid |  |  | B |  |
| Rueckmeldung | character varying(500)(500) |  |  | B |  |
| Status | character varying(40)(40) | ja | Index | B |  |
| Versuche | integer | ja |  | B |  |
| ZugestelltAm | timestamp with time zone |  |  | B |  |

Indizes: (Status, ErstelltAm)

## Presseartikel

Klasse: `FraktionPerfekt.Domain.Politik.Presseartikel`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| Datum | date | ja | Index | G |  |
| ErfasstVonPersonId | uuid | ja |  | G |  |
| Link | text |  |  | G |  |
| Medium | text | ja |  | G |  |
| PressemitteilungId | uuid |  |  | G |  |
| Thema | text |  |  | G |  |
| Titel | text | ja |  | G |  |
| Tonlage | character varying(40)(40) | ja |  | G |  |
| Zusammenfassung | text |  |  | G |  |

Indizes: (Datum)

## Pressemitteilungen

Klasse: `FraktionPerfekt.Domain.Politik.Pressemitteilung`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| AutorPersonId | uuid | ja |  | G |  |
| ErstelltAm | timestamp with time zone | ja |  | G |  |
| FreigegebenAm | timestamp with time zone |  |  | G |  |
| FreigegebenVonPersonId | uuid |  |  | G |  |
| GeaendertAm | timestamp with time zone | ja |  | G |  |
| GeplantAm | date |  |  | G |  |
| Status | character varying(40)(40) | ja | Index | G |  |
| Text | text | ja |  | G |  |
| Thema | text |  |  | G |  |
| Titel | text | ja |  | G |  |
| VeroeffentlichtAm | timestamp with time zone |  |  | G |  |

Indizes: (Status)

## Protokoll

Klasse: `FraktionPerfekt.Application.Protokoll.AuditEintrag` – Audit-Protokoll: wer hat wann was getan (eingefroren, nur anfügen)

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | B | Schlüssel (Zeilen-Id) |
| Aktion | character varying(100)(100) | ja |  | B |  |
| Benutzer | character varying(200)(200) | ja |  | B | Name und Rolle zum Zeitpunkt der Handlung (eingefroren) |
| BenutzerKennung | character varying(100)(100) | ja |  | B | Anmeldename zum Zeitpunkt der Handlung |
| Beschreibung | character varying(2000)(2000) | ja |  | B |  |
| Erfolgreich | boolean | ja |  | B |  |
| ObjektId | uuid |  | Index | B |  |
| ObjektTyp | character varying(100)(100) |  | Index | B |  |
| Rolle | character varying(60)(60) |  |  | B |  |
| Zeitpunkt | timestamp with time zone | ja | Index | B |  |

Indizes: (Zeitpunkt); (ObjektTyp, ObjektId)

## PushAbos

Klasse: `FraktionPerfekt.Domain.Postausgang.PushAbo`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | S | Schlüssel (Zeilen-Id) |
| Auth | text | ja |  | S |  |
| Endpunkt | text | ja | eindeutig | S |  |
| ErstelltAm | timestamp with time zone | ja |  | S |  |
| Geraet | text |  |  | S |  |
| P256dh | text | ja |  | S |  |
| PersonId | uuid | ja | Index | S |  |
| ZuletztZugestelltAm | timestamp with time zone |  |  | S |  |

Indizes: (Endpunkt) eindeutig; (PersonId)

## Ressourcen

Klasse: `FraktionPerfekt.Domain.Ressourcen.Ressource`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | S | Schlüssel (Zeilen-Id) |
| Aktiv | boolean | ja |  | S |  |
| Art | character varying(40)(40) | ja |  | S |  |
| Beschreibung | text |  |  | S |  |
| FreigabeNoetig | boolean | ja |  | S |  |
| Name | text | ja |  | S | Name der Ressource |

## Rundschreiben

Klasse: `FraktionPerfekt.Domain.Postausgang.Rundschreiben`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| Anredestil | character varying(40)(40) | ja |  | G |  |
| Betreff | character varying(300)(300) | ja |  | G |  |
| Empfaenger | integer | ja |  | B | Zahl der Empfänger:innen beim Versand (eingefroren) |
| ErstelltAm | timestamp with time zone | ja | Index | G |  |
| ErstelltVonPersonId | uuid | ja |  | G |  |
| Gestaltung | character varying(40)(40) | ja |  | G |  |
| Kreis | character varying(40)(40) | ja |  | G |  |
| Sammelanrede | character varying(200)(200) |  |  | G |  |
| Text | character varying(20000)(20000) | ja |  | G |  |
| VersandtAm | timestamp with time zone |  |  | G |  |
| VorlageId | uuid |  |  | G | Archiv-Rundschreiben, das als Vorlage diente |

Indizes: (ErstelltAm)

## Sitzungen

Klasse: `FraktionPerfekt.Domain.Sitzungen.Sitzung`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| AngelegtAm | timestamp with time zone | ja |  | G |  |
| Art | character varying(40)(40) | ja |  | G |  |
| BeendetAm | timestamp with time zone |  |  | G |  |
| BegonnenAm | timestamp with time zone |  |  | G |  |
| EingeladenAm | timestamp with time zone |  |  | G |  |
| FreigegebenAm | timestamp with time zone |  |  | G |  |
| FreigegebenVonPersonId | uuid |  |  | G |  |
| LeitungPersonId | uuid |  |  | G |  |
| ProtokollPersonId | uuid |  |  | G |  |
| Status | character varying(40)(40) | ja |  | G |  |
| TerminId | uuid | ja | eindeutig | G |  |
| TopAnmeldungBis | timestamp with time zone |  |  | G |  |
| Vorlage | text | ja |  | G |  |

Indizes: (TerminId) eindeutig

## Sitzungsanwesenheiten

Klasse: `FraktionPerfekt.Domain.Sitzungen.Sitzungsanwesenheit`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| PersonId | uuid | ja | eindeutig | G |  |
| SitzungId | uuid | ja | eindeutig | G |  |
| Status | character varying(40)(40) | ja |  | G |  |

Indizes: (SitzungId, PersonId) eindeutig

## SmartstatistikDimensionen

Klasse: `FraktionPerfekt.Domain.Statistik.Smartstatistikdimension`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | S | Schlüssel (Zeilen-Id) |
| Dimension | character varying(60)(60) | ja |  | S | Katalogschlüssel |
| Reihenfolge | integer | ja |  | S |  |
| SmartstatistikId | uuid | ja | → Smartstatistiken, Index | S | gespeicherte Statistik |

Indizes: (SmartstatistikId)

## SmartstatistikFilter

Klasse: `FraktionPerfekt.Domain.Statistik.Smartstatistikfilter`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | S | Schlüssel (Zeilen-Id) |
| Dimension | character varying(60)(60) | ja |  | S | Katalogschlüssel |
| SmartstatistikId | uuid | ja | → Smartstatistiken, Index | S | gespeicherte Statistik |
| Wert | character varying(200)(200) | ja |  | S |  |

Indizes: (SmartstatistikId)

## Smartstatistiken

Klasse: `FraktionPerfekt.Domain.Statistik.Smartstatistik`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | S | Schlüssel (Zeilen-Id) |
| Angelegt | timestamp with time zone | ja |  | S |  |
| BesitzerKennung | character varying(100)(100) | ja | Index | S | Kennung der anlegenden Person |
| Bis | date | ja |  | S |  |
| Darstellung | character varying(20)(20) | ja |  | S |  |
| Geteilt | boolean | ja |  | S |  |
| Kennzahl | character varying(60)(60) | ja |  | S | Katalogschlüssel |
| Titel | character varying(200)(200) | ja |  | S |  |
| Von | date | ja |  | S |  |

Indizes: (BesitzerKennung)

## Smartstatistiklaeufe

Klasse: `FraktionPerfekt.Domain.Statistik.Smartstatistiklauf`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| Grund | character varying(2000)(2000) |  |  | G | Ablehnungsgrund |
| Kennung | character varying(100)(100) | ja | Index | G | fragende Person |
| Kennzahl | character varying(60)(60) | ja | Index | G |  |
| Probelauf | boolean | ja |  | G |  |
| SmartstatistikId | uuid |  | → Smartstatistiken, Index | G | gespeicherte Statistik, falls aus ihr gestartet |
| Unterdrueckt | integer | ja |  | G |  |
| Zeilen | integer | ja |  | G |  |
| Zeitpunkt | timestamp with time zone | ja | Index | G |  |

Indizes: (SmartstatistikId); (Kennung, Kennzahl, Zeitpunkt)

## SmartstatistiklaufPersonen

Klasse: `FraktionPerfekt.Domain.Statistik.Smartstatistiklaufperson`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| Pseudonym | character varying(32)(32) | ja |  | G | Einwegwert der Person – nur Differenzschutz |
| SmartstatistiklaufId | uuid | ja | → Smartstatistiklaeufe, Index | G | Lauf |

Indizes: (SmartstatistiklaufId)

## Spenden

Klasse: `FraktionPerfekt.Domain.Finanzen.Spende` – Spendenbeleg: Spender und Anschrift wie auf der Quittung (eingefroren, GoBD)

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | B | Schlüssel (Zeilen-Id) |
| Anschrift | text |  |  | B | Anschrift wie auf der Quittung (eingefroren, GoBD) |
| Betrag | numeric | ja |  | B |  |
| Datum | date | ja |  | B |  |
| ErfasstVonPersonId | uuid | ja |  | B |  |
| Kasse | character varying(40)(40) | ja |  | B |  |
| QuittungAm | date |  |  | B |  |
| Spender | text |  |  | B | Spender wie auf der Quittung (eingefroren, GoBD) |
| Zweck | text | ja |  | B |  |

## Stimmberechtigungen

Klasse: `FraktionPerfekt.Domain.Abstimmungen.Stimmberechtigung`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | B | Schlüssel (Zeilen-Id) |
| PersonId | uuid | ja | eindeutig | B | stimmberechtigte Person, beim Start der Abstimmung festgelegt (Wählerverzeichnis, eingefroren) |
| UmfrageId | uuid | ja | eindeutig | B |  |

Indizes: (UmfrageId, PersonId) eindeutig

## Stimmen

Klasse: `FraktionPerfekt.Domain.Abstimmungen.Stimme`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| Am | timestamp with time zone | ja |  | G |  |
| OptionId | uuid | ja |  | G |  |
| PersonId | uuid | ja | Index | G |  |
| UmfrageId | uuid | ja | Index | G |  |

Indizes: (UmfrageId, PersonId)

## Stimmvermerke

Klasse: `FraktionPerfekt.Domain.Abstimmungen.Stimmvermerk` – Geheime Abstimmung: dass eine Person abgestimmt hat – ohne Option

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| Am | timestamp with time zone | ja |  | G |  |
| PersonId | uuid | ja | eindeutig | G | hat abgestimmt (geheim: ohne Option, ohne Verweis auf den Stimmzettel) |
| UmfrageId | uuid | ja | eindeutig | G |  |

Indizes: (UmfrageId, PersonId) eindeutig

## Stimmzettel

Klasse: `FraktionPerfekt.Domain.Abstimmungen.Stimmzettel` – Geheime Abstimmung: wie abgestimmt wurde – ohne Person, ohne Zeitpunkt, zufällige Id, bei jeder Abgabe gemischt neu geschrieben (Architekturtest)

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | zufällige Id (UUIDv4, nicht zeitlich sortierbar) |
| OptionId | uuid | ja |  | G | gewählte Option – bewusst ohne Person und ohne Zeitpunkt |
| UmfrageId | uuid | ja | Index | G |  |

Indizes: (UmfrageId)

## Teilnahmen

Klasse: `FraktionPerfekt.Domain.Termine.Teilnahme`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| GeantwortetAm | timestamp with time zone | ja |  | G |  |
| PersonId | uuid | ja | → Personen, eindeutig | G |  |
| Status | character varying(40)(40) | ja |  | G |  |
| TerminId | uuid | ja | → Termine, eindeutig | G |  |
| VertrittPersonId | uuid |  |  | G |  |

Indizes: (PersonId); (TerminId, PersonId) eindeutig

## TerminErinnerungen

Klasse: `FraktionPerfekt.Domain.Termine.TerminErinnerung`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| Am | timestamp with time zone | ja |  | G |  |
| PersonId | uuid | ja | eindeutig | G |  |
| TerminId | uuid | ja | eindeutig | G |  |

Indizes: (TerminId, PersonId) eindeutig

## TerminTodos

Klasse: `FraktionPerfekt.Domain.Kampagnen.TerminTodo`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| ErledigtAm | timestamp with time zone |  |  | G |  |
| ErledigtVonPersonId | uuid |  |  | G |  |
| Position | integer | ja | Index | G |  |
| TerminId | uuid | ja | → Termine, Index | G |  |
| Text | text | ja |  | G |  |
| ZustaendigPersonId | uuid |  |  | G |  |

Indizes: (TerminId, Position)

## Termine

Klasse: `FraktionPerfekt.Domain.Termine.Termin`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| Abgesagt | boolean | ja |  | G |  |
| AngelegtAm | timestamp with time zone | ja |  | G |  |
| AngelegtVonPersonId | uuid |  |  | G | wer angelegt hat; leer = RIS-Abgleich bzw. Automatik |
| Art | character varying(40)(40) | ja |  | G |  |
| Beginn | timestamp with time zone | ja | Index | G |  |
| Beschreibung | character varying(4000)(4000) |  |  | G |  |
| Ende | timestamp with time zone | ja |  | G |  |
| GremiumId | uuid |  | → Gremien, Index | G |  |
| KampagneId | uuid |  | → Kampagnen, Index | G |  |
| Ort | character varying(300)(300) |  |  | G |  |
| Plaetze | integer |  |  | G |  |
| RisId | character varying(200)(200) |  | eindeutig | G |  |
| Titel | character varying(300)(300) | ja |  | G |  |

Indizes: (Beginn); (GremiumId); (KampagneId); (RisId) eindeutig

## Themenpaten

Klasse: `FraktionPerfekt.Domain.Aufgaben.Themenpate`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | S | Schlüssel (Zeilen-Id) |
| PersonId | uuid | ja |  | S |  |
| Politikfeld | text | ja |  | S |  |
| VertretungPersonId | uuid |  |  | S |  |

## TicketKommentare

Klasse: `FraktionPerfekt.Domain.Kampagnen.TicketKommentar`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| Am | timestamp with time zone | ja |  | G |  |
| PersonId | uuid | ja |  | G |  |
| Text | text | ja |  | G |  |
| TicketId | uuid | ja | → Tickets, Index | G |  |

Indizes: (TicketId)

## Tickets

Klasse: `FraktionPerfekt.Domain.Kampagnen.Ticket`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| Beschreibung | text |  |  | G |  |
| ErstelltAm | timestamp with time zone | ja |  | G |  |
| ErstelltVonPersonId | uuid | ja |  | G |  |
| Faellig | date |  |  | G |  |
| GeaendertAm | timestamp with time zone | ja |  | G |  |
| GebietId | uuid |  | → Gebiete, Index | G |  |
| KampagneId | uuid | ja | → Kampagnen, eindeutig | G |  |
| Nummer | integer | ja | eindeutig | G |  |
| PlakatId | uuid |  | → Plakate, Index | G |  |
| Prioritaet | character varying(40)(40) | ja |  | G |  |
| Status | character varying(40)(40) | ja |  | G |  |
| TerminId | uuid |  | → Termine, Index | G |  |
| Titel | text | ja |  | G |  |
| ZustaendigPersonId | uuid |  | Index | G |  |

Indizes: (GebietId); (PlakatId); (TerminId); (ZustaendigPersonId); (KampagneId, Nummer) eindeutig

## TodoVorlagen

Klasse: `FraktionPerfekt.Domain.Kampagnen.TodoVorlage`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | S | Schlüssel (Zeilen-Id) |
| Name | character varying(200)(200) | ja |  | S | Name der Vorlage |

## TodoVorlagenPunkte

Klasse: `FraktionPerfekt.Domain.Kampagnen.TodoVorlagenPunkt`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | S | Schlüssel (Zeilen-Id) |
| Position | integer | ja | Index | S |  |
| Text | text | ja |  | S | Eintrag der Kopiervorlage (erzeugte ToDos sind eigenständig, keine Kopie im Sinne der Regeln) |
| VorlageId | uuid | ja | → TodoVorlagen, Index | S |  |

Indizes: (VorlageId, Position)

## Tops

Klasse: `FraktionPerfekt.Domain.Sitzungen.Top`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| AngelegtAm | timestamp with time zone | ja |  | G |  |
| AngemeldetVonPersonId | uuid |  |  | G |  |
| AntragId | uuid |  |  | G |  |
| Beschreibung | text |  |  | G |  |
| Fest | boolean | ja |  | G |  |
| Notiz | text |  |  | G |  |
| Position | integer | ja | Index | G |  |
| SitzungId | uuid | ja | Index | G |  |
| Status | character varying(40)(40) | ja |  | G |  |
| Titel | text | ja |  | G |  |
| UebernommenInSitzungId | uuid |  |  | G |  |
| VertagtAusTopId | uuid |  |  | G |  |
| ZusammengelegtMitTopId | uuid |  |  | G |  |

Indizes: (SitzungId, Position)

## UmfrageOptionen

Klasse: `FraktionPerfekt.Domain.Abstimmungen.UmfrageOption`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| KandidatPersonId | uuid |  |  | G | bei Wahlgängen: Person, für die diese Antwort steht |
| Position | integer | ja |  | G |  |
| Text | text | ja |  | G |  |
| UmfrageId | uuid | ja | Index | G |  |
| Zeitpunkt | timestamp with time zone |  |  | G |  |

Indizes: (UmfrageId)

## Umfragen

Klasse: `FraktionPerfekt.Domain.Abstimmungen.Umfrage`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| AbgeschlossenAm | timestamp with time zone |  |  | G |  |
| AntragId | uuid |  |  | G |  |
| Art | character varying(40)(40) | ja |  | G |  |
| Berechtigte | integer | ja |  | B | Zahl der Stimmberechtigten beim Start, eingefroren als Grundlage des Quorums |
| Beschreibung | text |  |  | G |  |
| Ergebnis | text |  |  | B | festgestelltes Ergebnis beim Abschluss (eingefroren) |
| ErstelltAm | timestamp with time zone | ja |  | G |  |
| ErstelltVonPersonId | uuid | ja |  | G |  |
| Frist | timestamp with time zone | ja |  | G |  |
| Geheim | boolean | ja |  | G | geheime Abstimmung: Stimmvermerk und Stimmzettel getrennt |
| GewinnerOptionId | uuid |  |  | G |  |
| Mehrfachauswahl | boolean | ja |  | G |  |
| QuorumProzent | integer | ja |  | G |  |
| Status | character varying(40)(40) | ja | Index | G |  |
| Titel | text | ja |  | G |  |
| TopId | uuid |  |  | G | Abstimmung im Sitzungsmodus zu diesem TOP |
| WahlId | uuid |  | Index | G | Wahlgang dieser Wahl |

Indizes: (Status); (WahlId)

## Vertretungsanfragen

Klasse: `FraktionPerfekt.Domain.Vertretung.Vertretungsanfrage`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| BeantwortetAm | timestamp with time zone |  |  | G |  |
| FristBis | timestamp with time zone | ja |  | G |  |
| GestelltAm | timestamp with time zone | ja |  | G |  |
| PersonId | uuid | ja | Index | G |  |
| Reihenfolge | integer | ja |  | G |  |
| Status | character varying(40)(40) | ja | Index | G |  |
| VertretungsfallId | uuid | ja | → Vertretungsfaelle, Index | G |  |

Indizes: (VertretungsfallId); (PersonId, Status)

## Vertretungsfaelle

Klasse: `FraktionPerfekt.Domain.Vertretung.Vertretungsfall`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| AbgeschlossenAm | timestamp with time zone |  |  | G |  |
| AbwesenheitId | uuid |  | Index | G |  |
| ErstelltAm | timestamp with time zone | ja |  | G |  |
| GremiumId | uuid | ja |  | G |  |
| Status | character varying(40)(40) | ja | Index | G |  |
| TerminId | uuid | ja | → Termine, Index | G |  |
| VertretenePersonId | uuid | ja |  | G |  |
| VertreterPersonId | uuid |  |  | G |  |

Indizes: (AbwesenheitId); (Status); (TerminId)

## Vertretungskandidaten

Klasse: `FraktionPerfekt.Domain.Vertretung.Vertretungskandidat`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel |
| PersonId | uuid | ja | → Personen, Index | G |  |
| Position | integer | ja | eindeutig | G | Rangfolge beim Start (1 = zuerst gefragt) |
| VertretungsfallId | uuid | ja | → Vertretungsfaelle, eindeutig | G |  |

Indizes: (PersonId); (VertretungsfallId, Position) eindeutig

## Wahlen

Klasse: `FraktionPerfekt.Domain.Abstimmungen.Wahl`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| Amt | character varying(40)(40) | ja |  | G |  |
| AmtAb | date | ja |  | G |  |
| AmtBis | date |  |  | G |  |
| AngenommenAm | timestamp with time zone |  |  | G |  |
| Bezeichnung | character varying(200)(200) |  |  | G |  |
| Ergebnis | character varying(2000)(2000) |  |  | B | festgestelltes Wahlergebnis (eingefroren, Wahlprotokoll) |
| ErstelltAm | timestamp with time zone | ja |  | G |  |
| ErstelltVonPersonId | uuid | ja |  | G |  |
| Geheim | boolean | ja |  | G |  |
| GewaehltPersonId | uuid |  |  | G |  |
| GremiumId | uuid |  |  | G |  |
| Status | character varying(40)(40) | ja | Index | G |  |
| Titel | character varying(300)(300) | ja |  | G |  |

Indizes: (Status)

## WikiSeiten

Klasse: `FraktionPerfekt.Domain.Wissen.WikiSeite`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| Archiviert | boolean | ja |  | G |  |
| Bereich | text | ja |  | G |  |
| ErstelltAm | timestamp with time zone | ja |  | G |  |
| GremiumId | uuid |  |  | G |  |
| Titel | text | ja | eindeutig | G |  |
| Vertraulich | boolean | ja |  | G |  |

Indizes: (Titel) eindeutig

## WikiVersionen

Klasse: `FraktionPerfekt.Domain.Wissen.WikiVersion`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| Am | timestamp with time zone | ja |  | G |  |
| Kommentar | text |  |  | G |  |
| Nummer | integer | ja | eindeutig | G |  |
| PersonId | uuid |  |  | G |  |
| SeiteId | uuid | ja | eindeutig | G |  |
| Text | text | ja |  | G |  |
| VorschlagId | uuid |  |  | G |  |

Indizes: (SeiteId, Nummer) eindeutig

## WikiVorschlaege

Klasse: `FraktionPerfekt.Domain.Wissen.WikiVorschlag`

| Spalte | Typ | Pflicht | Schlüssel/Verweis | Einstufung | Bedeutung |
|---|---|---|---|---|---|
| Id | uuid | ja | PK | G | Schlüssel (Zeilen-Id) |
| Am | timestamp with time zone | ja |  | G |  |
| Art | character varying(20)(20) | ja |  | G |  |
| BasisVersion | integer | ja |  | G |  |
| Begruendung | text | ja |  | G |  |
| EntschiedenAm | timestamp with time zone |  |  | G |  |
| EntschiedenVonPersonId | uuid |  |  | G |  |
| Nachher | text |  |  | G |  |
| Quelle | text | ja |  | G | Name des KI-Systems (keine Person) |
| SeiteId | uuid | ja | Index | G |  |
| Status | character varying(20)(20) | ja | Index | G |  |
| Vorher | text | ja |  | G |  |

Indizes: (SeiteId, Status)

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

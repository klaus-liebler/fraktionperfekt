# FraktionPerfekt – Konzept für ein Fraktionssystem

> **Führende Version.** Dieses Dokument im Repository ist maßgeblich; das frühere Claude-Dokument (Stand 15.11.2026) ist nur noch
> Archiv. Der ursprüngliche Export steht unverändert in der Git-Historie (Commit „Konzept ins Repository übernommen“).
>
> **Stand: 24.11.2026** · ursprünglich 15.11.2026 · @Klaus
>
> Kennzeichnung: ✅ umgesetzt · ◐ teilweise bzw. als Mock/Vorbereitung · ⏳ noch nicht umgesetzt

## Ziel und Rollen

FraktionPerfekt bündelt die Organisation einer kommunalpolitischen Fraktion in einer Web-App: Termine, Räume, Anträge, Vertretungen, Kampagnen, Protokolle und Dateien an einem Ort statt in Messenger-Gruppen, E-Mail-Verteilern und Tabellen. Es ist ein internes Werkzeug, kein öffentliches Portal, und muss auf dem Smartphone genauso gut funktionieren wie am Rechner.

| Rolle | Wer | Darf typischerweise |
| --- | --- | --- |
| Administration | Fraktionsgeschäftsführung | Mitglieder, Gremien, Ressourcen und Rechte verwalten |
| Vorstand | Fraktionsvorsitz, Stellvertretung | Anträge freigeben, Abstimmungen eröffnen, Terminbesetzung entscheiden, Kampagnen steuern |
| Schatzmeister/Kassier | Kassenverantwortliche Person der Fraktion | Finanzmodul verwalten: Budget, Spenden erfassen, Auslagen prüfen und zur Erstattung freigeben, Kassenbericht erstellen |
| Mitglied | Ratsmitglieder | Alles lesen, Anträge mitschreiben, abstimmen, buchen, sich abwesend melden |
| Sachkundige Bürger:innen | Mitglieder in Ausschüssen ohne Ratsmandat | Inhalte ihrer Ausschüsse, Kalender, Vertretung, Protokolle |
| Kampagnenteam | Ortsverband, Unterstützer:innen (technischer Rollenname `Helferin`) | Kampagnen (Plakate, Gebiete, Termine, ToDos, Tickets), öffentliche Termine und Kampagnentermine; keine Anträge, Sitzungen, Abstimmungen |

Rechte hängen an Rolle **und** Gremium: Wer im Bauausschuss sitzt, sieht dessen interne Protokolle, andere Mitglieder je nach Fraktionsregel ebenfalls. Rollen sind bitemporal (gültig von/bis); wer mehrere Rollen hat, wählt nach der Anmeldung die aktive Rolle.

## Funktionsmodule

Zwanzig Module teilen sich ein gemeinsames Fundament aus Mitgliedern, Gremien, Kalender und Benachrichtigungen. Fast jedes Modul erzeugt oder liest Termine, deshalb ist der Kalender das Rückgrat.

### 1. Gemeinsamer Kalender ✅

- Termine der Fraktion, Rats- und Ausschusssitzungen, Arbeitskreise, öffentliche Termine und Kampagnentermine in einer Ansicht, filterbar nach Gremium und Person.
- Zusagen/Absagen pro Termin, Erinnerungen per E-Mail oder Push (über den Postausgang).
- Abo-Link (webcal/ICS) für das eigene Handy mit widerrufbarem Token, einzelne Termine als ICS. ⏳ CalDAV (über Nextcloud).
- ◐ Import der Sitzungstermine aus dem Ratsinformationssystem: OParl-Adapter vorhanden, im Betrieb noch Mock (siehe Modul 10).

### 2. Ressourcen- und Raumbuchung ✅

- Buchbare Ressourcen: Fraktionsräume, Beamer, Infostand, Lastenrad, Dienstwagen, Pavillon.
- Belegungsplan mit Konfliktprüfung; eine Buchung kann direkt an einen Kalendertermin gehängt werden.
- Freigabe durch die Geschäftsführung für bestimmte Ressourcen.

### 3. Anträge gemeinsam entwickeln ✅

- Ein Antrag durchläuft Status: Idee, Entwurf, in Abstimmung, beschlossen (Fraktion), eingereicht, im Gremium beraten, erledigt.
- Bearbeiten im Browser mit Fassungen (neue Fassung im großen Dialog), Vergleich, Kommentaren und Änderungsvorschlägen zum Annehmen oder Ablehnen. ⏳ Gleichzeitiges Bearbeiten in Echtzeit.
- Abstimmung in der Fraktion: Ja/Nein/Enthaltung, mit Frist und Quorum; Ergebnis wird am Antrag festgehalten.
- Export als PDF im Fraktions-Layout (Briefkopf je Mandant). ⏳ DOCX.
- Verknüpfung mit Gremium und Sitzung, in der der Antrag beraten wird.

### 4. Abwesenheiten und Vertretung in Ausschusssitzungen ✅

- Mitglieder tragen Abwesenheiten ein (Urlaub, Krankheit, beruflich).
- Das System erkennt Sitzungen, in denen ein ordentliches Mitglied fehlt, und benachrichtigt die hinterlegten Stellvertreter:innen in ihrer Reihenfolge.
- Wer zusagt, ist eingetragen; bleibt die Stelle offen, eskaliert die Anfrage an Vorstand oder Geschäftsführung.
- Übersicht: welche Sitzung ist voll besetzt, wo fehlt noch jemand.

### 5. Terminbesetzung für öffentliche Termine ✅

- Eine Einladung (z. B. Vereinsjubiläum, Bürgerversammlung) wird mit der Zahl N der gewünschten Vertreter:innen angelegt.
- Mitglieder melden Interesse; der Vorstand bestätigt oder es gilt „wer zuerst kommt“, mit Warteliste.
- Nach der Bestätigung landet der Termin im Kalender der Teilnehmenden; offene Plätze werden sichtbar markiert.
- Kurzbericht nach dem Termin.

### 6. Kampagnen ✅ (früher „Straßenwahlkampf“)

Statt eines festen Wahlkampf-Moduls gibt es **Kampagnen** (Wahlkampf, Haustüraktion, Themenkampagne), beliebig viele, jeweils mit
Zeitraum, Beschreibung, Status (Planung, aktiv, abgeschlossen) und optional einem Wahltag. Je Kampagne:

- **Plakate:** Karte (OpenStreetMap) mit Plakatstandorten, Erfassung am Handy mit GPS und Foto, Status geplant/hängt/beschädigt/abgehängt. „Beschädigt“ legt automatisch ein Ticket an.
- **Abhängliste** nach dem Wahltag der Kampagne, am Handy nach Entfernung sortiert; Aufgabe „Plakate abhängen“ für den Vorstand.
- **Gebiete** für Plakatieren, Haustür- und Flyer-Aktionen zuteilen (mit Push) und als erledigt abhaken. ⏳ Gebiete als Geometrie auf der Karte einfärben.
- **Termine:** Ein Kampagnentermin ist ein normaler Kalendertermin mit Kampagnenbezug und optional begrenzten Plätzen (vereinheitlicht, die früheren Infostand-Schichten entfallen). **Einbuchen = Zusage**; der Termin steht dann im eigenen Kalender und im Abo; ist er voll, ist „Einbuchen“ gesperrt und erklärt.
- **ToDo-Liste je Termin** (zuständig, erledigt mit wer/wann). **ToDo-Vorlagen** (z. B. „Infostand“) als Kopiervorlagen: beim Anlegen eines Termins „ToDos aus dieser Vorlage erstellen“ oder später am Termin.
- **Tickets** je Kampagne: Nummer, Beschreibung mit Bildern, Status (neu, in Arbeit, wartet, erledigt), Priorität, Zuständigkeit mit Benachrichtigung, Fälligkeit, Bezug auf Gebiet, Plakat oder Termin, Kommentare; Liste und Kanban, Filter „meine“.
- Übersicht je Kampagne mit Kennzahlen und nächsten sinnvollen Schritten. Details: `docs/kampagnen.md`.

### 7. Eigene Protokolle von Ausschusssitzungen ✅

- Vorlage pro Gremium mit Tagesordnung, Teilnehmenden, Notizen pro TOP, Abstimmungsverhalten. ◐ Tagesordnung aus dem RIS (Adapter vorhanden, Betrieb noch Mock).
- Aufgaben aus dem Protokoll („Klären bis nächste Sitzung“) werden Personen zugewiesen und verfolgt.
- Volltextsuche über alle Protokolle; Verknüpfung mit Anträgen.

### 8. Filesharing ◐

- Ordner pro Gremium, Arbeitskreis, Anträge, Protokolle und Kampagnen mit Rechten aus den Gremien; Dateien an Anträge, Protokolle und Termine anhängen.
- Ablage lokal oder per WebDAV (Adapter für Nextcloud vorhanden). ⏳ Echte Nextcloud-Anbindung im Betrieb (es gibt noch keine Nextcloud).

### 9. Fraktionssitzungen: Einladung, Durchführung, Protokoll ✅

- Einladung mit Tagesordnung aus einer Vorlage (feste TOPs wie „Bericht Vorstand“, „Vorbereitung Ratssitzung“, „Verschiedenes“); Mitglieder können bis zu einer Frist TOPs anmelden.
- Versand per E-Mail und im Kalender, mit Zu-/Absage; Unterlagen und anstehende Anträge hängen automatisch an.
- Sitzungsmodus für die Protokollführung: Anwesenheit abhaken, TOP für TOP mitschreiben, Beschlüsse und Abstimmungsergebnisse als eigene Einträge erfassen, Aufgaben direkt Personen zuweisen.
- ✅ Abstimmen im Sitzungsmodus (seit 24.11.2026, aus SchoolCraft): **Beschlussfähigkeit** aus der Anwesenheit (anwesende Stimmberechtigte im Verhältnis zur
  ⚑ Quote `BeschlussfaehigMehrAlsProzent`, Standard: mehr als die Hälfte); **Plausibilität**: Ja + Nein + Enthaltung höchstens so viele wie anwesende
  Stimmberechtigte (nicht bei Gremienprotokollen, dort zählt das ganze Gremium); **„Geheim abstimmen“** startet je TOP ein geheimes Meinungsbild nur für
  die Anwesenden mit kurzer Frist (⚑ `SitzungAbstimmungMinuten`, 10) – alle stimmen am Handy, das Ergebnis wird automatisch Beschluss des TOP; Rückfall
  **Stimmzettel auszählen und erfassen** (Vermerk im Beschluss).
- ✅ **Beamer-Ansicht** (seit 24.11.2026, aus SchoolCraft „Info-Monitore“): Aus dem Sitzungsmodus erzeugt der Vorstand eine geheime Adresse für den
  Beamer (`/beamer/…`, ohne Anmeldung, nur der SHA-256-Prüfwert wird gespeichert, ein neuer Link sperrt den alten, gültig bis zum Ende des Sitzungstags,
  sperrbar, Rate-Limit). Der Beamer zeigt Tagesordnung, laufenden TOP, Beschlussfähigkeit, laufende Abstimmungen („12 von 18 haben abgestimmt“) und
  Ergebnisse, lädt sich alle zehn Sekunden neu – keine Notizen, Unterlagen, Namen oder Abwesenheitsgründe. Vorschau für Angemeldete mit Sitzungsrechten.
- Vorgegeben, aber flexibel: TOPs umsortieren, einfügen, vertagen oder zusammenlegen; Vertagtes wandert in die nächste Einladung.
- Nach der Sitzung: Protokoll als Entwurf, Freigabe durch Sitzungsleitung, Versand und Ablage; Beschlussliste und offene Aufgaben sind fraktionsweit durchsuchbar.
- Dieselbe Protokoll-Engine dient auch den eigenen Ausschussprotokollen (Modul 7), nur mit anderer Vorlage.

### 10 bis 19. Zusatzmodule

| Nr. | Modul | Kernfunktionen | Stufe | Stand |
| --- | --- | --- | --- | --- |
| 10 | RIS-Anbindung (OParl) | Gremien, Sitzungen, Tagesordnungen, Vorlagen und Beschlüsse aus dem Ratsinformationssystem regelmäßig abgleichen; Vorlagen direkt an Protokoll und Antrag verknüpfen | 1 | ◐ OParl-Adapter und nächtlicher Abgleich vorhanden, im Betrieb Mock mit Grevener Gremien |
| 11 | Mandatsübersicht | Wer sitzt in welchem Gremium, ordentlich oder Stellvertretung; **wird aus dem RIS synchronisiert** und nur um fraktionsinterne Angaben ergänzt (z. B. Rang der Vertretung, Sprecherrolle) | 1 | ✅ bitemporal; Abgleich wie Modul 10 |
| 12 | Aufgaben und Zuständigkeiten | Aufgaben aus Protokollen, Anträgen und Anliegen; Zuständige, Frist, Erinnerung; Themenpaten pro Politikfeld | 1 | ✅ |
| 13 | Abstimmungen, Umfragen, Terminfindung | Schnelle Meinungsbilder, Umfragen und Terminfindung (wie Doodle) innerhalb der Fraktion; **geheime Abstimmung** (siehe unten) | 2 | ✅ |
| 14 | Anfragen an die Verwaltung | Gestellte Anfragen mit Frist verfolgen, Antwort ablegen, Erinnerung bei Überschreitung | 2 | ✅ |
| 15 | Beschlusslage-Archiv | Was hat Rat oder Ausschuss wann beschlossen, was hat die Fraktion beschlossen; durchsuchbar, aus RIS und eigenen Protokollen gespeist | 2 | ✅ (RIS-Teil wie Modul 10) |
| 16 | Kontakte | Vereine, Verwaltung, Presse, Initiativen; Ansprechpartner pro Thema, letzte Kontakte | 2 | ✅ |
| 16a | Rundschreiben | Fraktionsinfo, Einladungen und Mitteilungen an Ratsmitglieder, Fraktion oder Kampagnenteam; Gestaltung (schlicht, Fraktionsinfo, Einladung), Anrede je Person nach ihrer Einstellung, förmlich oder als Sammelanrede; Versand über den Postausgang; Archiv als Vorlage (seit 24.11.2026, aus SchoolCraft) | 2 | ✅ |
| 17 | Bürgeranliegen | Eingang per Formular oder E-Mail, Zuweisung an zuständiges Mitglied, Status bis zur Antwort | 3 | ✅ (Löschfrist für Name/Kontakt) |
| 18 | Pressearbeit | Redaktionskalender, Entwürfe von Pressemitteilungen und Social-Media-Beiträgen mit Freigabe, Pressespiegel | 3 | ✅ (vier Augen) |
| 19 | Finanzen | Budget der Fraktion, Spenden, Auslagen mit Belegfoto vom Handy und Freigabe zur Erstattung durch den Schatzmeister/Kassier; Kassenbericht | 3 | ✅ Fraktions- und Wahlkampfkasse getrennt |

**Geheime Abstimmung (Modul 13, seit 24.11.2026, aus SchoolCraft FA-3304 entwickelt) ✅:** Antragsabstimmung, Meinungsbild und Umfrage
können **geheim** laufen (Terminfindung nie). Die Stimmberechtigten werden beim Start als feste Liste gespeichert (jetzt bei allen
Abstimmungen). Gespeichert wird getrennt: `Stimmvermerke` (Abstimmung, Person, Zeitpunkt; eindeutig je Person) und `Stimmzettel`
(Abstimmung, Option) **ohne Person und ohne Zeitpunkt**, beide im selben Speichervorgang (eine Transaktion). Stimmzettel haben eine
**zufällige Id (UUIDv4)** statt der zeitlich sortierbaren UUIDv7 und liegen in einer Tabelle `WITHOUT ROWID`, damit weder Id noch Lage in der
Datei die Reihenfolge der Stimmabgabe verraten; ein Architekturtest sichert das ab. Kein Zwischenstand vor dem Ende, die Stimme ist endgültig
(Rückfrage vor dem Absenden), das Ende kommt zur Frist, durch den Vorstand oder automatisch, sobald alle abgestimmt haben. Unter einer
Mindestzahl von Stimmen (Standard 3) wird keine Verteilung gezeigt. Protokoll, Logs und Push nennen nie die Option. Offene (namentliche)
Abstimmungen bleiben wie bisher: Zwischenstand sichtbar, Stimme bis zur Frist änderbar.

**Ehrliche Grenze:** Gegen den Betreiber des Servers, der die Datenbank laufend beobachtet oder Anfragen mitschneidet, schützt das nicht
vollständig (er könnte zwischen zwei Stimmabgaben vergleichen). Für Fraktionszwecke angemessen; eine kryptografische Lösung (blinde Signaturen,
Ende-zu-Ende) wäre ein eigenes Vorhaben mit eigener Entscheidung.

**⚑ Geschäftsordnung prüfen** (Einstellungen im Abschnitt `Geschaeftsordnung`, Annahmen): ob ein einzelnes Mitglied geheime Abstimmung verlangen
kann (heute: wer die Abstimmung startet, entscheidet); bei welchen Abstimmungsarten sachkundige Bürger:innen mitstimmen
(`SachkundigeStimmenMit`, Standard: alle außer Antragsabstimmungen); Mindestzahl der Stimmen für eine geheime Auswertung (`GeheimMindeststimmen`, 3).

**Wahlen und Ämter mit Amtszeit (Erweiterung von Modul 13, seit 24.11.2026, aus SchoolCraft Modul 33) ✅:** Der Vorstand legt eine Wahl an
(Fraktionsvorsitz, 1./2. Stellvertretung, Beisitz, Schatzmeister/Kassier, Sprecher:in je Ausschuss, Benennung z. B. für einen Aufsichtsrat) mit
Beginn und Ende der Amtszeit (Standard: Ende der Wahlperiode). Kandidieren kann jedes Ratsmitglied selbst, der Vorstand schlägt Personen vor;
wahlberechtigt ist, wer bei Wahlgängen stimmberechtigt ist (abgeleitet, nicht gepflegt). Ein Wahlgang ist eine Abstimmung der Art „Wahl“,
standardmäßig **geheim** nach dem Verfahren oben. Mehrheit: mehr als die Hälfte der gültigen Stimmen; bei einer Kandidatur Ja gegen Nein;
erreicht niemand die Mehrheit, **Stichwahl** der Bestplatzierten mit einfacher Mehrheit, bei Gleichstand **Los** (der Vorstand erfasst es). Die
gewählte Person (oder für sie der Vorstand) **nimmt die Wahl an**: Dann entsteht eine Amtszeit, Rolle (Vorstand bzw. Kassier) und Funktion gelten
**bitemporal ab Beginn der Amtszeit** mit der Wahl als Grund, die Amtszeit der bisherigen Person endet am Vortag (ihre Rolle auch, wenn sie sie
durch kein anderes Amt hat). Ein **Wahlprotokoll** fasst Kandidaturen, Wahlgänge, Feststellung und Annahme zusammen. Acht Wochen vor Ende einer
Amtszeit legt die Fristenprüfung die Aufgabe „Neuwahl vorbereiten“ in den Korb des Vorstands. **Ohne Wahlgang** (z. B. per Akklamation oder wenn die
GO keine Wahl verlangt ⚑) weisen Vorstand oder Geschäftsführung ein Amt unter **Amt direkt zuweisen** zu: Person, Beginn, Grund (Pflicht) – Amtszeit,
Rolle und Funktion gelten dann genauso bitemporal ab dem Datum mit dem Grund im Verlauf, die bisherige Amtszeit endet am Vortag. Ein Wahlergebnis wird
mit **einem Klick** („Wahl annehmen“, mit Rückfrage) in Amt, Rolle und Funktion übernommen. ⚑ Einstellungen `WahlEnthaltungenZaehlen` (nein),
`WahlStichwahl` (ja), `WahlGeheimStandard` (ja), `WahlperiodeEnde` (31.10.2030, angenommen), `NeuwahlVorlaufTage` (56).

**SmartStatistics (seit 28.11.2026, aus SchulPerfekt FK-13; gleicher Kern wie in VhsPerfekt) ✅:** Statistiken aus einem semantischen Katalog
– Termine und Stunden (alle außer dem Kampagnenteam), Rückmeldungen und Vertretungsfälle (Vorstand, Administration) nach Gremium, Terminart,
Monat, Wochentag, Rückmeldung bzw. Stand der Vertretung –, beschrieben per Formular oder von einer KI, die nur den Katalog kennt (JSON, kein SQL).
FraktionPerfekt prüft deterministisch (Rolle, höchstens 3 Dimensionen und 2 Jahre, Mindestzellgröße k = 5 mit komplementärer Unterdrückung,
Differenzschutz gegen frühere Abfragen derselben Person in 90 Tagen), rechnet selbst und zeigt das Ergebnis nur der fragenden Person; Probelauf mit
erfundenen Daten, jeder Lauf im Protokoll, Statistiken speichern und teilen. Offen: KI-Agent per MCP wie in SchulPerfekt.

**RIS in Greven (Sternberg SD.NET):** Adresse `greven.ratsinfomanagement.net`. SD.NET kann eine OParl-Schnittstelle bereitstellen; ob sie in Greven freigeschaltet ist, ist weiter ungeklärt. OParl liefert nur öffentliche Inhalte (Gremien, Personen, Mitgliedschaften, Sitzungen, Tagesordnungen, Vorlagen, Dateien), und zwar nur lesend. Nichtöffentliche Unterlagen gibt es nur über den persönlichen Mandatsträger-Zugang; die App verlinkt dorthin, statt sie zu kopieren. Ist OParl nicht aktiv, sind ein iCal-Export der Sitzungstermine oder eine Anfrage der Fraktion an die Verwaltung, die Schnittstelle freizuschalten, die Wege. Bis dahin werden Mandate einmalig importiert und von Hand gepflegt. Das RIS steht hinter einem Bot-Schutz, der automatisierte Zugriffe blockt (Test am 15.11.2026: 403); für den Abgleich muss die IP des Servers dort freigegeben werden.

Für Kontakte und Bürgeranliegen gelten eigene Datenschutzhinweise und Löschfristen, da hier Daten von Personen außerhalb der Fraktion liegen.

### 20. Wissensbereich (Wiki) mit KI-Schnittstelle ◐

- ✅ Wiki für die ganze Fraktion: Bereiche für Abläufe, Themen und Politikfelder, Gremien, Positionen und Hintergründe; Seiten mit Versionsverlauf, Vorlagen, `[[Seitenlinks]]`, Bildern, Rechten (vertraulich) und Volltextsuche (SQLite FTS5). Derselbe Editor wie für Anträge.
- ◐ **KI-Schnittstelle**: API und MCP-Server vorhanden, über die ein Sprachmodell Seiten lesen, durchsuchen und Änderungen vorschlagen kann; im Betrieb noch ein Mock (⏳ echtes Modell mit Auftragsverarbeitungsvertrag oder selbst gehostet). Aufgaben der KI:
  - veraltete Angaben und Widersprüche finden, etwa zu neueren Beschlüssen
  - Dubletten zusammenführen, verwaiste Seiten einordnen, Struktur und Verlinkung vorschlagen
  - Lücken aus Protokollen und Beschlüssen ergänzen
  - Fragen beantworten, mit Verweis auf die Quellseiten
- **Die KI ändert nichts direkt**: Jede Umstrukturierung kommt als Änderungsvorschlag mit Vorher-nachher-Ansicht, den eine verantwortliche Person annimmt oder ablehnt. Alles wird protokolliert.
- Die KI arbeitet mit einem eigenen Konto und sieht nur freigegebene Bereiche; vertrauliche Seiten bleiben ausgeschlossen.

### Außerhalb des Plans: Easteregg-Spiel ✅

Ein kleines Point-and-Click-Spiel in 3D („Joe & Chani und Grevens Gral der Demokratie“) mit realen Greven-Schauplätzen (LoD2) unter `/spiel3d` (die frühere Pixel-Fassung unter `/spiel` ist entfernt und leitet dorthin um), ohne Bezug zu Fachdaten; dazu ein Spickzettel mit Direkteinstiegen unter `/cheatsheet`. Details: `docs/spiel.md`.

## Bedienung und Integration ins Handy und den Rechner

Die App soll sich wie eine native App anfühlen und ohne Schulung nutzbar sein. Dazu gehören fünf feste Vorgaben.

| Anforderung | Lösung | Stand |
| --- | --- | --- |
| Anmeldung wie am Handy gewohnt | Passkeys (WebAuthn): Anmeldung per Face ID, Touch ID oder Fingerabdruck, Anmeldelink per Mail als Rückfall; danach lange Sitzung | ⏳ Bisher nur **Testanmeldung** (Konto wählen, ohne Passwort) – auf dem Server deshalb nur hinter dem Zugangspasswort von nginx |
| Wirkt wie eine native App | PWA (Manifest, Service Worker, App-Shortcuts) mit schlanken Handy-Seiten; zusätzlich dünne Capacitor-Hülle für App Store und Google Play | ✅ PWA · ⏳ Capacitor-Hülle |
| Kalender in der nativen Kalender-App | Persönlicher Abo-Link (webcal://) mit widerrufbarem Token; für sofortige Änderungen zusätzlich CalDAV | ✅ Abo · ⏳ CalDAV |
| Benachrichtigungen als native Mitteilung | Web Push (VAPID) mit Aktionsknopf („Ich vertrete“); APNs/FCM für die App-Hülle; Inhalte knapp, nichts Vertrauliches auf dem Sperrbildschirm | ◐ Web Push eingebaut, ohne produktive VAPID-Schlüssel · ⏳ APNs/FCM |
| Dateien im Explorer und Finder | Nextcloud-Desktop-Client mit virtuellen Dateien | ⏳ (WebDAV-Adapter vorhanden, keine Nextcloud) |

### Einfachheit und vorgeschlagene Folgeschritte ✅

- **Startseite „Heute“** zeigt nur, was jetzt zu tun ist: nächste Termine, offene Anfragen und Abstimmungen, Hinweise (eigene Kampagnentermine, Gebiete, Tickets, Fristen), jeweils mit einer Ein-Tipp-Antwort.
- **Schnellaktionen** für die Standardprozesse: Abwesenheit melden, Raum buchen, Antrag starten, Fraktionssitzung einladen, Plakat erfassen, Auslage einreichen.
- **Neu-Formulare mit langem Text** (Anfrage, Antrag, Fassung, Pressemitteilung, Bürgeranliegen, Kampagne, Termin, Ticket) öffnen einen großen Dialog mit Editor (WYSIWYG, Symbolleiste; Markdown nur über einen unauffälligen Knopf).
- **Kleine Objekte** (Kontakt, Abstimmung, Wahl, Gebiet) legt am Rechner einheitlich **„+ … hinzufügen“** an (seit 24.11.2026, aus SchoolCraft FA-3229):
  kleiner Dialog mit OK und Abbrechen; OK ist gesperrt, solange Pflichtangaben fehlen, und nennt sie („Es fehlt noch: Name“). Die Handy-Seiten bleiben
  einfache Formulare.
- **Folgeschritte schlägt das System nach jedem Abschluss vor**, als Karte mit einem Knopf:

| Wenn … | … schlägt das System vor |
| --- | --- |
| eine Abwesenheit eingetragen ist | „In 2 Sitzungen fehlt dann jemand: Vertretung anfragen?“ |
| eine Einladung zu einem öffentlichen Termin angelegt ist | Besetzungsanfrage mit N Plätzen an alle senden |
| ein Antrag in der Fraktion beschlossen ist | PDF erzeugen, einreichen, der passenden Ratssitzung zuordnen |
| eine Fraktionssitzung terminiert ist | Raum buchen, Einladung mit Vorlage-TOPs versenden |
| ein Protokoll freigegeben ist | Aufgaben verteilen, vertagte TOPs in die nächste Einladung übernehmen |
| ein öffentlicher Termin vorbei ist | Kurzbericht anlegen |
| eine Kampagne angelegt ist | Termin anlegen, Gebiete anlegen, Kampagne auf „aktiv“ setzen |
| der Wahltag einer Kampagne vorbei ist | Plakate abhängen (Abhängliste am Handy) |

**Alles-Suche** (aus SchoolCraft, seit 24.11.2026) ✅: Die Suche in der Kopfzeile schlägt am Rechner beim Tippen Treffer und **Funktionen** vor
(„Abwesenheit melden“, „Abstimmung starten“, „Auslage einreichen“ – nur, was die aktive Rolle darf), mit Pfeiltasten und <kbd>Strg</kbd>+<kbd>K</kbd>;
jeder Bereich sucht mit den Rechten seines Moduls, höchstens acht Treffer je Bereich (Vorschläge: drei). Auf dem Handy bleibt die Suchseite.

**Fehlertolerante Suche** (aus SchoolCraft, seit 24.11.2026) ✅: Personen, Kontakte und Namen in Bürgeranliegen werden wie getippt gefunden
(Groß/klein, ä = ae, ß = ss, Akzente, Präfixe, ein Tippfehler, ab acht Buchstaben zwei), in der globalen Suche und in jeder Personenauswahl.

Die Vorschläge sind feste Regeln, keine KI; das macht sie vorhersehbar. Eine KI-Unterstützung (z. B. Antragsentwurf aus Stichpunkten) kann später dazukommen.

## Datenmodell

Rund ein Dutzend Kernentitäten tragen alle Module; „Gremium“ und „Termin“ sind die Knoten, an denen fast alles hängt. Das vollständige, aus dem Code erzeugte Schema steht in `docs/datenbank-schema.md`; die Regeln in `docs/datenbank-einleitung.md`, der zeitliche Personenaufbau in `docs/personen-zeitlich.md`.

| Entität | Wichtige Felder | Beziehungen |
| --- | --- | --- |
| Person | Id; Namensbestandteile, Kontakte, Anschriften, Geschlecht, Rollen jeweils mit zeitlicher Gültigkeit | ist Mitglied in Gremien, hat Abwesenheiten |
| Gremium | Name, Art (Rat, Ausschuss, Arbeitskreis), zeitlich gültig | hat Mitgliedschaften, Sitzungen, Ordner |
| Mitgliedschaft | Funktion (ordentlich, Stellvertretung), Rang der Vertretung, Amt – bitemporal | verbindet Person und Gremium |
| Termin | Art, Beginn, Ende, Ort; optional Kampagne und Plätze | gehört optional zu Gremium oder Kampagne; hat Teilnahmen, Buchungen, ToDos |
| Teilnahme | Status (zugesagt, abgesagt, vertritt) | verbindet Person und Termin; Einbuchen in Kampagnentermine |
| Besetzungsanfrage | benötigte Anzahl N, Frist, Modus | gehört zu Termin; hat Meldungen |
| Abwesenheit | Von, Bis, Grund (optional, privat) | gehört zu Person; löst Vertretungsanfragen aus |
| Ressource | Name, Typ, Freigabe nötig | hat Buchungen |
| Buchung | Von, Bis, Zweck | verbindet Ressource, Person, optional Termin |
| Antrag | Titel, Status, aktuelle Fassung | hat Fassungen, Kommentare, Abstimmungen; Ziel-Gremium |
| Wahl / Kandidatur / Amtszeit | Amt, Amtszeit, geheim, Status, Ergebnis / Person / Person, Amt, von–bis | Wahlgänge sind Abstimmungen; Amtszeit aus angenommener Wahl, Rolle und Funktion bitemporal an der Person |
| Abstimmung | Frage, Frist, Quorum, geheim, Ergebnis | hat Stimmberechtigte (feste Liste), Stimmen (namentlich) bzw. Stimmvermerke und Stimmzettel (geheim, ohne Verbindung); gehört zu Antrag oder frei |
| Protokoll | Sitzung, Vorlage, TOPs, Anwesenheit, Notizen | gehört zu Termin; hat Beschlüsse und Aufgaben |
| Kampagne | Name, Zeitraum, Status, Wahltag | hat Plakate, Gebiete, Termine, Tickets |
| Plakat | Koordinaten, Motiv, Status, Foto, erfasst von | gehört zu Kampagne |
| Gebiet | Name, Art, Status, zugeteilt an | gehört zu Kampagne |
| ToDo / ToDo-Vorlage | Text, zuständig, erledigt wer/wann / Name und Einträge | ToDo gehört zu Termin; Vorlage ist Kopiervorlage |
| Ticket | Nummer, Titel, Status, Priorität, Fälligkeit, Bezug | gehört zu Kampagne; hat Kommentare |
| Datei / Bild | Ablageschlüssel (GUID), Freigabe | an Antrag, Protokoll, Termin, Wiki-Seite, Ticket oder Ordner |

Die Zusatzmodule bringen weitere Entitäten mit: Aufgabe, Anfrage, Anliegen, Kontakt, Beschluss, Pressebeitrag, Beleg und Wikiseite (mit Versionen und KI-Änderungsvorschlägen). Gremien, Sitzungen, Vorlagen und Mandate kommen aus dem RIS und werden dort gepflegt, im System nur gespiegelt und ergänzt.

Abwesenheitsgründe sind Gesundheitsdaten, wenn „krank“ drinsteht: Das Feld bleibt optional und ist nur für die Person selbst und die Geschäftsführung sichtbar.

## Architektur und Technik

Eine eigene Web-App für die fraktionsspezifische Logik; Dateien perspektivisch über Nextcloud. So bauen wir nur, was es nicht schon gut gibt.

**Grundlage ist die Architektur von VhsPerfekt** (.NET, Blazor, PostgreSQL – beide bis 11/2026 mit SQLite; lokal unter `C:\repos\vhsperfekt`), damit Bausteine, Muster und Erfahrungen direkt übernommen werden. Übernommene Leitlinien (alle ✅):

- **Gesperrt heißt erklärt:** Nicht klickbare Knöpfe zeigen per Tooltip den Grund (z. B. „Abstimmung erst nach Ende der Kommentarfrist“).
- **Nächste sinnvolle Schritte:** Baustein `NaechsteSchritte` nach jeder Aktion; trägt die Folgeschritt-Regeln aus dem Abschnitt Bedienung.
- **Nichts geht unbemerkt raus:** Jede Mail, jeder Push und jeder Schnittstellenaufruf läuft über den Postausgang (Outbox), gespeichert mit der fachlichen Änderung, per Hintergrundjob zugestellt, protokolliert. Im Demobetrieb verlässt nichts das System (Demo-Schutz).
- **Nichts wird überschrieben:** Personenangaben, Mandate, Mitgliedschaften und Rollen sind bitemporal (gültig von/bis, erfasst/ersetzt, je Änderung ein Änderungsvorgang); Anträge, Wiki-Seiten und Protokolle haben Fassungen.
- **Protokoll mit Pseudonymen,** Aufgabenkörbe je Rolle mit Übernehmen/Zuweisen/Eskalation, Abwesenheit mit Vertretung.
- **Kalender-Abo mit widerrufbarem Token** (nur als Hash gespeichert), mobile Seiten statisch gerendert.
- **30-Minuten-Korrekturregel** (aus SchoolCraft FA-3235, seit 24.11.2026): Eigene Einträge lassen sich 30 Minuten lang ohne Begründung zurückziehen,
  danach – und für die Zuständigen jederzeit – nur mit Begründung; der Eintrag bleibt als Storno erhalten. Gilt für Beschlüsse im Sitzungsmodus
  (solange das Protokoll änderbar ist; zurückgezogene zählen nicht zur Beschlusslage), Kommentare an Anträgen und Auslagen vor der Entscheidung –
  ausdrücklich **nicht** für Kassenbuchungen.
- **Rückfrage vor Folgenreichem** (aus SchoolCraft, seit 24.11.2026): Löschen, Stornieren, Widerrufen, Zurückziehen, Absagen einer Vertretung,
  Sitzung beenden, Protokoll freigeben, Abstimmung abschließen und geheime Stimmabgabe erst nach Rückfrage, die Objekt und Folge nennt; am
  Rechner als Dialog, auf den statischen Handy-Seiten per `data-rueckfrage`. Ein-Tipp-Antworten, die sich ändern lassen (Zusage/Absage zu
  einem Termin), fragen bewusst nicht nach.

| Baustein | Umsetzung | Stand |
| --- | --- | --- |
| Aufbau | .NET 11, Projekte Domain / Application / Infrastructure / Adapters.Mocks / Web, Tests mit xUnit v3 + Shouldly, Architekturtests | ✅ |
| Oberfläche | Blazor Web App mit Radzen; Verwaltungsseiten interaktiv (Server), Handy-Seiten statisch gerendert; große Dialoge für Neu-Formulare | ✅ |
| Texte und Editor | Toast UI Editor (WYSIWYG, Markdown im Hintergrund), Darstellung mit Markdig und HTML-Bereinigung; Bilder per Strg+V, im Browser verkleinert, abgelegt unter GUID, Rechte vom „Besitzer“ (Antrag, Wiki-Seite, Ticket …) | ✅ |
| Datenbank | EF Core + PostgreSQL 17 (seit 25.11.2026, vorher SQLite) nach den **Datenbank-Regeln aus VhsPerfekt**: 3NF ohne Kopien und ohne JSON-Spalten, bitemporale Versionen mit Tabelle `Aenderungsvorgaenge`, Ids als `uuid` (UUIDv7), Zeitpunkte als `timestamptz` in UTC, Kalendertage als `date`, ICU-Collation `DIN5007_2` für Namen, Volltextsuche im Wiki mit `tsvector`; jede Spalte eingestuft und per Architekturtest geprüft | ✅ siehe `docs/datenbank-*.md` |
| Mandanten | Konfiguration je Mandant (eigene Datenbank, Briefkopf, Zeitzone), Auswahl über den Hostnamen; Hintergrundaufträge (Postausgang, Fristen, Vertretungsfristen) laufen je Mandant | ◐ vorbereitet, im Betrieb ein Mandant |
| Übungsinstanz | Mandant mit `Uebung=true` (aus SchoolCraft FK-14, ohne Spielzeit): eigener Host (z. B. `uebung.…`), eigene Datenbank mit frischen Demodaten, **Zurücksetzen** auf der Hilfeseite (Administration, Vorstand) baut neue Demodaten in einer Zwischendatenbank und tauscht sie gegen die Übungsdatenbank; dort Touren und Testanmeldung an, Demo-Schutz für Mails. Gibt es eine Übungsinstanz, laufen Touren nur dort; `Anmeldung:TestanmeldungNurInUebung` schaltet die Testanmeldung im Echtbetrieb ab, sobald es Passkeys gibt | ✅ (Spielzeit/Zeitraffer ⏳ bei Bedarf) |
| PDF | PDFsharp/MigraDoc aus Markdown, Briefkopf je Mandant | ✅ |
| Anmeldung | ASP.NET Core Identity mit Passkeys, Anmeldelink per Mail als Rückfall | ⏳ bisher Testanmeldung; außerhalb der Entwicklung startet die App nur mit ausdrücklicher Freigabe |
| Hintergrundjobs | Quartz.NET: Postausgang, RIS-Abgleich, Erinnerungen, Fristen und Löschfristen, Eskalation, KI-Prüfung | ✅ |
| Benachrichtigung | Web Push (VAPID) für die PWA, E-Mail – alles über den Postausgang | ◐ Mailkanal ist Mock (⏳ SMTP), Web Push ohne produktive Schlüssel |
| Kalender | ICS-Abo pro Person (webcal, widerrufbares Token) | ✅ · ⏳ CalDAV |
| Dateien | lokal oder WebDAV (Nextcloud) | ◐ lokal im Betrieb |
| Karten | Leaflet mit OpenStreetMap | ✅ |
| RIS | OParl-Adapter hinter einem Port, Mock mit Grevener Gremien | ◐ |
| KI | API + MCP-Server, Mock-Modell | ◐ |
| Betrieb | Linux-Server `liebler.iui.hs-osnabrueck.de/fraktionperfekt` (Klaus' Server, derselbe wie VhsPerfekt): framework-abhängiger Build (gemeinsame .NET-Runtime aus VhsPerfekt-Schritt 09), systemd, nginx mit Zugangspasswort (Basic Auth) davor, Daten in `/var/lib/fraktionperfekt`, Sicherung vor jedem Update und täglich, automatischer Rückweg; Ausrollen per `deploy/server/deploy.ps1` | ✅ seit 17.11.2026, siehe `docs/deploy.md` |
| Schema-Änderungen | Migrationen beim Start; die Migration „Initial“ ist seit dem ersten Ausrollen eingefroren, Änderungen nur als **zusätzliche** Migrationen | Regel |

Alternative ohne Eigenentwicklung: Nextcloud mit Kalender, Deck, Forms und Collabora deckt Kalender, Dateien und Texte ab, aber nicht Vertretungslogik, Terminbesetzung, Abstimmungen mit Quorum oder die Plakatkarte. Diese vier Punkte sind der eigentliche Mehrwert einer eigenen App.

## Datenschutz, Sicherheit, Hosting

Die Fraktion ist Verantwortliche im Sinne der DSGVO; das System verarbeitet personenbezogene Daten und teils politische Meinungen (Art. 9 DSGVO). Daraus folgen wenige, aber feste Vorgaben.

- **Hosting:** Deutschland/EU, beim Betreiber oder mit Auftragsverarbeitungsvertrag bzw. auf Infrastruktur der Partei oder Kommune.
- **Verzeichnis der Verarbeitungstätigkeiten** und Datenschutzhinweis für Mitglieder und Kampagnenteam; das Kampagnenteam sieht nur Kampagnen und öffentliche Termine. ⏳ Dokumente erstellen.
- **Anmeldung:** ✅ ASP.NET Core Identity mit Passkeys, Passwort und TOTP, Zugangslinks und optional SAML/OIDC; zweiter Faktor Pflicht für Administration, Vorstand und Kassier. Klick-Anmeldung nur in der Übungsinstanz.
- **Demodaten** enthalten echte Namen der Fraktion und die echten Mailadressen des Vorstands, alle Vorgänge sind erfunden; mit Demodaten verschickt der Postausgang nichts.
- **Verschlüsselung** im Transport (TLS); Sicherungen vor jedem Update und täglich, mit `age` verschlüsselbar und außer Haus kopierbar (Deploy-Kit). ⏳ Feldverschlüsselung (NFA-04).
- **Löschkonzept** ✅ als Fristenprüfung: u. a. abgehängte Plakate und Zusagen vergangener Kampagnentermine nach einem halben Jahr, Name und Kontakt bei erledigten Bürgeranliegen nach Frist.
- **Fotos von Plakaten** ohne erkennbare Personen; Standortdaten nur des Plakats, nicht der hängenden Person.
- **Nichtöffentliche Sitzungsunterlagen** der Kommune unterliegen der Verschwiegenheit: Ablage nur in Ordnern mit entsprechend engem Zugriff.

Den Betrieb (Updates, Sicherungen, Monitoring) übernimmt der Betreiber.

Zielbild, Anforderungen und Präsentation zu Sicherheit und Betrieb gelten gemeinsam für alle Systeme auf Basis von webkern
([Anforderungen WK-…](https://github.com/klaus-liebler/webkern/blob/main/docs/sicherheit-und-betrieb/anforderungen.md));
Systemprofil und Stand je WK-Nummer: [sicherheit-und-betrieb.md](sicherheit-und-betrieb.md).

### Anforderungen an Sicherheit und Betrieb

| ID | Anforderung |
| --- | --- |
| NFA-01 | Verwaltung in der Anwendung auf Netze beschränkbar (`Sicherheit:VerwaltungNetze`, Standard aus); Kalender-Abos bleiben erreichbar (WK-106). |
| NFA-02 | Uploads nach Größe, Endung und Dateisignatur prüfen; CSV-Exporte mit Formelschutz, XML ohne DTD (WK-206). |
| NFA-03 | Vier-Augen-Prinzip für Löschläufe und Exporte, ausgewiesenes Notfallkonto, erstes Konto nur mit einmaligem Einrichtungscode (WK-314 bis WK-316). |
| NFA-04 | Klassifizierung je Datenart im Code; Feldverschlüsselung (AES-256-GCM, Schlüsselversion, Rotation, Schlüssel je Mandant) für Abwesenheitsgründe, nichtöffentliche Protokolle und Sitzungsunterlagen, Abstimmungsdetails und interne Antragsentwürfe; Schlüssel als systemd-Credential bzw. Docker Secret (WK-401, WK-403 bis WK-405). |
| NFA-05 | Auskunft nach Art. 15 DSGVO als Export je Person; Löschkonzept mit Fristen je Datenart auch für Art.-9-Daten, Löschlauf im Vier-Augen-Prinzip (WK-408, WK-409). |
| NFA-06 | Betriebsanbindung: Abhängigkeitsprüfung in der CI, Logs wahlweise als JSON, OpenTelemetry (OTLP), `/metrics` nur aus Monitoring-Netzen, `/gesund/live`, `/gesund/bereit`, `/gesund/version` (WK-505 bis WK-509). |
| NFA-07 | Prüfbarkeit: getrenntes, hash-verkettetes Sicherheitsprotokoll mit SIEM-Weiterleitung, Rolle „Revision“, Sicherheitsbericht, Rollen-Rechte-Matrix aus dem Code, `security.txt`, Meldung von Lockerungen beim Start, Verarbeitungsverzeichnis, TOM und DSFA (WK-510, WK-601 bis WK-605, WK-607, WK-608). |
| NFA-08 | Deploy-Kit auf den gemeinsamen Stand bringen (WK-501). Umgesetzt 03.12.2026: Kit nur noch in webkern (`extern/webkern`). |
| NFA-09 | Mehrsprachige Oberfläche (WK-701 bis WK-709): Deutsch, wählbar auch Englisch, Spanisch, Arabisch (rechts nach links) und Ukrainisch; Wahl je Konto, Cookie oder Browser. Umgesetzt 03.12.2026 für Kopf, Menü, Handy-Ansicht, Befehlssuche und Anmeldung (Sprachpakete `Sprachen/*.po`, erste Übersetzung maschinell); Seiteninhalte folgen schrittweise. Formate, Dokumente und Protokoll bleiben deutsch. |

## MVP und Ausbaustufen

Das MVP deckt die Abläufe ab, die jede Woche anfallen: Sitzungen, Termine und Vertretungen. Wer das System wöchentlich nutzt, nutzt es später auch für Anträge und Kampagnen.

| Stufe | Bausteine | Iterationen | Stand |
| --- | --- | --- | --- |
| 1 – MVP | Fundament, Personen/Gremien/Mandate (bitemporal), Kalender mit ICS-Abo, Startseite „Heute“, Abwesenheit und Vertretung, Fraktionssitzungen und Protokolle, Aufgaben mit Körben und Themenpaten, RIS-Adapter (Mock) | I0–I2 | ✅ (RIS echt ⏳) |
| 2 – Zusammenarbeit | Anträge mit Fassungen und Abstimmung, Umfragen und Terminfindung, Terminbesetzung, Räume und Ressourcen, Dateien und Wiki mit Volltextsuche und KI-Schnittstelle | I3–I5 | ✅ (KI echt, Nextcloud ⏳) |
| 3 – Außenwirkung | Anfragen, Beschlusslage, Bürgeranliegen, Pressearbeit, Kontakte, Kampagnen (früher Wahlkampf) und Finanzen | I6–I7 | ✅ (Kampagnen am 17.11.2026 ausgebaut) |
| Feinschliff | Heute mit Hinweisen und Schnellaktionen, globale Suche, PWA, Web Push, Erinnerungen, Löschfristen; danach Datenbank-Regeln aus VhsPerfekt, große Editor-Dialoge, Betrieb auf dem Server | I8 und folgende | ✅ |
| Easteregg | Spiel „Joe & Chani und Grevens Gral der Demokratie“ | I9 | ✅ |
| Vor dem Echtbetrieb | Passkeys/echte Anmeldung, SMTP, produktive Web-Push-Schlüssel, echte KI, echte OParl- und Nextcloud-Anbindung, Capacitor-Hülle, Mandanten-Rest, Datenschutzdokumente, geführte Touren nur noch in der **Übungsinstanz** (Mandant mit `Uebung=true` einrichten – dann sind sie im Echtbetrieb automatisch aus; sonst `Abnahmemodus__Aktiv=false`), `Anmeldung__TestanmeldungNurInUebung=true` sobald Passkeys da sind | – | ⏳ |

Die Reihenfolge von Stufe 2 und 3 sollte vom nächsten Wahltermin abhängen; umgesetzt sind inzwischen alle drei Stufen. Die Zusatzmodule 10 bis 20 sind in ihrer Tabelle einer Stufe zugeordnet.

## Offene Fragen

Diese Punkte entscheiden über Technik und Reihenfolge; ohne Antwort gelten die Annahmen in Klammern. Beantwortete Fragen bleiben stehen.

1. ~~Wie groß ist die Fraktion, mit sachkundigen Bürger:innen und Helfer:innen?~~ **Beantwortet:** 18 Ratsmitglieder und 32 sachkundige Bürger:innen, dazu Geschäftsführung und Kampagnenteam.
2. Welche Werkzeuge laufen heute schon, etwa Nextcloud, Messenger-Gruppen, ein Partei-Tool? (Annahme: keine Nextcloud vorhanden)
3. Ist die OParl-Schnittstelle des Grevener SD.NET-RIS freigeschaltet? **Teilweise beantwortet:** Adresse des RIS ist `greven.ratsinfomanagement.net`. Offen: ob OParl aktiv ist und ob die Server-IP am Bot-Schutz freigegeben wird.
4. ~~Wann ist die nächste Kommunalwahl?~~ **Beantwortet:** Die letzte Kommunalwahl in NRW war am 14.09.2025, die nächste ist 2030 (Herbst, genauer Termin noch nicht festgelegt). Der Wahltag ist je Kampagne einstellbar; die Demo-Kampagne „Kommunalwahl 2030“ nimmt den 15.09.2030 an. Die aktive Demo-Kampagne ist eine Themenkampagne zu den Haushaltsberatungen.
5. ~~Wo soll gehostet werden?~~ **Beantwortet (Testsystem):** eigener Server von Klaus (`liebler.iui.hs-osnabrueck.de`), Betrieb durch Klaus. Offen: Hosting für den Echtbetrieb.
6. ~~Wo finde ich VhsPerfekt?~~ **Beantwortet:** lokal unter `C:\repos\vhsperfekt` (nur lesend genutzt).
7. ~~Soll das System später auch anderen Fraktionen angeboten werden?~~ **Beantwortet:** Mandantenfähigkeit ist vorbereitet (je Mandant eigene Datenbank, Auswahl über den Hostnamen); Open Source offen.
8. ~~Gibt es ein GitHub-Repository für den Code?~~ **Beantwortet:** Der Code liegt lokal (`C:\repos\fraktionperfekt`), ohne GitHub-Remote; Commits nur lokal.

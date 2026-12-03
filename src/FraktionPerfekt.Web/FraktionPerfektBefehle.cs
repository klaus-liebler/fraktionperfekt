using FraktionPerfekt.Adapters.Mocks;
using FraktionPerfekt.Application.Oberflaeche;
using FraktionPerfekt.Application.Suche;
using FraktionPerfekt.Domain.Personen;
using FraktionPerfekt.Web.Components.Layout;

using Webkern.Oberflaeche.Befehle;
using Webkern.Sprache;

namespace FraktionPerfekt.Web;

/// <summary>
/// Befehle für die Alles-Suche (Gruppe „Befehle“) und die Tastaturbefehle (webkern): alle Menüpunkte mit denselben Rechten wie im Menü
/// (aktive Rolle), die Funktionen aus <see cref="Funktionskatalog"/> als Formulare und weitere Ansichten. Jede Ansicht hat eine feste
/// Nummer für Alt+Nummer (Schema in <see cref="Hauptmenue"/>, Formulare 101–119 in <see cref="Formularnummern"/>); Strg+K springt wie
/// bisher in die Suche der Kopfzeile.
/// </summary>
public static class FraktionPerfektBefehle
{
    public const string Suchfeld = ".fp-kopfsuche input[name=q]";

    private static readonly Dictionary<string, string> Stichwoerter = new(StringComparer.Ordinal)
    {
        [""] = Texte.N("Stichwörter", "start startseite übersicht heute dashboard"),
        ["kalender"] = Texte.N("Stichwörter", "termine termin sitzungstermine"),
        ["hilfe"] = Texte.N("Stichwörter", "anleitung touren bedienung tastenkürzel"),
        ["aufgaben"] = Texte.N("Stichwörter", "todo erledigen offen"),
        ["abwesenheit"] = Texte.N("Stichwörter", "abwesend urlaub krank verhindert"),
        ["vertretungen"] = Texte.N("Stichwörter", "vertretung vertreten ersatz"),
        ["antraege"] = Texte.N("Stichwörter", "antrag beschlussvorlage"),
        ["abstimmungen"] = Texte.N("Stichwörter", "abstimmung umfrage meinungsbild terminfindung"),
        ["wahlen"] = Texte.N("Stichwörter", "wahl amt vorstand kandidatur"),
        ["sitzungen"] = Texte.N("Stichwörter", "sitzung protokoll tagesordnung einladung"),
        ["gremien"] = Texte.N("Stichwörter", "gremium ausschuss mandat rat"),
        ["personen"] = Texte.N("Stichwörter", "person mitglied mitglieder adressen"),
        ["ressourcen"] = Texte.N("Stichwörter", "raum räume buchen beamer lastenrad dienstwagen"),
        ["rundschreiben"] = Texte.N("Stichwörter", "rundmail fraktionsinfo"),
        ["besetzung"] = Texte.N("Stichwörter", "terminbesetzung wer geht"),
        ["statistik"] = Texte.N("Stichwörter", "smartstatistics auswertung zahlen"),
        ["anfragen"] = Texte.N("Stichwörter", "anfrage verwaltung"),
        ["beschluesse"] = Texte.N("Stichwörter", "beschluss beschlusslage"),
        ["anliegen"] = Texte.N("Stichwörter", "bürger bürgeranliegen"),
        ["presse"] = Texte.N("Stichwörter", "pressemitteilung medien"),
        ["kontakte"] = Texte.N("Stichwörter", "kontakt adressbuch"),
        ["wiki"] = Texte.N("Stichwörter", "wissen seiten"),
        ["dateien"] = Texte.N("Stichwörter", "datei dokumente ablage"),
        ["kampagnen"] = Texte.N("Stichwörter", "kampagne wahlkampf plakate"),
        ["finanzen"] = Texte.N("Stichwörter", "kasse budget haushalt"),
        ["auslagen"] = Texte.N("Stichwörter", "auslage erstattung beleg"),
        ["kalender-abo"] = Texte.N("Stichwörter", "abo ics push handy"),
        ["postausgang"] = Texte.N("Stichwörter", "mails ausgang versand"),
        ["protokoll"] = Texte.N("Stichwörter", "log änderungen"),
        ["betrieb"] = Texte.N("Stichwörter", "sicherung backup betrieb"),
        ["dokumentation"] = Texte.N("Stichwörter", "doku handbuch"),
    };

    /// <summary>Feste Nummern der Formulare (nach Titel im Funktionskatalog); neue Formulare bekommen die nächste freie Nummer ab 120.</summary>
    public static readonly IReadOnlyDictionary<string, int> Formularnummern = new Dictionary<string, int>(StringComparer.Ordinal)
    {
        ["Abwesenheit melden"] = 101,
        ["Termin anlegen"] = 102,
        ["Raum buchen"] = 103,
        ["Antrag starten"] = 104,
        ["Abstimmung starten"] = 105,
        ["Wahl vorbereiten"] = 106,
        ["Wahlen und Ämter"] = 107,
        ["Fraktionssitzung einladen"] = 108,
        ["Anfrage an die Verwaltung schreiben"] = 109,
        ["Bürgeranliegen erfassen"] = 110,
        ["Pressemitteilung schreiben"] = 111,
        ["Rundschreiben schreiben"] = 112,
        ["Kontakt anlegen"] = 113,
        ["Datei ablegen"] = 114,
        ["Wiki-Seite anlegen"] = 115,
        ["Plakat erfassen"] = 116,
        ["Auslage einreichen"] = 117,
        ["Kassenbericht"] = 118,
        ["Kalender-Abo einrichten"] = 119,
    };

    public static void Registrieren(BefehlsBauer b)
    {
        ArgumentNullException.ThrowIfNull(b);
        b.Suchfeld(Suchfeld, "Strg+K");

        foreach (var p in Hauptmenue.Punkte.Where(p => p.Geplant is null))
        {
            b.Ansicht(p.Titel, p.Ziel, Stichwoerter.GetValueOrDefault(p.Ziel), p.Gruppe, pruefung: p.Recht is null ? null : Recht(p.Recht), nummer: p.Nummer);
        }

        b.Bereich("Persönlich", g => g
            .Ansicht("Meine Einstellungen", "einstellungen", "ansprache du sie begrüßung", nummer: 72)
            .Ansicht("Anmeldung und Sicherheit", "konto/sicherheit", "passwort zweiter faktor passkey", nummer: 73)
            .Ansicht("Handy-Ansicht", "handy", "mobil smartphone schlank", nummer: 74));
        b.Ansicht("Zugänge verwalten", "verwaltung/zugaenge", "zugangslink sperren zweiter faktor", "Verwaltung", nummer: 95, pruefung: k => ValueTask.FromResult(
            MockAnmeldung.AlsBenutzer(k.Benutzer)?.Rollen.Contains(Rolle.Administration) == true));
        b.Ansicht("Ausführliche Suche", "suche", "suchen finden", "Übersicht", nummer: 11);
        b.Ansicht("Impressum", "impressum", "datenschutz anbieter", "Übersicht", oeffentlich: true, nummer: 12);

        b.Bereich("Formulare", g =>
        {
            foreach (var f in Funktionskatalog.Funktionen.Where(f => f.Ziel != "hilfe"))
            {
                g.Formular(f.Titel, f.Ziel, f.Stichwoerter, pruefung: Recht(f.Recht), nummer: Formularnummern.GetValueOrDefault(f.Titel));
            }
        });
        b.Aktion("Tastenkürzel anzeigen", "webkern:kuerzel", "hilfe tastatur kürzel tastenkürzel", "Hilfe");

        b.Ausnehmen("/anmelden", "Anmeldeseite")
            .Ausnehmen("/anmelden/zweiter-faktor", "Schritt innerhalb der Anmeldung")
            .Ausnehmen("/zugang", "nur über den Zugangslink mit Token")
            .Ausnehmen("/Error", "Fehlerseite")
            .Ausnehmen("/not-found", "Seite für unbekannte Adressen")
            .Ausnehmen("/wahlkampf", "frühere Adresse, leitet zu den Kampagnen weiter")
            .Ausnehmen("/wiki/vorschlaege", "Unterseite des Wikis mit eigener Rechteprüfung, erreichbar aus dem Wiki")
            .Ausnehmen("/handy/abwesenheit", "Handy-Ansicht; am Rechner „Abwesenheit melden“")
            .Ausnehmen("/handy/auslage", "Handy-Ansicht; am Rechner „Meine Auslagen“");
    }

    private static Func<BefehlsKontext, ValueTask<bool>> Recht(Func<Rolle?, Freigabe> recht)
        => k => ValueTask.FromResult(MockAnmeldung.AlsBenutzer(k.Benutzer) is { } wer && recht(wer.Rolle).Erlaubt);
}

using FraktionPerfekt.Adapters.Mocks;
using FraktionPerfekt.Application.Oberflaeche;
using FraktionPerfekt.Application.Suche;
using FraktionPerfekt.Domain.Personen;
using FraktionPerfekt.Web.Components.Layout;

using Webkern.Oberflaeche.Befehle;

namespace FraktionPerfekt.Web;

/// <summary>
/// Befehle für die Alles-Suche (Gruppe „Befehle“) und die Tastaturbefehle (webkern): alle Menüpunkte mit denselben Rechten wie im Menü
/// (aktive Rolle), die Funktionen aus <see cref="Funktionskatalog"/> als Formulare und weitere Ansichten. Alt+1 … Alt+9, Alt+0 = die
/// ersten zehn Menüpunkte in Menü-Reihenfolge; Strg+K springt wie bisher in die Suche der Kopfzeile.
/// </summary>
public static class FraktionPerfektBefehle
{
    public const string Suchfeld = ".fp-kopfsuche input[name=q]";

    private static readonly Dictionary<string, string> Stichwoerter = new(StringComparer.Ordinal)
    {
        [""] = "start startseite übersicht heute dashboard",
        ["kalender"] = "termine termin sitzungstermine",
        ["hilfe"] = "anleitung touren bedienung tastenkürzel",
        ["aufgaben"] = "todo erledigen offen",
        ["abwesenheit"] = "abwesend urlaub krank verhindert",
        ["vertretungen"] = "vertretung vertreten ersatz",
        ["antraege"] = "antrag beschlussvorlage",
        ["abstimmungen"] = "abstimmung umfrage meinungsbild terminfindung",
        ["wahlen"] = "wahl amt vorstand kandidatur",
        ["sitzungen"] = "sitzung protokoll tagesordnung einladung",
        ["gremien"] = "gremium ausschuss mandat rat",
        ["personen"] = "person mitglied mitglieder adressen",
        ["ressourcen"] = "raum räume buchen beamer lastenrad dienstwagen",
        ["rundschreiben"] = "rundmail fraktionsinfo",
        ["besetzung"] = "terminbesetzung wer geht",
        ["statistik"] = "smartstatistics auswertung zahlen",
        ["anfragen"] = "anfrage verwaltung",
        ["beschluesse"] = "beschluss beschlusslage",
        ["anliegen"] = "bürger bürgeranliegen",
        ["presse"] = "pressemitteilung medien",
        ["kontakte"] = "kontakt adressbuch",
        ["wiki"] = "wissen seiten",
        ["dateien"] = "datei dokumente ablage",
        ["kampagnen"] = "kampagne wahlkampf plakate",
        ["finanzen"] = "kasse budget haushalt",
        ["auslagen"] = "auslage erstattung beleg",
        ["kalender-abo"] = "abo ics push handy",
        ["postausgang"] = "mails ausgang versand",
        ["protokoll"] = "log änderungen",
        ["betrieb"] = "sicherung backup betrieb",
        ["dokumentation"] = "doku handbuch",
    };

    public static void Registrieren(BefehlsBauer b)
    {
        ArgumentNullException.ThrowIfNull(b);
        b.Suchfeld(Suchfeld, "Strg+K");

        var platz = 0;
        foreach (var p in Hauptmenue.Punkte.Where(p => p.Geplant is null))
        {
            platz++;
            b.Ansicht(p.Titel, p.Ziel, Stichwoerter.GetValueOrDefault(p.Ziel), p.Gruppe, pruefung: p.Recht is null ? null : Recht(p.Recht),
                kuerzel: platz <= 10 ? Tastenkuerzel.AltZiffer(platz).ToString() : null);
        }

        b.Bereich("Persönlich", g => g
            .Ansicht("Meine Einstellungen", "einstellungen", "ansprache du sie begrüßung")
            .Ansicht("Anmeldung und Sicherheit", "konto/sicherheit", "passwort zweiter faktor passkey")
            .Ansicht("Handy-Ansicht", "handy", "mobil smartphone schlank")
            .Ansicht("Zugänge verwalten", "verwaltung/zugaenge", "zugangslink sperren zweiter faktor", pruefung: k => ValueTask.FromResult(
                MockAnmeldung.AlsBenutzer(k.Benutzer)?.Rollen.Contains(Rolle.Administration) == true)));
        b.Ansicht("Ausführliche Suche", "suche", "suchen finden", "Übersicht");
        b.Ansicht("Impressum", "impressum", "datenschutz anbieter", "Übersicht", oeffentlich: true);

        b.Bereich("Formulare", g =>
        {
            foreach (var f in Funktionskatalog.Funktionen.Where(f => f.Ziel != "hilfe"))
            {
                g.Formular(f.Titel, f.Ziel, f.Stichwoerter, pruefung: Recht(f.Recht));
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

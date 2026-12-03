using FraktionPerfekt.Application.Oberflaeche;
using FraktionPerfekt.Application.Sicherheit;
using FraktionPerfekt.Domain.Gemeinsam;
using FraktionPerfekt.Domain.Personen;

using Webkern.Sprache;

namespace FraktionPerfekt.Application.Suche;

/// <summary>Eine Funktion, die die Alles-Suche anbietet („Abwesenheit melden“), mit Stichwörtern und Recht.</summary>
public sealed record Funktion(string Titel, string Stichwoerter, string Ziel, Func<Rolle?, Freigabe> Recht);

/// <summary>
/// Funktionen für die Alles-Suche (aus SchoolCraft FA-3231), dort als Formulare der Gruppe „Befehle“ (webkern, FraktionPerfektBefehle):
/// Tippen „abwes“ bietet „Abwesenheit melden“ an. Angeboten wird nur, was die
/// aktive Rolle darf (dieselben Regeln wie Menü und Schnellaktionen).
/// </summary>
public static class Funktionskatalog
{
    private static Freigabe KeinKampagnenteam(Rolle? r) => r is Rolle.Helferin or null ? Freigabe.Nein("Nur für die Fraktion, nicht für das Kampagnenteam.") : Freigabe.Ja;

    private static Freigabe JedeRolle(Rolle? r) => r is null ? Freigabe.Nein("Bitte anmelden.") : Freigabe.Ja;

    public static IReadOnlyList<Funktion> Funktionen { get; } =
    [
        new(Texte.N("Abwesenheit melden"), Texte.N("Stichwörter", "abwesend urlaub krank verhindert fehlen"), "abwesenheit?neu=1", Rechte.AbwesenheitMelden),
        new(Texte.N("Termin anlegen"), Texte.N("Stichwörter", "termin kalender neu eintragen"), "kalender?neu=1", Rechte.TermineAnlegen),
        new(Texte.N("Raum buchen"), Texte.N("Stichwörter", "raum ressource beamer lastenrad dienstwagen buchung"), "ressourcen?neu=1", JedeRolle),
        new(Texte.N("Antrag starten"), Texte.N("Stichwörter", "antrag neu schreiben"), "antraege?neu=1", KeinKampagnenteam),
        new(Texte.N("Abstimmung starten"), Texte.N("Stichwörter", "abstimmung umfrage meinungsbild terminfindung geheim"), "abstimmungen", KeinKampagnenteam),
        new(Texte.N("Wahl vorbereiten"), Texte.N("Stichwörter", "wahl wahlen amt vorstand vorsitz kassier sprecher benennung kandidatur"), "wahlen", Rechte.SitzungenSteuern),
        new(Texte.N("Wahlen und Ämter"), Texte.N("Stichwörter", "wahl wahlen amt aemter kandidieren kandidatur amtszeit"), "wahlen", KeinKampagnenteam),
        new(Texte.N("Fraktionssitzung einladen"), Texte.N("Stichwörter", "sitzung einladung tagesordnung"), "sitzungen", Rechte.SitzungenSteuern),
        new(Texte.N("Anfrage an die Verwaltung schreiben"), Texte.N("Stichwörter", "anfrage verwaltung"), "anfragen", KeinKampagnenteam),
        new(Texte.N("Bürgeranliegen erfassen"), Texte.N("Stichwörter", "anliegen buerger buergerin"), "anliegen", KeinKampagnenteam),
        new(Texte.N("Pressemitteilung schreiben"), Texte.N("Stichwörter", "presse mitteilung"), "presse", KeinKampagnenteam),
        new(Texte.N("Rundschreiben schreiben"), Texte.N("Stichwörter", "rundschreiben rundmail fraktionsinfo einladung mail an alle"), "rundschreiben", Postausgang.RundschreibenDienst.Recht),
        new(Texte.N("Kontakt anlegen"), Texte.N("Stichwörter", "kontakt adresse adressbuch"), "kontakte", KeinKampagnenteam),
        new(Texte.N("Datei ablegen"), Texte.N("Stichwörter", "datei hochladen upload dokument"), "dateien", JedeRolle),
        new(Texte.N("Wiki-Seite anlegen"), Texte.N("Stichwörter", "wiki seite wissen"), "wiki", JedeRolle),
        new(Texte.N("Plakat erfassen"), Texte.N("Stichwörter", "plakat kampagne wahlkampf"), "handy/plakat", JedeRolle),
        new(Texte.N("Auslage einreichen"), Texte.N("Stichwörter", "auslage beleg erstattung quittung"), "auslagen", JedeRolle),
        new(Texte.N("Kassenbericht"), Texte.N("Stichwörter", "kasse finanzen budget bericht"), "finanzen", Rechte.FinanzenEinsehen),
        new(Texte.N("Kalender-Abo einrichten"), Texte.N("Stichwörter", "kalender abo ics push handy mitteilungen"), "kalender-abo", JedeRolle),
        new(Texte.N("Hilfe und Tastenkürzel"), Texte.N("Stichwörter", "hilfe tastenkuerzel kuerzel tastatur bedienung"), "hilfe", JedeRolle),
    ];

    /// <summary>Passende Funktionen, die die Rolle ausführen darf, beste zuerst.</summary>
    public static IReadOnlyList<Funktion> Suchen(string? eingabe, Rolle? rolle, int hoechstens = 5)
        => string.IsNullOrWhiteSpace(eingabe)
            ? []
            : Unscharf.Ordnen(eingabe, Funktionen.Where(f => f.Recht(rolle).Erlaubt), f => $"{f.Titel} {f.Stichwoerter}", hoechstens);
}

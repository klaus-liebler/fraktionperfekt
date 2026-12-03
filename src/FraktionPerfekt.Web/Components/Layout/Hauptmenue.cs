using FraktionPerfekt.Application.Oberflaeche;
using FraktionPerfekt.Application.Sicherheit;
using FraktionPerfekt.Domain.Personen;

using Webkern.Sprache;

namespace FraktionPerfekt.Web.Components.Layout;

/// <summary>Ein Punkt des Hauptmenüs; <see cref="Recht"/> nach aktiver Rolle, <see cref="Geplant"/> = noch nicht umgesetzt.</summary>
public sealed record Navigationspunkt(string Gruppe, string Titel, string Ziel, Func<Rolle?, Freigabe>? Recht = null, string? Geplant = null, int? Nummer = null);

/// <summary>
/// Hauptmenü (eine Quelle für <see cref="MainLayout"/> und die Befehlssuche aus webkern, <see cref="FraktionPerfektBefehle"/>). Jeder Punkt
/// hat eine feste Nummer für Alt+Nummer (Alt halten, Ziffern tippen, loslassen) – fest vergeben, nicht aus der Reihenfolge errechnet:
/// 1–10 die häufigsten (Übersicht, Sitzungen), 11–19 weitere Übersicht, 21–29 Fraktion, 31–39 Politik, 41–49 Wissen, 51–59 Kampagnen,
/// 61–69 Finanzen, 71–79 Persönlich, 91–99 Verwaltung, 101–119 Formulare. Nummern nie umnummerieren, nur neue vergeben. Gruppe, Titel und Sperrgründe sind deutsch (Schlüssel der
/// Sprachpakete) und werden über <c>T[…]</c> angezeigt.
/// </summary>
public static class Hauptmenue
{
    public static IReadOnlyList<Navigationspunkt> Punkte { get; } =
    [
        new(Texte.N("Übersicht"), Texte.N("Heute"), "", Nummer: 1),
        new(Texte.N("Übersicht"), Texte.N("Kalender"), "kalender", Nummer: 2),
        new(Texte.N("Übersicht"), Texte.N("Hilfe"), "hilfe", Nummer: 3),
        new(Texte.N("Übersicht"), Texte.N("Aufgaben"), "aufgaben", r => r is Rolle.Helferin ? Freigabe.Nein(Texte.N("Das Kampagnenteam sieht nur die Kampagnen.")) : Freigabe.Ja, Nummer: 4),
        new(Texte.N("Sitzungen"), Texte.N("Abwesenheit melden"), "abwesenheit", Rechte.AbwesenheitMelden, Nummer: 5),
        new(Texte.N("Sitzungen"), Texte.N("Offene Vertretungen"), "vertretungen", r => r is Rolle.Helferin ? Freigabe.Nein(Texte.N("Nur für Mitglieder, sachkundige Bürger:innen, Vorstand und Administration.")) : Freigabe.Ja, Nummer: 6),
        new(Texte.N("Sitzungen"), Texte.N("Anträge"), "antraege", r => r is Rolle.Helferin ? Freigabe.Nein(Texte.N("Das Kampagnenteam sieht nur die Kampagnen.")) : Freigabe.Ja, Nummer: 7),
        new(Texte.N("Sitzungen"), Texte.N("Abstimmungen und Umfragen"), "abstimmungen", r => r is Rolle.Helferin ? Freigabe.Nein(Texte.N("Das Kampagnenteam sieht nur die Kampagnen.")) : Freigabe.Ja, Nummer: 8),
        new(Texte.N("Sitzungen"), Texte.N("Wahlen und Ämter"), "wahlen", r => r is Rolle.Helferin ? Freigabe.Nein(Texte.N("Das Kampagnenteam sieht nur die Kampagnen.")) : Freigabe.Ja, Nummer: 9),
        new(Texte.N("Sitzungen"), Texte.N("Sitzungen und Protokolle"), "sitzungen", r => r is Rolle.Helferin ? Freigabe.Nein(Texte.N("Das Kampagnenteam sieht nur die Kampagnen.")) : Freigabe.Ja, Nummer: 10),
        new(Texte.N("Fraktion"), Texte.N("Gremien und Mandate"), "gremien", r => r is Rolle.Helferin ? Freigabe.Nein(Texte.N("Das Kampagnenteam sieht nur Kampagnen und öffentliche Termine.")) : Freigabe.Ja, Nummer: 21),
        new(Texte.N("Fraktion"), Texte.N("Personen"), "personen", r => r is Rolle.Helferin ? Freigabe.Nein(Texte.N("Das Kampagnenteam sieht nur Kampagnen und öffentliche Termine.")) : Freigabe.Ja, Nummer: 22),
        new(Texte.N("Fraktion"), Texte.N("Räume und Ressourcen"), "ressourcen", Nummer: 23),
        new(Texte.N("Fraktion"), Texte.N("Rundschreiben"), "rundschreiben", Application.Postausgang.RundschreibenDienst.Recht, Nummer: 24),
        new(Texte.N("Fraktion"), Texte.N("Terminbesetzung"), "besetzung", r => r is Rolle.Helferin ? Freigabe.Nein(Texte.N("Das Kampagnenteam sieht nur die Kampagnen.")) : Freigabe.Ja, Nummer: 25),
        new(Texte.N("Fraktion"), Texte.N("SmartStatistics"), "statistik", r => r is Rolle.Helferin ? Freigabe.Nein(Texte.N("Das Kampagnenteam sieht nur die Kampagnen.")) : Freigabe.Ja, Nummer: 26),
        new(Texte.N("Politik"), Texte.N("Anfragen an die Verwaltung"), "anfragen", r => r is Rolle.Helferin ? Freigabe.Nein(Texte.N("Das Kampagnenteam sieht nur die Kampagnen.")) : Freigabe.Ja, Nummer: 31),
        new(Texte.N("Politik"), Texte.N("Beschlusslage"), "beschluesse", r => r is Rolle.Helferin ? Freigabe.Nein(Texte.N("Das Kampagnenteam sieht nur die Kampagnen.")) : Freigabe.Ja, Nummer: 32),
        new(Texte.N("Politik"), Texte.N("Bürgeranliegen"), "anliegen", r => r is Rolle.Helferin ? Freigabe.Nein(Texte.N("Das Kampagnenteam sieht nur die Kampagnen.")) : Freigabe.Ja, Nummer: 33),
        new(Texte.N("Politik"), Texte.N("Pressearbeit"), "presse", r => r is Rolle.Helferin ? Freigabe.Nein(Texte.N("Das Kampagnenteam sieht nur die Kampagnen.")) : Freigabe.Ja, Nummer: 34),
        new(Texte.N("Politik"), Texte.N("Kontakte"), "kontakte", r => r is Rolle.Helferin ? Freigabe.Nein(Texte.N("Das Kampagnenteam sieht nur die Kampagnen.")) : Freigabe.Ja, Nummer: 35),
        new(Texte.N("Wissen"), Texte.N("Wiki"), "wiki", Nummer: 41),
        new(Texte.N("Wissen"), Texte.N("Dateien"), "dateien", Nummer: 42),
        new(Texte.N("Kampagnen"), Texte.N("Kampagnen"), "kampagnen", Nummer: 51),
        new(Texte.N("Finanzen"), Texte.N("Kasse und Budget"), "finanzen", Rechte.FinanzenEinsehen, Nummer: 61),
        new(Texte.N("Finanzen"), Texte.N("Meine Auslagen"), "auslagen", Nummer: 62),
        new(Texte.N("Persönlich"), Texte.N("Kalender-Abo und Push"), "kalender-abo", Nummer: 71),
        new(Texte.N("Verwaltung"), Texte.N("Postausgang"), "postausgang", Rechte.VerwaltungEinsehen, Nummer: 91),
        new(Texte.N("Verwaltung"), Texte.N("Protokoll"), "protokoll", Rechte.VerwaltungEinsehen, Nummer: 92),
        new(Texte.N("Verwaltung"), Texte.N("Betrieb und Sicherung"), "betrieb", Rechte.BetriebSteuern, Nummer: 93),
        new(Texte.N("Verwaltung"), Texte.N("Dokumentation"), "dokumentation", Rechte.DokumentationKommentieren, Nummer: 94),
    ];
}

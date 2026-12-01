using FraktionPerfekt.Application.Oberflaeche;
using FraktionPerfekt.Application.Sicherheit;
using FraktionPerfekt.Domain.Personen;

namespace FraktionPerfekt.Web.Components.Layout;

/// <summary>Ein Punkt des Hauptmenüs; <see cref="Recht"/> nach aktiver Rolle, <see cref="Geplant"/> = noch nicht umgesetzt.</summary>
public sealed record Navigationspunkt(string Gruppe, string Titel, string Ziel, Func<Rolle?, Freigabe>? Recht = null, string? Geplant = null, int? Nummer = null);

/// <summary>
/// Hauptmenü (eine Quelle für <see cref="MainLayout"/> und die Befehlssuche aus webkern, <see cref="FraktionPerfektBefehle"/>). Jeder Punkt
/// hat eine feste Nummer für Alt+Nummer (Alt halten, Ziffern tippen, loslassen) – fest vergeben, nicht aus der Reihenfolge errechnet:
/// 1–10 die häufigsten (Übersicht, Sitzungen), 11–19 weitere Übersicht, 21–29 Fraktion, 31–39 Politik, 41–49 Wissen, 51–59 Kampagnen,
/// 61–69 Finanzen, 71–79 Persönlich, 91–99 Verwaltung, 101–119 Formulare. Nummern nie umnummerieren, nur neue vergeben.
/// </summary>
public static class Hauptmenue
{
    public static IReadOnlyList<Navigationspunkt> Punkte { get; } =
    [
        new("Übersicht", "Heute", "", Nummer: 1),
        new("Übersicht", "Kalender", "kalender", Nummer: 2),
        new("Übersicht", "Hilfe", "hilfe", Nummer: 3),
        new("Übersicht", "Aufgaben", "aufgaben", r => r is Rolle.Helferin ? Freigabe.Nein("Das Kampagnenteam sieht nur die Kampagnen.") : Freigabe.Ja, Nummer: 4),
        new("Sitzungen", "Abwesenheit melden", "abwesenheit", Rechte.AbwesenheitMelden, Nummer: 5),
        new("Sitzungen", "Offene Vertretungen", "vertretungen", r => r is Rolle.Helferin ? Freigabe.Nein("Nur für Mitglieder, sachkundige Bürger:innen, Vorstand und Administration.") : Freigabe.Ja, Nummer: 6),
        new("Sitzungen", "Anträge", "antraege", r => r is Rolle.Helferin ? Freigabe.Nein("Das Kampagnenteam sieht nur die Kampagnen.") : Freigabe.Ja, Nummer: 7),
        new("Sitzungen", "Abstimmungen und Umfragen", "abstimmungen", r => r is Rolle.Helferin ? Freigabe.Nein("Das Kampagnenteam sieht nur die Kampagnen.") : Freigabe.Ja, Nummer: 8),
        new("Sitzungen", "Wahlen und Ämter", "wahlen", r => r is Rolle.Helferin ? Freigabe.Nein("Das Kampagnenteam sieht nur die Kampagnen.") : Freigabe.Ja, Nummer: 9),
        new("Sitzungen", "Sitzungen und Protokolle", "sitzungen", r => r is Rolle.Helferin ? Freigabe.Nein("Das Kampagnenteam sieht nur die Kampagnen.") : Freigabe.Ja, Nummer: 10),
        new("Fraktion", "Gremien und Mandate", "gremien", r => r is Rolle.Helferin ? Freigabe.Nein("Das Kampagnenteam sieht nur Kampagnen und öffentliche Termine.") : Freigabe.Ja, Nummer: 21),
        new("Fraktion", "Personen", "personen", r => r is Rolle.Helferin ? Freigabe.Nein("Das Kampagnenteam sieht nur Kampagnen und öffentliche Termine.") : Freigabe.Ja, Nummer: 22),
        new("Fraktion", "Räume und Ressourcen", "ressourcen", Nummer: 23),
        new("Fraktion", "Rundschreiben", "rundschreiben", Application.Postausgang.RundschreibenDienst.Recht, Nummer: 24),
        new("Fraktion", "Terminbesetzung", "besetzung", r => r is Rolle.Helferin ? Freigabe.Nein("Das Kampagnenteam sieht nur die Kampagnen.") : Freigabe.Ja, Nummer: 25),
        new("Fraktion", "SmartStatistics", "statistik", r => r is Rolle.Helferin ? Freigabe.Nein("Das Kampagnenteam sieht nur die Kampagnen.") : Freigabe.Ja, Nummer: 26),
        new("Politik", "Anfragen an die Verwaltung", "anfragen", r => r is Rolle.Helferin ? Freigabe.Nein("Das Kampagnenteam sieht nur die Kampagnen.") : Freigabe.Ja, Nummer: 31),
        new("Politik", "Beschlusslage", "beschluesse", r => r is Rolle.Helferin ? Freigabe.Nein("Das Kampagnenteam sieht nur die Kampagnen.") : Freigabe.Ja, Nummer: 32),
        new("Politik", "Bürgeranliegen", "anliegen", r => r is Rolle.Helferin ? Freigabe.Nein("Das Kampagnenteam sieht nur die Kampagnen.") : Freigabe.Ja, Nummer: 33),
        new("Politik", "Pressearbeit", "presse", r => r is Rolle.Helferin ? Freigabe.Nein("Das Kampagnenteam sieht nur die Kampagnen.") : Freigabe.Ja, Nummer: 34),
        new("Politik", "Kontakte", "kontakte", r => r is Rolle.Helferin ? Freigabe.Nein("Das Kampagnenteam sieht nur die Kampagnen.") : Freigabe.Ja, Nummer: 35),
        new("Wissen", "Wiki", "wiki", Nummer: 41),
        new("Wissen", "Dateien", "dateien", Nummer: 42),
        new("Kampagnen", "Kampagnen", "kampagnen", Nummer: 51),
        new("Finanzen", "Kasse und Budget", "finanzen", Rechte.FinanzenEinsehen, Nummer: 61),
        new("Finanzen", "Meine Auslagen", "auslagen", Nummer: 62),
        new("Persönlich", "Kalender-Abo und Push", "kalender-abo", Nummer: 71),
        new("Verwaltung", "Postausgang", "postausgang", Rechte.VerwaltungEinsehen, Nummer: 91),
        new("Verwaltung", "Protokoll", "protokoll", Rechte.VerwaltungEinsehen, Nummer: 92),
        new("Verwaltung", "Betrieb und Sicherung", "betrieb", Rechte.BetriebSteuern, Nummer: 93),
        new("Verwaltung", "Dokumentation", "dokumentation", Rechte.DokumentationKommentieren, Nummer: 94),
    ];
}

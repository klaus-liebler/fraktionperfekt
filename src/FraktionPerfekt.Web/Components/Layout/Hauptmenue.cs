using FraktionPerfekt.Application.Oberflaeche;
using FraktionPerfekt.Application.Sicherheit;
using FraktionPerfekt.Domain.Personen;

namespace FraktionPerfekt.Web.Components.Layout;

/// <summary>Ein Punkt des Hauptmenüs; <see cref="Recht"/> nach aktiver Rolle, <see cref="Geplant"/> = noch nicht umgesetzt.</summary>
public sealed record Navigationspunkt(string Gruppe, string Titel, string Ziel, Func<Rolle?, Freigabe>? Recht = null, string? Geplant = null);

/// <summary>
/// Hauptmenü (eine Quelle für <see cref="MainLayout"/> und die Befehlssuche aus webkern): Die ersten zehn Punkte in Menü-Reihenfolge
/// bekommen Alt+1 … Alt+9, Alt+0 (<see cref="FraktionPerfektBefehle"/>).
/// </summary>
public static class Hauptmenue
{
    public static IReadOnlyList<Navigationspunkt> Punkte { get; } =
    [
        new("Übersicht", "Heute", ""),
        new("Übersicht", "Kalender", "kalender"),
        new("Übersicht", "Hilfe", "hilfe"),
        new("Übersicht", "Aufgaben", "aufgaben", r => r is Rolle.Helferin ? Freigabe.Nein("Das Kampagnenteam sieht nur die Kampagnen.") : Freigabe.Ja),
        new("Sitzungen", "Abwesenheit melden", "abwesenheit", Rechte.AbwesenheitMelden),
        new("Sitzungen", "Offene Vertretungen", "vertretungen", r => r is Rolle.Helferin ? Freigabe.Nein("Nur für Mitglieder, sachkundige Bürger:innen, Vorstand und Administration.") : Freigabe.Ja),
        new("Sitzungen", "Anträge", "antraege", r => r is Rolle.Helferin ? Freigabe.Nein("Das Kampagnenteam sieht nur die Kampagnen.") : Freigabe.Ja),
        new("Sitzungen", "Abstimmungen und Umfragen", "abstimmungen", r => r is Rolle.Helferin ? Freigabe.Nein("Das Kampagnenteam sieht nur die Kampagnen.") : Freigabe.Ja),
        new("Sitzungen", "Wahlen und Ämter", "wahlen", r => r is Rolle.Helferin ? Freigabe.Nein("Das Kampagnenteam sieht nur die Kampagnen.") : Freigabe.Ja),
        new("Sitzungen", "Sitzungen und Protokolle", "sitzungen", r => r is Rolle.Helferin ? Freigabe.Nein("Das Kampagnenteam sieht nur die Kampagnen.") : Freigabe.Ja),
        new("Fraktion", "Gremien und Mandate", "gremien", r => r is Rolle.Helferin ? Freigabe.Nein("Das Kampagnenteam sieht nur Kampagnen und öffentliche Termine.") : Freigabe.Ja),
        new("Fraktion", "Personen", "personen", r => r is Rolle.Helferin ? Freigabe.Nein("Das Kampagnenteam sieht nur Kampagnen und öffentliche Termine.") : Freigabe.Ja),
        new("Fraktion", "Räume und Ressourcen", "ressourcen"),
        new("Fraktion", "Rundschreiben", "rundschreiben", Application.Postausgang.RundschreibenDienst.Recht),
        new("Fraktion", "Terminbesetzung", "besetzung", r => r is Rolle.Helferin ? Freigabe.Nein("Das Kampagnenteam sieht nur die Kampagnen.") : Freigabe.Ja),
        new("Fraktion", "SmartStatistics", "statistik", r => r is Rolle.Helferin ? Freigabe.Nein("Das Kampagnenteam sieht nur die Kampagnen.") : Freigabe.Ja),
        new("Politik", "Anfragen an die Verwaltung", "anfragen", r => r is Rolle.Helferin ? Freigabe.Nein("Das Kampagnenteam sieht nur die Kampagnen.") : Freigabe.Ja),
        new("Politik", "Beschlusslage", "beschluesse", r => r is Rolle.Helferin ? Freigabe.Nein("Das Kampagnenteam sieht nur die Kampagnen.") : Freigabe.Ja),
        new("Politik", "Bürgeranliegen", "anliegen", r => r is Rolle.Helferin ? Freigabe.Nein("Das Kampagnenteam sieht nur die Kampagnen.") : Freigabe.Ja),
        new("Politik", "Pressearbeit", "presse", r => r is Rolle.Helferin ? Freigabe.Nein("Das Kampagnenteam sieht nur die Kampagnen.") : Freigabe.Ja),
        new("Politik", "Kontakte", "kontakte", r => r is Rolle.Helferin ? Freigabe.Nein("Das Kampagnenteam sieht nur die Kampagnen.") : Freigabe.Ja),
        new("Wissen", "Wiki", "wiki"),
        new("Wissen", "Dateien", "dateien"),
        new("Kampagnen", "Kampagnen", "kampagnen"),
        new("Finanzen", "Kasse und Budget", "finanzen", Rechte.FinanzenEinsehen),
        new("Finanzen", "Meine Auslagen", "auslagen"),
        new("Persönlich", "Kalender-Abo und Push", "kalender-abo"),
        new("Verwaltung", "Postausgang", "postausgang", Rechte.VerwaltungEinsehen),
        new("Verwaltung", "Protokoll", "protokoll", Rechte.VerwaltungEinsehen),
        new("Verwaltung", "Betrieb und Sicherung", "betrieb", Rechte.BetriebSteuern),
        new("Verwaltung", "Dokumentation", "dokumentation", Rechte.DokumentationKommentieren),
    ];
}

using System.Security.Claims;

using FraktionPerfekt.Adapters.Mocks;
using FraktionPerfekt.Application.Sicherheit;
using FraktionPerfekt.Application.Suche;
using FraktionPerfekt.Domain.Personen;
using FraktionPerfekt.Web.Components;
using FraktionPerfekt.Web.Components.Layout;
using FraktionPerfekt.Web.Suche;

using Microsoft.Extensions.DependencyInjection;

using Webkern.Oberflaeche;
using Webkern.Oberflaeche.Befehle;
using Webkern.Oberflaeche.Suche;

namespace FraktionPerfekt.Web.Tests;

/// <summary>Befehlssuche und Tastaturbefehle (webkern): Gruppe „Befehle“ der Alles-Suche, Alt-Kürzel, Rechte nach aktiver Rolle.</summary>
public sealed class BefehleTests
{
    private static readonly Befehlsregister Register = Befehlsregister.Erstellen(FraktionPerfektBefehle.Registrieren);

    private static ClaimsPrincipal Als(Rolle rolle) => MockAnmeldung.Anmelden(new Benutzer("test", "Test Person", rolle, [rolle]), "Test");

    private static BefehlsSuche Suche()
        => new ServiceCollection().AddAuthorizationCore().AddLogging().AddBefehle(FraktionPerfektBefehle.Registrieren)
            .BuildServiceProvider().CreateScope().ServiceProvider.GetRequiredService<BefehlsSuche>();

    private static async Task<IReadOnlyList<Befehlstreffer>> Finden(string eingabe, Rolle rolle)
        => await Suche().SuchenAsync(eingabe, Als(rolle), 5, TestContext.Current.CancellationToken);

    [Fact]
    public void Jede_Seite_hat_einen_Befehl_oder_ist_ausgenommen()
    {
        Routenabdeckung.Fehlende(Register, typeof(App).Assembly, Webkern.Sicherheit.AnmeldeOberflaeche.Seiten).ShouldBeEmpty();
        Routenabdeckung.VerwaisteAusnahmen(Register, typeof(App).Assembly, Webkern.Sicherheit.AnmeldeOberflaeche.Seiten).ShouldBeEmpty();
    }

    [Fact]
    public void Jede_Ansicht_und_jedes_Formular_hat_eine_feste_Nummer()
    {
        Routenabdeckung.OhneNummer(Register, typeof(App).Assembly, Webkern.Sicherheit.AnmeldeOberflaeche.Seiten).ShouldBeEmpty();
        Register.Befehle.Where(b => b.Ziel is not null).ShouldAllBe(b => b.Nummer != null);
        Funktionskatalog.Funktionen.Where(f => f.Ziel != "hilfe").ShouldAllBe(f => FraktionPerfektBefehle.Formularnummern.ContainsKey(f.Titel));
    }

    [Fact]
    public void Nummern_1_bis_10_wie_bisher_die_ersten_zehn_Menuepunkte()
    {
        var ersteZehn = Hauptmenue.Punkte.Where(p => p.Geplant is null).Take(10).Select(p => p.Ziel).ToList();

        Enumerable.Range(1, 10).Select(n => Register.MitNummer(n)?.Ziel).ShouldBe(ersteZehn);
        Register.Tooltip("kalender").ShouldBe("Kalender öffnen (Alt+2)");
        Register.Tooltip("wiki").ShouldBe("Wiki öffnen (Alt+41: Alt halten, 4 und 1 tippen)");
        Register.MitNummer(116)!.Ziel.ShouldBe("handy/plakat");
        Register.Suchfeld!.Selektor.ShouldBe(".fp-kopfsuche input[name=q]");
    }

    [Fact]
    public async Task Funktionen_nur_mit_Recht_der_aktiven_Rolle()
    {
        (await Finden("sitzung einladen", Rolle.Vorstand)).ShouldContain(t => t.Befehl.Titel == "Fraktionssitzung einladen");
        (await Finden("sitzung einladen", Rolle.Mitglied)).ShouldNotContain(t => t.Befehl.Titel == "Fraktionssitzung einladen");
        (await Finden("urlaub", Rolle.Mitglied)).First().Befehl.Titel.ShouldBe("Abwesenheit melden");
        (await Finden("urlaub", Rolle.Helferin)).ShouldNotContain(t => t.Befehl.Titel == "Abwesenheit melden");   // Kampagnenteam hat keine Gremiensitze
        (await Finden("abstimmung", Rolle.Helferin)).ShouldNotContain(t => t.Befehl.Titel == "Abstimmung starten");
        (await Finden("zugaenge", Rolle.Mitglied)).ShouldBeEmpty();
        (await Finden("zugaenge", Rolle.Administration)).First().Befehl.Ziel.ShouldBe("verwaltung/zugaenge");
    }

    [Theory]
    [InlineData("kalnder", "kalender")]
    [InlineData("beschlusse", "beschluesse")]
    [InlineData("buergeranliegen", "anliegen")]
    [InlineData("kasse", "finanzen")]
    public async Task Ansichten_unscharf(string eingabe, string ziel)
        => (await Finden(eingabe, Rolle.Vorstand)).First().Befehl.Ziel.ShouldBe(ziel);

    [Fact]
    public void Vorschlag_aus_Befehl_mit_Gruppe_Befehle_Bereich_und_Kuerzel()
    {
        var befehl = Register.FuerZiel("kalender")!;
        var v = SucheEndpunkte.Vorschlag.AusBefehl(new Befehlstreffer(befehl, 100));

        v.ShouldBe(new SucheEndpunkte.Vorschlag("Befehle", "Kalender", "Übersicht · Alt+2", "kalender", null));
        SucheEndpunkte.Vorschlag.AusBefehl(new Befehlstreffer(Register.FuerZiel("wiki")!, 90)).Text.ShouldBe("Wissen · Alt+41");
        SucheEndpunkte.Vorschlag.AusBefehl(new Befehlstreffer(Register.Befehle.Single(b => b.Aktion is not null), 50)).Aktion.ShouldBe("webkern:kuerzel");
    }
}

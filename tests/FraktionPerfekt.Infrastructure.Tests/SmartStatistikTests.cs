using FraktionPerfekt.Application.Statistik;
using FraktionPerfekt.Domain.Personen;
using FraktionPerfekt.Domain.Statistik;
using Microsoft.Extensions.DependencyInjection;

namespace FraktionPerfekt.Infrastructure.Tests;

/// <summary>SmartStatistics (aus SchulPerfekt): Katalog nach Rolle, Ausführung mit Demodaten, Probelauf, gespeicherte Statistiken, KI-Beschreibung.</summary>
public sealed class SmartStatistikTests
{
    private static Statistikbeschreibung B(string kennzahl, params string[] dims)
        => new(kennzahl, dims, new Dictionary<string, IReadOnlyList<string>>(), new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31));

    [Fact]
    public async Task Rechte_Ausfuehrung_Probelauf_und_Speichern()
    {
        await using var u = await TestUmgebung.ErzeugenAsync(mitDemodaten: true);
        SmartStatistikDienst S(IServiceProvider d) => d.GetRequiredService<SmartStatistikDienst>();

        await u.AnmeldenAsync("lkuehlert");
        (await u.InAsync(d => S(d).KatalogAsync())).Select(k => k.Schluessel).ShouldBe(["termine", "sitzungsstunden"]);
        var abgelehnt = await u.InAsync(d => S(d).AusfuehrenAsync(B("rueckmeldungen", "gremium")));
        abgelehnt.Fehler.Single().ShouldContain("Leserecht");
        var termine = await u.InAsync(d => S(d).AusfuehrenAsync(B("termine", "terminart")));
        termine.Gueltig.ShouldBeTrue();
        termine.Ergebnis!.Gesamt!.Value.ShouldBeGreaterThan(0);
        var jeGremium = await u.InAsync(d => S(d).AusfuehrenAsync(B("termine", "gremium")));
        jeGremium.Ergebnis!.Zellen.ShouldAllBe(z => z.Schluessel[0].Length > 0);   // Name aus den Versionen des Gremiums
        jeGremium.Ergebnis.Zellen.Select(z => z.Schluessel[0]).ShouldContain("Rat der Stadt Greven");
        (await u.InAsync(d => S(d).ProbelaufAsync(B("rueckmeldungen", "rueckmeldung")))).Ergebnis!.Zellen.Count.ShouldBe(3);

        await u.AnmeldenAsync("jwilp", Rolle.Vorstand);
        var rueck = await u.InAsync(d => S(d).AusfuehrenAsync(B("rueckmeldungen", "rueckmeldung")));
        rueck.Gueltig.ShouldBeTrue();
        rueck.Ergebnis!.Zellen.ShouldAllBe(z => z.Unterdrueckt || z.Personen >= rueck.Mindestzellgroesse);
        var id = await u.InAsync(d => S(d).SpeichernAsync("Termine je Art", B("termine", "terminart"), geteilt: false));

        await u.AnmeldenAsync("lkuehlert");
        (await u.InAsync(d => S(d).StatistikenAsync())).ShouldBeEmpty();   // nicht geteilt
        await Should.ThrowAsync<InvalidOperationException>(() => u.InAsync(d => S(d).BeschreibungAsync(id)));
    }

    [Fact]
    public void Beschreibung_einer_KI_wird_gelesen()
    {
        var b = SmartStatistikDienst.AusJson("""{"kennzahl":"termine","dimensionen":["monat"],"filter":{"terminart":"Ausschusssitzung"},"von":"2026-01-01","bis":"2026-06-30","darstellung":"Balken"}""");
        (b.Kennzahl, b.Filter["terminart"].Single(), b.Darstellung).ShouldBe(("termine", "Ausschusssitzung", "Balken"));
        Smartkatalog.AlsJson(Smartkatalog.Kennzahlen).ShouldContain("rueckmeldungen");
    }
}

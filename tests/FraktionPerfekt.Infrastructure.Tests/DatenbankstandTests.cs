using FraktionPerfekt.Infrastructure.Anmeldung;
using FraktionPerfekt.Infrastructure.Datenbank;
using FraktionPerfekt.Tests.Gemeinsam;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace FraktionPerfekt.Infrastructure.Tests;

/// <summary>Vorabprüfung beim Ausrollen: aktuell, neue Migrationen, fremde Migrationen (z. B. neu erzeugte „Initial“), fehlende Datenbank.</summary>
public sealed class DatenbankstandTests
{
    [Fact]
    public async Task Erkennt_aktuell_migrierbar_fremd_und_neu_ohne_Datenbank_anzulegen()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var u = await TestUmgebung.ErzeugenAsync();
        async Task<Datenbankzustand> Stand() => await u.InAsync(d => Datenbankstand.PruefenAsync("standard", d.GetRequiredService<FraktionDbContext>()));
        async Task Sql(string befehl)
        {
            await using var v = new NpgsqlConnection(new NpgsqlConnectionStringBuilder(u.Verbindung) { Pooling = false }.ConnectionString);
            await v.OpenAsync(ct);
            await using var cmd = new NpgsqlCommand(befehl, v);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        var aktuell = await Stand();
        aktuell.Stand.ShouldBe(Standart.Aktuell);
        Datenbankstand.Exitcode([aktuell]).ShouldBe(0);

        aktuell.Eingespielt.ShouldBeGreaterThan(0);

        await Sql("""INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion") VALUES ('29991231000000_Zukunft', '11.0.0')""");
        var fremd = await Stand();
        fremd.Stand.ShouldBe(Standart.Fremd);
        fremd.Unbekannt.ShouldBe(["29991231000000_Zukunft"]);
        Datenbankstand.Exitcode([fremd]).ShouldBe(3);

        // Tabellen ohne Migrationsverlauf (z. B. von Hand angelegt): ein Start würde scheitern → ebenfalls fremd
        await Sql("DELETE FROM \"__EFMigrationsHistory\"");
        (await Stand()).Stand.ShouldBe(Standart.Fremd);

        var fehlt = Wegwerfdatenbanken.Mit(Wegwerfdatenbanken.Name("fp_fehlt"));
        await using (var leer = new FraktionDbContext(new DbContextOptionsBuilder<FraktionDbContext>().UseNpgsql(fehlt).MitAnmeldeSchema().Options))
        {
            (await Datenbankstand.PruefenAsync("x", leer, ct)).Stand.ShouldBe(Standart.Neu);
        }

        (await Datenbankverwaltung.VorhandenAsync(new NpgsqlConnectionStringBuilder(fehlt), ct)).ShouldBeFalse(); // die Prüfung legt nichts an
    }
}

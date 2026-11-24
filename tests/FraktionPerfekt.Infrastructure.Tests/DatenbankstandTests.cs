using FraktionPerfekt.Infrastructure.Datenbank;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FraktionPerfekt.Infrastructure.Tests;

/// <summary>Vorabprüfung beim Ausrollen: aktuell, neue Migrationen, fremde Migrationen (z. B. neu erzeugte „Initial“), fehlende Datei.</summary>
public sealed class DatenbankstandTests
{
    [Fact]
    public async Task Erkennt_aktuell_migrierbar_fremd_und_neu_ohne_Datei_anzulegen()
    {
        await using var u = await TestUmgebung.ErzeugenAsync();
        async Task<Datenbankzustand> Stand() => await u.InAsync(d => Datenbankstand.PruefenAsync("standard", d.GetRequiredService<FraktionDbContext>()));
        void Sql(string befehl)
        {
            using var v = new SqliteConnection($"Data Source={u.Datenbankdatei};Pooling=False");
            v.Open();
            using var cmd = v.CreateCommand();
            cmd.CommandText = befehl;
            cmd.ExecuteNonQuery();
        }

        var aktuell = await Stand();
        aktuell.Stand.ShouldBe(Standart.Aktuell);
        Datenbankstand.Exitcode([aktuell]).ShouldBe(0);

        Sql("DELETE FROM __EFMigrationsHistory WHERE MigrationId = (SELECT max(MigrationId) FROM __EFMigrationsHistory)");
        var migrierbar = await Stand();
        migrierbar.Stand.ShouldBe(Standart.Migrierbar);
        migrierbar.Offen.Count.ShouldBe(1);
        Datenbankstand.Exitcode([migrierbar]).ShouldBe(0);

        Sql("INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion) VALUES ('29991231000000_Zukunft', '11.0.0')");
        var fremd = await Stand();
        fremd.Stand.ShouldBe(Standart.Fremd);
        fremd.Unbekannt.ShouldBe(["29991231000000_Zukunft"]);
        Datenbankstand.Exitcode([fremd]).ShouldBe(3);

        var fehlt = Path.Combine(Path.GetTempPath(), $"fp-fehlt-{Guid.NewGuid():N}.db");
        await using (var leer = new FraktionDbContext(new Microsoft.EntityFrameworkCore.DbContextOptionsBuilder<FraktionDbContext>()
                         .UseSqlite($"Data Source={fehlt}").Konfigurieren(false).Options))
        {
            (await Datenbankstand.PruefenAsync("x", leer, TestContext.Current.CancellationToken)).Stand.ShouldBe(Standart.Neu);
        }

        File.Exists(fehlt).ShouldBeFalse(); // die Prüfung legt keine Datei an
    }
}

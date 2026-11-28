using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;
using FraktionPerfekt.Infrastructure.Anmeldung;

namespace FraktionPerfekt.Infrastructure.Datenbank;

public static class DatenbankInitialisierung
{
    /// <summary>Spielt je Mandant die Migrationen ein; PostgreSQL legt eine fehlende Datenbank dabei an.</summary>
    public static async Task InitialisierenAsync(IServiceProvider dienste, CancellationToken abbruch = default)
    {
        // Jede Mandanten-Datenbank migrieren (Datenbank-Regel 6: je Mandant eine eigene Datenbank)
        foreach (var mandant in dienste.GetRequiredService<IReadOnlyList<Application.Gemeinsam.MandantOptionen>>())
        {
            await using var scope = dienste.CreateAsyncScope();
            scope.ServiceProvider.GetRequiredService<Application.Gemeinsam.MandantAuswahl>().Festlegen(mandant);
            var db = scope.ServiceProvider.GetRequiredService<FraktionDbContext>();
            var log = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatenbankInitialisierung));
            var neu = !(await db.Database.GetAppliedMigrationsAsync(abbruch)).Any();
            await db.Database.MigrateAsync(abbruch);
            log.LogInformation("Datenbank {Datenbank} (Mandant {Mandant}) bereit{Neu}", new NpgsqlConnectionStringBuilder(db.Database.GetConnectionString()).Database,
                mandant.Kennung, neu ? ", neu angelegt" : "");
        }
    }
}

/// <summary>Nur für "dotnet ef migrations add ..." zur Entwicklungszeit.</summary>
internal sealed class DesignZeitFabrik : Microsoft.EntityFrameworkCore.Design.IDesignTimeDbContextFactory<FraktionDbContext>
{
    public FraktionDbContext CreateDbContext(string[] args)
        => new(new DbContextOptionsBuilder<FraktionDbContext>().UseNpgsql(Registrierung.Entwicklungsverbindung).Konfigurieren(false).MitAnmeldeSchema().Options);
}

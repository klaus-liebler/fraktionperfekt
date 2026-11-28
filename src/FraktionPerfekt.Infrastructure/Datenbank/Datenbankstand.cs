using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace FraktionPerfekt.Infrastructure.Datenbank;

/// <summary>Was ein Start dieser Version mit einer Mandanten-Datenbank tun würde.</summary>
public enum Standart
{
    /// <summary>Datenbank fehlt oder ist leer: wird beim Start angelegt und vollständig migriert.</summary>
    Neu,

    /// <summary>Alle Migrationen dieser Version sind eingespielt.</summary>
    Aktuell,

    /// <summary>Es gibt neue Migrationen, die der Start einspielt (Datenbank wird verändert – Sicherung vorher!).</summary>
    Migrierbar,

    /// <summary>
    /// Die Datenbank kennt Migrationen, die diese Version nicht hat: ältere Version oder neu erzeugte Migration „Initial“
    /// (docs/deploy.md: wird nie neu erzeugt). Ein Start wäre gefährlich – abbrechen.
    /// </summary>
    Fremd,

    /// <summary>Server nicht erreichbar oder Anmeldung abgelehnt.</summary>
    NichtLesbar,
}

/// <param name="Mandant">Kennung des Mandanten.</param>
public sealed record Datenbankzustand(string Mandant, string Datenbank, Standart Stand, int Eingespielt, IReadOnlyList<string> Offen,
    IReadOnlyList<string> Unbekannt, string Hinweis);

/// <summary>
/// Vorabprüfung beim Ausrollen (ausrollen.sh, <c>FraktionPerfekt.Web --datenbankstand</c>): Was würde die NEUE Version mit den
/// vorhandenen Datenbanken tun? Liest nur (legt keine Datenbank an).
/// </summary>
public static class Datenbankstand
{
    /// <summary>
    /// Exitcodes nach dem Vertrag des Deploy-Kits (deploy/server/README.md): 0 = startbereit (auch neu oder mit Migrationen),
    /// 4 = fremde Migrationen (nicht startbar, -DbNeu hilft nicht – Rückweg), 5 = keine Verbindung.
    /// </summary>
    public static int Exitcode(IReadOnlyList<Datenbankzustand> zustaende) =>
        zustaende.Any(z => z.Stand == Standart.NichtLesbar) ? 5
        : zustaende.Any(z => z.Stand == Standart.Fremd) ? 4
        : 0;

    public static async Task<IReadOnlyList<Datenbankzustand>> PruefenAsync(IServiceProvider dienste, CancellationToken abbruch = default)
    {
        var ergebnis = new List<Datenbankzustand>();
        foreach (var mandant in dienste.GetRequiredService<IReadOnlyList<Application.Gemeinsam.MandantOptionen>>())
        {
            await using var scope = dienste.CreateAsyncScope();
            scope.ServiceProvider.GetRequiredService<Application.Gemeinsam.MandantAuswahl>().Festlegen(mandant);
            ergebnis.Add(await PruefenAsync(mandant.Kennung, scope.ServiceProvider.GetRequiredService<FraktionDbContext>(), abbruch));
        }

        return ergebnis;
    }

    private static async Task<long> TabellenAsync(NpgsqlConnectionStringBuilder verbindung, CancellationToken abbruch)
    {
        await using var con = new NpgsqlConnection(new NpgsqlConnectionStringBuilder(verbindung.ConnectionString) { Pooling = false }.ConnectionString);
        await con.OpenAsync(abbruch);
        await using var cmd = new NpgsqlCommand("SELECT count(*) FROM pg_tables WHERE schemaname = 'public' AND tablename <> '__EFMigrationsHistory'", con);
        return (long)(await cmd.ExecuteScalarAsync(abbruch))!;
    }

    public static async Task<Datenbankzustand> PruefenAsync(string mandant, FraktionDbContext db, CancellationToken abbruch = default)
    {
        var bekannt = db.Database.GetMigrations().ToList();
        var verbindung = new NpgsqlConnectionStringBuilder(db.Database.GetConnectionString());
        var name = verbindung.Database ?? "?";
        var neuHinweis = $"fehlt – wird beim Start angelegt ({bekannt.Count} Migrationen)";
        List<string> eingespielt = [];
        try
        {
            if (!await Datenbankverwaltung.VorhandenAsync(verbindung, abbruch))
            {
                return new(mandant, name, Standart.Neu, 0, bekannt, [], neuHinweis);
            }

            await using var con = new NpgsqlConnection(new NpgsqlConnectionStringBuilder(verbindung.ConnectionString) { Pooling = false }.ConnectionString);
            await con.OpenAsync(abbruch);
            await using var cmd = new NpgsqlCommand("SELECT to_regclass('public.\"__EFMigrationsHistory\"') IS NOT NULL", con);
            if (await cmd.ExecuteScalarAsync(abbruch) is true)
            {
                cmd.CommandText = "SELECT \"MigrationId\" FROM \"__EFMigrationsHistory\" ORDER BY \"MigrationId\"";
                await using var leser = await cmd.ExecuteReaderAsync(abbruch);
                while (await leser.ReadAsync(abbruch))
                {
                    eingespielt.Add(leser.GetString(0));
                }
            }
        }
        catch (Exception ex) when (ex is NpgsqlException or TimeoutException)
        {
            return new(mandant, name, Standart.NichtLesbar, 0, [], [], ex.Message);
        }

        if (eingespielt.Count == 0)
        {
            return await TabellenAsync(verbindung, abbruch) == 0
                ? new(mandant, name, Standart.Neu, 0, bekannt, [], neuHinweis.Replace("fehlt", "leer", StringComparison.Ordinal))
                : new(mandant, name, Standart.Fremd, 0, bekannt, [], "Datenbank hat Tabellen, aber keinen Migrationsverlauf – nicht von dieser Anwendung angelegt?");
        }

        var unbekannt = eingespielt.Except(bekannt, StringComparer.Ordinal).ToList();
        var offen = bekannt.Except(eingespielt, StringComparer.Ordinal).ToList();
        if (unbekannt.Count > 0)
        {
            return new(mandant, name, Standart.Fremd, eingespielt.Count, offen, unbekannt,
                $"Datenbank kennt Migrationen, die diese Version nicht hat ({string.Join(", ", unbekannt)}) – ältere Version oder neu erzeugte Initial-Migration?");
        }

        return offen.Count == 0
            ? new(mandant, name, Standart.Aktuell, eingespielt.Count, [], [], $"passt ({eingespielt.Count} Migrationen)")
            : new(mandant, name, Standart.Migrierbar, eingespielt.Count, offen, [], $"{offen.Count} neue Migration(en): {string.Join(", ", offen)}");
    }
}

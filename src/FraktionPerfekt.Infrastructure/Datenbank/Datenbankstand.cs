using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace FraktionPerfekt.Infrastructure.Datenbank;

/// <summary>Was ein Start dieser Version mit einer Mandanten-Datenbank tun würde.</summary>
public enum Standart
{
    /// <summary>Datei fehlt: wird beim Start angelegt und vollständig migriert.</summary>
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

    /// <summary>Datei nicht lesbar (Rechte, Pfad, beschädigt).</summary>
    NichtLesbar,
}

/// <param name="Mandant">Kennung des Mandanten.</param>
public sealed record Datenbankzustand(string Mandant, string Datei, Standart Stand, int Eingespielt, IReadOnlyList<string> Offen,
    IReadOnlyList<string> Unbekannt, string Hinweis);

/// <summary>
/// Vorabprüfung beim Ausrollen (ausrollen.sh, <c>FraktionPerfekt.Web --datenbankstand</c>): Was würde die NEUE Version mit den
/// vorhandenen Datenbanken tun? Liest nur (SQLite schreibgeschützt geöffnet, legt keine Datei an).
/// </summary>
public static class Datenbankstand
{
    /// <summary>Exitcodes für Skripte: 0 = startbereit (auch mit Migrationen), 3 = fremde Migrationen, 5 = nicht lesbar.</summary>
    public static int Exitcode(IReadOnlyList<Datenbankzustand> zustaende) =>
        zustaende.Any(z => z.Stand == Standart.NichtLesbar) ? 5
        : zustaende.Any(z => z.Stand == Standart.Fremd) ? 3
        : 0;

    public static async Task<IReadOnlyList<Datenbankzustand>> PruefenAsync(IServiceProvider dienste, CancellationToken abbruch = default)
    {
        var ergebnis = new List<Datenbankzustand>();
        foreach (var mandant in dienste.GetRequiredService<IReadOnlyList<Application.Gemeinsam.MandantOptionen>>())
        {
            await using var scope = dienste.CreateAsyncScope();
            scope.ServiceProvider.GetRequiredService<Application.Gemeinsam.MandantAuswahl>().Festlegen(mandant);
            var db = scope.ServiceProvider.GetRequiredService<FraktionDbContext>();
            ergebnis.Add(await PruefenAsync(mandant.Kennung, db, abbruch));
        }

        return ergebnis;
    }

    public static async Task<Datenbankzustand> PruefenAsync(string mandant, FraktionDbContext db, CancellationToken abbruch = default)
    {
        var bekannt = db.Database.GetMigrations().ToList();
        var datei = Path.GetFullPath(new SqliteConnectionStringBuilder(db.Database.GetConnectionString()).DataSource);
        if (!File.Exists(datei))
        {
            return new(mandant, datei, Standart.Neu, 0, bekannt, [], $"fehlt – wird beim Start angelegt ({bekannt.Count} Migrationen)");
        }

        List<string> eingespielt;
        try
        {
            await using var verbindung = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = datei, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
            await verbindung.OpenAsync(abbruch);
            await using var cmd = verbindung.CreateCommand();
            cmd.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' AND name = '__EFMigrationsHistory'";
            if (await cmd.ExecuteScalarAsync(abbruch) is null)
            {
                eingespielt = [];
            }
            else
            {
                cmd.CommandText = "SELECT MigrationId FROM __EFMigrationsHistory ORDER BY MigrationId";
                eingespielt = [];
                await using var leser = await cmd.ExecuteReaderAsync(abbruch);
                while (await leser.ReadAsync(abbruch))
                {
                    eingespielt.Add(leser.GetString(0));
                }
            }
        }
        catch (SqliteException ex)
        {
            return new(mandant, datei, Standart.NichtLesbar, 0, [], [], ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            return new(mandant, datei, Standart.NichtLesbar, 0, [], [], ex.Message);
        }

        var unbekannt = eingespielt.Except(bekannt, StringComparer.Ordinal).ToList();
        var offen = bekannt.Except(eingespielt, StringComparer.Ordinal).ToList();
        if (unbekannt.Count > 0)
        {
            return new(mandant, datei, Standart.Fremd, eingespielt.Count, offen, unbekannt,
                $"Datenbank kennt Migrationen, die diese Version nicht hat ({string.Join(", ", unbekannt)}) – ältere Version oder neu erzeugte Initial-Migration?");
        }

        return offen.Count == 0
            ? new(mandant, datei, Standart.Aktuell, eingespielt.Count, [], [], $"passt ({eingespielt.Count} Migrationen)")
            : new(mandant, datei, Standart.Migrierbar, eingespielt.Count, offen, [], $"{offen.Count} neue Migration(en): {string.Join(", ", offen)}");
    }
}

using Npgsql;

namespace FraktionPerfekt.Infrastructure.Datenbank;

/// <summary>
/// Ganze Datenbanken auf einem PostgreSQL-Server anlegen, kopieren, löschen (Übungsinstanz, Wiederherstellungstest, Tests). Datenbanknamen
/// stammen nie aus Eingaben; sie werden trotzdem geprüft, bevor sie in SQL landen.
/// </summary>
public static class Datenbankverwaltung
{
    /// <summary>Verbindung zur Verwaltungsdatenbank „postgres“ desselben Servers.</summary>
    public static NpgsqlConnection Verwaltungsverbindung(NpgsqlConnectionStringBuilder verbindung)
        => new(new NpgsqlConnectionStringBuilder(verbindung.ConnectionString) { Database = "postgres", Pooling = false }.ConnectionString);

    public static async Task<bool> VorhandenAsync(NpgsqlConnectionStringBuilder verbindung, CancellationToken abbruch = default)
    {
        await using var con = Verwaltungsverbindung(verbindung);
        await con.OpenAsync(abbruch);
        await using var cmd = new NpgsqlCommand("SELECT 1 FROM pg_database WHERE datname = @n", con);
        cmd.Parameters.AddWithValue("n", verbindung.Database!);
        return await cmd.ExecuteScalarAsync(abbruch) is not null;
    }

    /// <summary>Legt <paramref name="ziel"/> als Kopie von <paramref name="vorlage"/> an (CREATE DATABASE … TEMPLATE; die Vorlage darf keine Verbindungen haben).</summary>
    public static async Task KopierenAsync(NpgsqlConnectionStringBuilder server, string vorlage, string ziel, CancellationToken abbruch = default)
    {
        NpgsqlConnection.ClearAllPools();
        await AusfuehrenAsync(server, $"SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = '{Name(vorlage)}' AND pid <> pg_backend_pid()", abbruch);
        await AusfuehrenAsync(server, $"CREATE DATABASE \"{Name(ziel)}\" TEMPLATE \"{Name(vorlage)}\"", abbruch);
    }

    public static async Task LoeschenAsync(NpgsqlConnectionStringBuilder server, string name, CancellationToken abbruch = default)
    {
        NpgsqlConnection.ClearAllPools();
        await AusfuehrenAsync(server, $"DROP DATABASE IF EXISTS \"{Name(name)}\" WITH (FORCE)", abbruch);
    }

    public static async Task UmbenennenAsync(NpgsqlConnectionStringBuilder server, string alt, string neu, CancellationToken abbruch = default)
    {
        NpgsqlConnection.ClearAllPools();
        await AusfuehrenAsync(server, $"SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = '{Name(alt)}' AND pid <> pg_backend_pid()", abbruch);
        await AusfuehrenAsync(server, $"ALTER DATABASE \"{Name(alt)}\" RENAME TO \"{Name(neu)}\"", abbruch);
    }

    private static async Task AusfuehrenAsync(NpgsqlConnectionStringBuilder server, string sql, CancellationToken abbruch)
    {
        await using var con = Verwaltungsverbindung(server);
        await con.OpenAsync(abbruch);
        await using var cmd = new NpgsqlCommand(sql, con);
        await cmd.ExecuteNonQueryAsync(abbruch);
    }

    private static string Name(string name)
        => name.Length is > 0 and <= 63 && name.All(c => char.IsAsciiLetterOrDigit(c) || c == '_')
            ? name
            : throw new ArgumentException($"Ungültiger Datenbankname: {name}", nameof(name));
}

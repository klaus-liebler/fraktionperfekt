using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;
using FraktionPerfekt.Application.Betrieb;
using FraktionPerfekt.Application.Protokoll;
using FraktionPerfekt.Application.Sicherheit;
using FraktionPerfekt.Infrastructure.Datenbank;

namespace FraktionPerfekt.Infrastructure.Betrieb;

/// <summary>Ordner der Sicherungen (<c>Sicherung:Ordner</c>, Standard: <c>data/sicherung</c> im Inhaltsverzeichnis der Anwendung).</summary>
public sealed record SicherungsOrt(string Ordner);

/// <summary>
/// PostgreSQL-Sicherung mit <c>pg_dump</c> (Archivformat, konsistent im laufenden Betrieb) in den Ordner <see cref="SicherungsOrt"/>, mit
/// SHA-256 und echtem Wiederherstellungstest: <c>pg_restore</c> in eine Wegwerf-Datenbank auf demselben Server, Schemaversion und
/// Zeilenzahlen der Kerntabellen lesen, Wegwerf-Datenbank löschen. Die laufende Datenbank bleibt unberührt (seit 25.11.2026; vorher
/// SQLite-Online-Sicherung).
/// </summary>
/// <remarks>
/// Werkzeuge: <c>Sicherung:Werkzeug = docker</c> ruft pg_dump/pg_restore im Datenbank-Container auf (<c>Sicherung:Container</c>, Standard
/// „fraktionperfekt-db-1“; Verbindung dort über den lokalen Socket), sonst die Programme aus dem Suchpfad bzw. <c>Sicherung:PgBin</c> mit
/// Server, Port und Passwort aus der Verbindungszeichenfolge.
/// </remarks>
internal sealed class PostgresSicherung(FraktionDbContext db, IConfiguration konfiguration, IAuditProtokoll protokoll, IAktuellerBenutzer benutzer, TimeProvider uhr,
    SicherungsOrt ort) : ISicherung
{
    private static readonly string[] Kerntabellen = ["Personen", "Gremien", "Mitgliedschaften", "Termine", "Abwesenheiten", "Vertretungsfaelle", "Protokoll"];
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    private string Ordner => ort.Ordner;

    private NpgsqlConnectionStringBuilder Verbindung => new(db.Database.GetConnectionString());

    private async Task RechtAsync(CancellationToken abbruch)
    {
        var wer = await benutzer.ErmittelnAsync(abbruch);
        if (!wer.IstAutomatik && Rechte.BetriebSteuern(wer.Rolle) is { Erlaubt: false } nein)
        {
            throw new InvalidOperationException(nein.Begruendung);
        }
    }

    public async Task<Sicherungseintrag> SichernAsync(CancellationToken abbruch = default)
    {
        await RechtAsync(abbruch);
        Directory.CreateDirectory(Ordner);
        var am = uhr.GetLocalNow();
        var ziel = Path.Combine(Ordner, $"fraktionperfekt-{am:yyyyMMdd-HHmmss}.dump");
        await DumpAsync(Verbindung, ziel, abbruch);

        var eintrag = new Sicherungseintrag(Path.GetFileName(ziel), am, new FileInfo(ziel).Length, await HashAsync(ziel, abbruch), null, null, null);
        await SchreibenAsync(eintrag, abbruch);
        eintrag = await TestenAsync(eintrag, abbruch);
        await AufraeumenAsync(abbruch);
        await protokoll.ProtokollierenAsync("Betrieb.Sicherung",
            $"Datenbank gesichert: {eintrag.Datei} ({eintrag.Bytes / 1024} KB, SHA-256 {eintrag.Sha256[..16]}…); Wiederherstellungstest: {eintrag.Pruefergebnis}",
            erfolgreich: eintrag.Wiederherstellbar == true, abbruch: abbruch);
        await db.SaveChangesAsync(abbruch);
        return eintrag;
    }

    public async Task<IReadOnlyList<Sicherungseintrag>> ListeAsync(CancellationToken abbruch = default)
    {
        await RechtAsync(abbruch);
        if (!Directory.Exists(Ordner))
        {
            return [];
        }

        var liste = new List<Sicherungseintrag>();
        foreach (var json in Directory.EnumerateFiles(Ordner, "fraktionperfekt-*.json"))
        {
            if (JsonSerializer.Deserialize<Sicherungseintrag>(await File.ReadAllTextAsync(json, abbruch)) is { } e)
            {
                liste.Add(e);
            }
        }

        return liste.OrderByDescending(e => e.Am).ToList();
    }

    public async Task<Sicherungseintrag> PruefenAsync(string datei, CancellationToken abbruch = default)
    {
        await RechtAsync(abbruch);
        var eintrag = (await ListeAsync(abbruch)).FirstOrDefault(e => e.Datei == Path.GetFileName(datei))
                      ?? throw new InvalidOperationException($"Sicherung {datei} nicht gefunden.");
        eintrag = await TestenAsync(eintrag, abbruch);
        await protokoll.ProtokollierenAsync("Betrieb.Wiederherstellungstest", $"Wiederherstellungstest {eintrag.Datei}: {eintrag.Pruefergebnis}", erfolgreich: eintrag.Wiederherstellbar == true,
            abbruch: abbruch);
        await db.SaveChangesAsync(abbruch);
        return eintrag;
    }

    /// <summary>
    /// Prüfsumme vergleichen, Sicherung in eine Wegwerf-Datenbank zurückspielen, Migrationsstand und Zeilenzahlen der Kerntabellen auslesen,
    /// Wegwerf-Datenbank löschen.
    /// </summary>
    private async Task<Sicherungseintrag> TestenAsync(Sicherungseintrag e, CancellationToken abbruch)
    {
        var pfad = Path.Combine(Ordner, e.Datei);
        string ergebnis;
        bool ok;
        string? version = null;
        if (!File.Exists(pfad))
        {
            (ok, ergebnis) = (false, "Datei fehlt");
        }
        else if (await HashAsync(pfad, abbruch) != e.Sha256)
        {
            (ok, ergebnis) = (false, "Prüfsumme stimmt nicht – Sicherung beschädigt oder verändert");
        }
        else
        {
            var test = new NpgsqlConnectionStringBuilder(Verbindung.ConnectionString) { Database = $"{Verbindung.Database}_pruefung_{Guid.NewGuid():N}"[..50], Pooling = false };
            try
            {
                await using (var admin = Datenbankverwaltung.Verwaltungsverbindung(Verbindung))
                {
                    await admin.OpenAsync(abbruch);
                    await using var cmd = new NpgsqlCommand($"CREATE DATABASE \"{test.Database}\" TEMPLATE template0", admin);
                    await cmd.ExecuteNonQueryAsync(abbruch);
                }

                await RestoreAsync(test, pfad, abbruch);
                await using var c = new NpgsqlConnection(test.ConnectionString);
                await c.OpenAsync(abbruch);
                version = (await Skalar(c, "SELECT \"MigrationId\" FROM \"__EFMigrationsHistory\" ORDER BY \"MigrationId\" DESC LIMIT 1", abbruch))?.ToString();
                var zaehlung = new List<string>();
                foreach (var t in Kerntabellen)
                {
                    zaehlung.Add($"{t} {await Skalar(c, $"SELECT count(*) FROM \"{t}\"", abbruch)}");
                }

                var aktuell = (await db.Database.GetAppliedMigrationsAsync(abbruch)).LastOrDefault();
                ok = version == aktuell;
                ergebnis = ok ? $"ok – zurückgespielt und gelesen, Migrationsstand {version}, {string.Join(", ", zaehlung)}"
                    : $"Migrationsstand {version} weicht vom laufenden Stand {aktuell} ab (ältere Version)";
            }
            catch (Exception ex) when (ex is NpgsqlException or InvalidOperationException)
            {
                (ok, ergebnis) = (false, $"Nicht wiederherstellbar: {ex.Message}");
            }
            finally
            {
                await Datenbankverwaltung.LoeschenAsync(Verbindung, test.Database!, CancellationToken.None);
            }
        }

        var neu = e with { Wiederherstellbar = ok, Pruefergebnis = ergebnis, Migration = version ?? e.Migration };
        await SchreibenAsync(neu, abbruch);
        return neu;
    }

    private static async Task<object?> Skalar(NpgsqlConnection c, string sql, CancellationToken abbruch)
    {
        await using var cmd = new NpgsqlCommand(sql, c);
        return await cmd.ExecuteScalarAsync(abbruch);
    }

    private async Task SchreibenAsync(Sicherungseintrag e, CancellationToken abbruch)
        => await File.WriteAllTextAsync(Path.Combine(Ordner, Path.ChangeExtension(e.Datei, ".json")), JsonSerializer.Serialize(e, Json), abbruch);

    private async Task AufraeumenAsync(CancellationToken abbruch)
    {
        var behalten = konfiguration.GetValue("Sicherung:Behalten", 14);
        foreach (var alt in (await ListeAsync(abbruch)).Skip(behalten))
        {
            File.Delete(Path.Combine(Ordner, alt.Datei));
            File.Delete(Path.Combine(Ordner, Path.ChangeExtension(alt.Datei, ".json")));
        }
    }

    private Task DumpAsync(NpgsqlConnectionStringBuilder quelle, string ziel, CancellationToken abbruch)
        => WerkzeugAsync("pg_dump", quelle, ["--format=custom", "--no-owner", "--no-privileges"], eingabe: null, ausgabe: ziel, abbruch);

    private Task RestoreAsync(NpgsqlConnectionStringBuilder ziel, string datei, CancellationToken abbruch)
        => WerkzeugAsync("pg_restore", ziel, ["--no-owner", "--no-privileges", "--exit-on-error"], eingabe: datei, ausgabe: null, abbruch);

    /// <summary>Startet pg_dump/pg_restore (im Container oder lokal); Ein- und Ausgabe als Datenstrom, Fehlertext aus stderr.</summary>
    private async Task WerkzeugAsync(string programm, NpgsqlConnectionStringBuilder verbindung, string[] argumente, string? eingabe, string? ausgabe,
        CancellationToken abbruch)
    {
        var start = new ProcessStartInfo { RedirectStandardError = true, RedirectStandardOutput = ausgabe is not null, RedirectStandardInput = eingabe is not null, UseShellExecute = false };
        if (string.Equals(konfiguration["Sicherung:Werkzeug"], "docker", StringComparison.OrdinalIgnoreCase))
        {
            start.FileName = "docker";
            foreach (var a in new[] { "exec", "-i", konfiguration["Sicherung:Container"] ?? "fraktionperfekt-db-1", programm, "-U", verbindung.Username!, "-d", verbindung.Database! })
            {
                start.ArgumentList.Add(a);
            }
        }
        else
        {
            start.FileName = konfiguration["Sicherung:PgBin"] is { Length: > 0 } bin ? Path.Combine(bin, programm) : programm;
            foreach (var a in new[] { "-h", verbindung.Host!, "-p", verbindung.Port.ToString(System.Globalization.CultureInfo.InvariantCulture), "-U", verbindung.Username!, "-d", verbindung.Database! })
            {
                start.ArgumentList.Add(a);
            }

            start.Environment["PGPASSWORD"] = verbindung.Password ?? string.Empty;
        }

        foreach (var a in argumente)
        {
            start.ArgumentList.Add(a);
        }

        using var prozess = Process.Start(start) ?? throw new InvalidOperationException($"{programm} konnte nicht gestartet werden.");
        var fehler = prozess.StandardError.ReadToEndAsync(abbruch);
        if (ausgabe is not null)
        {
            await using var datei = File.Create(ausgabe);
            await prozess.StandardOutput.BaseStream.CopyToAsync(datei, abbruch);
        }

        if (eingabe is not null)
        {
            await using (var datei = File.OpenRead(eingabe))
            {
                await datei.CopyToAsync(prozess.StandardInput.BaseStream, abbruch);
            }

            prozess.StandardInput.Close();
        }

        await prozess.WaitForExitAsync(abbruch);
        if (prozess.ExitCode != 0)
        {
            if (ausgabe is not null)
            {
                File.Delete(ausgabe);
            }

            throw new InvalidOperationException($"{programm} meldet Fehler {prozess.ExitCode}: {(await fehler).Trim()}");
        }
    }

    private static async Task<string> HashAsync(string pfad, CancellationToken abbruch)
    {
        await using var s = File.OpenRead(pfad);
        return Convert.ToHexStringLower(await SHA256.HashDataAsync(s, abbruch));
    }
}

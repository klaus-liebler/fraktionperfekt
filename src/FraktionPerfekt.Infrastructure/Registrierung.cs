using FraktionPerfekt.Application;
using FraktionPerfekt.Application.Postausgang;
using FraktionPerfekt.Application.Protokoll;
using FraktionPerfekt.Infrastructure.Datenbank;
using FraktionPerfekt.Infrastructure.Hintergrund;
using Npgsql;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Quartz;

namespace FraktionPerfekt.Infrastructure;

public static class Registrierung
{
    /// <param name="strengeAbfragepruefung">Abfragen ohne eindeutige Sortierung brechen ab (Entwicklung, Tests) statt nur protokolliert zu werden.</param>
    /// <param name="basisVerzeichnis">Relative Datenbankpfade werden hierzu aufgelöst (Inhaltsverzeichnis der Anwendung).</param>
    /// <param name="hintergrundjobs">Quartz-Jobs starten (in Tests aus: dort werden die Routinen direkt aufgerufen).</param>
    /// <summary>Verbindung zum lokalen Entwicklungscontainer (deploy/docker-compose.yml); nur in appsettings.Development.json und Tests.</summary>
    public const string Entwicklungsverbindung = "Host=127.0.0.1;Port=5442;Database=fraktionperfekt;Username=fraktionperfekt;Password=entwicklung";

    /// <summary>
    /// Verbindung eines Mandanten (Datenbank-Regel 6): <paramref name="mandant"/> leer = <paramref name="standard"/>; ein bloßer Name
    /// („fraktionperfekt_uebung“) = gleicher Server, andere Datenbank; sonst eine vollständige Verbindungszeichenfolge.
    /// </summary>
    public static NpgsqlConnectionStringBuilder Datenbankverbindung(string? standard, string? mandant = null)
    {
        if (string.IsNullOrWhiteSpace(standard))
        {
            throw new InvalidOperationException("ConnectionStrings:FraktionPerfekt fehlt. Entwicklung: docker compose -f deploy/docker-compose.yml up -d " +
                                                "(appsettings.Development.json kennt die Verbindung); Server: /etc/fraktionperfekt/fraktionperfekt.env (Schritt 02).");
        }

        NpgsqlConnectionStringBuilder basis;
        try
        {
            basis = new NpgsqlConnectionStringBuilder(standard);
        }
        catch (ArgumentException ex)
        {
            throw new InvalidOperationException("ConnectionStrings:FraktionPerfekt ist keine gültige PostgreSQL-Verbindung (Host=…;Database=…). " +
                                                "Bei systemd den ganzen Wert in Anführungszeichen setzen.", ex);
        }

        if (string.IsNullOrWhiteSpace(mandant))
        {
            return basis;
        }

        return mandant.Contains('=', StringComparison.Ordinal)
            ? new NpgsqlConnectionStringBuilder(mandant)
            : new NpgsqlConnectionStringBuilder(basis.ConnectionString) { Database = mandant };
    }

    public static IServiceCollection AddFraktionInfrastruktur(this IServiceCollection dienste, IConfiguration konfiguration, string basisVerzeichnis,
        bool strengeAbfragepruefung = false, bool hintergrundjobs = true)
    {
        // Datenbank-Regel 6: Verbindung je Mandant, nicht fest beim Start (jede Anfrage nutzt die Datenbank ihres Mandanten)
        var standard = konfiguration.GetConnectionString("FraktionPerfekt");
        dienste.AddDbContext<FraktionDbContext>((d, o) => o.UseNpgsql(
                Datenbankverbindung(standard, d.GetRequiredService<Application.Gemeinsam.IAktuellerMandant>().Mandant.Datenbank).ConnectionString,
                n => n.MigrationsHistoryTable("__EFMigrationsHistory"))
            .Konfigurieren(strengeAbfragepruefung));
        // Identity-Tabellen (Anmeldung) mit Passkeys: Schemaversion für jeden Kontext aus diesen Diensten, auch ohne Web-Anmeldung (Tests, Werkzeuge)
        dienste.Configure<Microsoft.AspNetCore.Identity.IdentityOptions>(o => o.Stores.SchemaVersion = Microsoft.AspNetCore.Identity.IdentitySchemaVersions.Version3);
        dienste.AddScoped<FraktionSpeicher>();
        dienste.AddScoped<IStammdatenSpeicher>(d => d.GetRequiredService<FraktionSpeicher>());
        dienste.AddScoped<ITerminSpeicher>(d => d.GetRequiredService<FraktionSpeicher>());
        dienste.AddScoped<IVertretungSpeicher>(d => d.GetRequiredService<FraktionSpeicher>());
        dienste.AddScoped<INachrichtenSpeicher, NachrichtenSpeicher>();
        dienste.AddScoped<Application.Statistik.ISmartStatistikQuelle, Statistik.SmartStatistikQuelle>();
        dienste.AddScoped<Application.Statistik.ISmartStatistikSpeicher, Statistik.SmartStatistikSpeicher>();
        dienste.AddSingleton(new Application.Statistik.SmartStatistikOptionen(Math.Max(2, konfiguration.GetValue("Statistik:Mindestzellgroesse", 5)),
            Math.Max(2, konfiguration.GetValue("Statistik:MindestzellgroesseBesondere", 10))));
        dienste.AddScoped<IDaten, Daten>();
        // Briefkopf je Mandant (Name, Zusatz, Logo); die Logodatei wird je Pfad einmal gelesen
        dienste.AddScoped(d => Dokumente.BriefkopfAusMandant.Erzeugen(d.GetRequiredService<Application.Gemeinsam.IAktuellerMandant>().Mandant, basisVerzeichnis));
        dienste.AddScoped<Application.Dokumente.IPdfErzeugung, Dokumente.MarkdownPdf>();
        dienste.AddScoped<IAuditProtokoll, AuditProtokoll>();
        var sicherung = konfiguration["Sicherung:Ordner"];
        dienste.AddSingleton(new Betrieb.SicherungsOrt(string.IsNullOrWhiteSpace(sicherung)
            ? Path.GetFullPath(Path.Combine(basisVerzeichnis, "data", "sicherung"))
            : Path.GetFullPath(Path.IsPathRooted(sicherung) ? sicherung : Path.Combine(basisVerzeichnis, sicherung))));
        dienste.AddScoped<Application.Betrieb.ISicherung, Betrieb.PostgresSicherung>();
        dienste.AddScoped<Application.Wissen.IWikiSuche, Wissen.WikiSuche>();
        if (string.Equals(konfiguration["Dateiablage:Art"], "WebDav", StringComparison.OrdinalIgnoreCase))
        {
            var webdav = new Wissen.WebDavOptionen
            {
                Adresse = konfiguration["Dateiablage:WebDav:Adresse"] is { Length: > 0 } a ? new Uri(a.EndsWith('/') ? a : a + "/") : null,
                Benutzer = konfiguration["Dateiablage:WebDav:Benutzer"],
                Passwort = konfiguration["Dateiablage:WebDav:Passwort"],
            };
            dienste.AddSingleton<Application.Wissen.IDateiablage>(new Wissen.WebDavDateiablage(new HttpClient { Timeout = TimeSpan.FromMinutes(2) }, webdav));
        }
        else
        {
            var wurzel = konfiguration["Dateiablage:Pfad"] ?? "data/dateien";
            wurzel = Path.IsPathRooted(wurzel) ? wurzel : Path.GetFullPath(Path.Combine(basisVerzeichnis, wurzel));
            dienste.AddSingleton<Application.Wissen.IDateiablage>(new Wissen.LokaleDateiablage(wurzel));
        }


        // Echter Web Push (VAPID) nur auf Wunsch; Schlüssel aus der Konfiguration oder einmalig erzeugt in data/vapid.json.
        if (string.Equals(konfiguration["Push:Art"], "WebPush", StringComparison.OrdinalIgnoreCase))
        {
            var vapid = VapidLaden(konfiguration, basisVerzeichnis);
            var pushClient = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            dienste.AddSingleton(vapid);
            dienste.AddScoped<IZustellKanal>(d => new Postausgang.WebPushKanal(d.GetRequiredService<IDaten>(), vapid, pushClient, d.GetRequiredService<TimeProvider>()));
        }

        // Echtes RIS über OParl nur auf ausdrücklichen Wunsch; sonst registrieren die Mocks das simulierte RIS.
        if (string.Equals(konfiguration["Ris:Art"], "OParl", StringComparison.OrdinalIgnoreCase))
        {
            var oparl = new Ris.OParlOptionen
            {
                Endpunkt = konfiguration["Ris:OParl:Endpunkt"] is { Length: > 0 } e ? new Uri(e) : null,
                Body = konfiguration["Ris:OParl:Body"],
            };
            var client = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("FraktionPerfekt/1.0");
            dienste.AddSingleton<Application.Ris.IRisSchnittstelle>(d => new Ris.OParlRis(client, oparl,
                d.GetRequiredService<Microsoft.Extensions.Logging.ILogger<Ris.OParlRis>>()));
        }

        if (!hintergrundjobs)
        {
            return dienste;
        }

        var takt = konfiguration.GetValue("Postausgang:TaktSekunden", 15);
        dienste.AddQuartz(q =>
        {
            q.AddJob<PostausgangJob>(j => j.WithIdentity(PostausgangJob.Schluessel));
            q.AddTrigger(t => t.ForJob(PostausgangJob.Schluessel).WithIdentity("postausgang-takt", "automatik").StartNow()
                .WithSimpleSchedule(s => s.WithInterval(TimeSpan.FromSeconds(takt)).RepeatForever()));

            q.AddJob<VertretungsfristenJob>(j => j.WithIdentity(VertretungsfristenJob.Schluessel));
            q.AddTrigger(t => t.ForJob(VertretungsfristenJob.Schluessel).WithIdentity("vertretung-fuenfminuetlich", "automatik")
                .StartAt(DateTimeOffset.UtcNow.AddSeconds(20)).WithSimpleSchedule(s => s.WithInterval(TimeSpan.FromMinutes(5)).RepeatForever()));

            q.AddJob<RisAbgleichJob>(j => j.WithIdentity(RisAbgleichJob.Schluessel));
            q.AddTrigger(t => t.ForJob(RisAbgleichJob.Schluessel).WithIdentity("ris-nachts", "automatik").WithCronSchedule("0 30 2 * * ?"));

            q.AddJob<FristenJob>(j => j.WithIdentity(FristenJob.Schluessel));
            q.AddTrigger(t => t.ForJob(FristenJob.Schluessel).WithIdentity("fristen-stuendlich", "automatik").WithCronSchedule("0 7 * * * ?"));

            if (konfiguration.GetValue("Sicherung:Aktiv", true))
            {
                q.AddJob<SicherungJob>(j => j.WithIdentity(SicherungJob.Schluessel));
                q.AddTrigger(t => t.ForJob(SicherungJob.Schluessel).WithIdentity("sicherung-nachts", "automatik")
                    .WithCronSchedule(konfiguration["Sicherung:Zeitplan"] ?? "0 30 1 * * ?"));
            }
        });
        dienste.AddQuartzHostedService(o => o.WaitForJobsToComplete = true);
        return dienste;
    }

    private static VapidSchluessel VapidLaden(IConfiguration konfiguration, string basisVerzeichnis)
    {
        var betreff = konfiguration["Push:Vapid:Betreff"] ?? "mailto:geschaeftsstelle@fraktion.example";
        if (konfiguration["Push:Vapid:Oeffentlich"] is { Length: > 0 } o && konfiguration["Push:Vapid:Privat"] is { Length: > 0 } p)
        {
            return new VapidSchluessel(o, p, betreff);
        }

        var datei = Path.GetFullPath(Path.Combine(basisVerzeichnis, konfiguration["Push:Vapid:Datei"] ?? "data/vapid.json"));
        if (File.Exists(datei))
        {
            var gespeichert = System.Text.Json.JsonSerializer.Deserialize<VapidSchluessel>(File.ReadAllText(datei))!;
            return gespeichert with { Betreff = betreff };
        }

        var (oeffentlich, privat) = Postausgang.WebPush.SchluesselErzeugen();
        Directory.CreateDirectory(Path.GetDirectoryName(datei)!);
        File.WriteAllText(datei, System.Text.Json.JsonSerializer.Serialize(new VapidSchluessel(oeffentlich, privat, betreff)));
        return new VapidSchluessel(oeffentlich, privat, betreff);
    }
}

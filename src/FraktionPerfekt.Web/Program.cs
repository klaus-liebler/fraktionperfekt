using System.Globalization;
using FraktionPerfekt.Adapters.Mocks;
using FraktionPerfekt.Adapters.Mocks.Testdaten;
using FraktionPerfekt.Application;
using FraktionPerfekt.Application.Protokoll;
using FraktionPerfekt.Application.Sicherheit;
using FraktionPerfekt.Application.Termine;
using FraktionPerfekt.Domain.Personen;
using FraktionPerfekt.Infrastructure;
using FraktionPerfekt.Infrastructure.Datenbank;
using FraktionPerfekt.Web.Components;
using FraktionPerfekt.Web.Sicherheit;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Radzen;
using Serilog;

var deutsch = CultureInfo.GetCultureInfo("de-DE");
CultureInfo.DefaultThreadCurrentCulture = deutsch;
CultureInfo.DefaultThreadCurrentUICulture = deutsch;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSerilog((dienste, log) => log
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(dienste)
    .Enrich.FromLogContext()
    .WriteTo.Console(formatProvider: deutsch)
    .WriteTo.File(Path.Combine(builder.Environment.ContentRootPath, builder.Configuration["Speicher:Logs"] ?? "logs", "fraktionperfekt-.log"),
        rollingInterval: RollingInterval.Day, retainedFileCountLimit: 30, formatProvider: deutsch));

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddRadzenComponents();

// Anmeldung: vorerst Testanmeldung (Konto + Rolle wählen). Später Passkeys mit Anmeldelink per Mail als Rückfall.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/anmelden";
        o.AccessDeniedPath = "/anmelden";
        o.Cookie.Name = "fraktionperfekt.anmeldung";
        o.ExpireTimeSpan = TimeSpan.FromDays(14);
        o.SlidingExpiration = true;
    });
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<BenutzerKontext>();
builder.Services.AddScoped<IAktuellerBenutzer, AktuellerBenutzer>();
builder.Services.AddScoped<Vorgang>();
// Hilfe, Konzept und Doku (docs/**/*.md, README.md → Dokumentation/), aus VibeVHS übernommen.
builder.Services.AddSingleton(new FraktionPerfekt.Web.Dokumentation.Dokumentkatalog());
// Mandant je Anfrage über den Host (Datenbank-Regel 6); Hintergrundaufträge nutzen den Standardmandanten
builder.Services.AddScoped<FraktionPerfekt.Application.Gemeinsam.IAktuellerMandant>(d =>
{
    var auswahl = d.GetRequiredService<FraktionPerfekt.Application.Gemeinsam.MandantAuswahl>();
    // Ein ausdrücklich festgelegter Mandant (Hintergrundauftrag, Aufbau der Übungsinstanz) hat Vorrang vor dem Host der laufenden Anfrage.
    if (!auswahl.Festgelegt && d.GetService<IHttpContextAccessor>()?.HttpContext is { } http)
    {
        auswahl.Festlegen(auswahl.ZumHost(http.Request.Host.Host));
    }

    return auswahl;
});
builder.Services.AddRateLimits(builder.Configuration);

// Handy-Test im lokalen Netz (Profil "lan"): HTTPS auf allen Schnittstellen, öffentliche Adresse = LAN-IP.
FraktionPerfekt.Web.LanBetrieb.Einrichten(builder);

// Demobetrieb: Demodaten mit echten Namen und Adressen → Mails nie über echte Kanäle (Demo-Schutz im Postausgang)
// Übungsinstanz (Mandant mit Uebung=true): ebenfalls Demo-Schutz
var demodatenAnlegen = builder.Configuration.GetValue("Demodaten:Anlegen", false);
builder.Services.AddScoped(d => new FraktionPerfekt.Application.Postausgang.Demobetrieb(
    d.GetRequiredService<FraktionPerfekt.Application.Gemeinsam.Betriebsart>().DemoSchutz(demodatenAnlegen)));
builder.Services
    .AddFraktionAnwendung(builder.Configuration)
    .AddFraktionInfrastruktur(builder.Configuration, builder.Environment.ContentRootPath, builder.Environment.IsDevelopment(),
        builder.Configuration.GetValue("Hintergrundjobs:Aktiv", true))
    .AddFraktionMocks(builder.Configuration);

// Schlüssel für Anmelde-Cookies dauerhaft im Datenverzeichnis halten, damit ein Neustart niemanden abmeldet.
builder.Services.AddDataProtection()
    .SetApplicationName("FraktionPerfekt")
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath,
        builder.Configuration["Speicher:Schluessel"] ?? "data/schluessel")));

// Betrieb hinter nginx (Testsystem): Proxy-Header nur von Loopback bzw. konfigurierten Netzen, nur der eigene Host.
var hinterProxy = builder.Configuration.GetValue("ReverseProxy:Aktiv", false);
if (hinterProxy)
{
    var netze = builder.Configuration.GetSection("ReverseProxy:VertrauteNetze").Get<string[]>() ?? [];
    builder.Services.Configure<Microsoft.AspNetCore.Builder.ForwardedHeadersOptions>(o =>
    {
        o.ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor
                             | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto
                             | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedHost;
        foreach (var netz in netze)
        {
            o.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(netz));
        }

        if (builder.Configuration["ReverseProxy:Host"] is { Length: > 0 } host)
        {
            o.AllowedHosts = [host];
        }
    });
}

// Sicherheitsstand: Es gibt nur die Testanmeldung (Konto wählen, kein Passwort). Außerhalb der Entwicklung startet die Anwendung
// deshalb nur, wenn das bewusst erlaubt ist (Testsystem hinter dem Zugangspasswort von nginx), siehe docs/deploy.md.
if (!builder.Environment.IsDevelopment() && !builder.Configuration.GetValue("Anmeldung:TestanmeldungErlaubt", false))
{
    throw new InvalidOperationException(
        "Nur Testanmeldung vorhanden (ohne Passwort). Start außerhalb der Entwicklung nur mit Anmeldung:TestanmeldungErlaubt=true "
        + "und vorgeschaltetem Zugangsschutz (nginx Basic Auth), siehe docs/deploy.md.");
}

var app = builder.Build();

if (args.Contains("--datenbankstand"))
{
    // Vorabprüfung beim Ausrollen (ausrollen.sh): Was würde DIESE Version mit den Datenbanken tun? Liest nur.
    // Eine Zeile je Mandant „DATENBANKSTAND|Mandant|Datenbank|Stand|eingespielt|offen|Hinweis“, Exitcode siehe Datenbankstand.Exitcode.
    var zustaende = await Datenbankstand.PruefenAsync(app.Services);
    foreach (var z in zustaende)
    {
        Console.WriteLine($"DATENBANKSTAND|{z.Mandant}|{z.Datenbank}|{z.Stand}|{z.Eingespielt}|{z.Offen.Count}|{z.Hinweis.ReplaceLineEndings(" ")}");
    }

    return Datenbankstand.Exitcode(zustaende);
}

await DatenbankInitialisierung.InitialisierenAsync(app.Services);

if (app.Configuration.GetValue("Demodaten:Anlegen", false))
{
    await using var bereich = app.Services.CreateAsyncScope();
    if (await bereich.ServiceProvider.GetRequiredService<Demodaten>().AnlegenAsync() is { } demo)
    {
        app.Logger.LogInformation("Demodaten angelegt: {Personen} Personen, {Gremien} Gremien, {Termine} Termine, {Faelle} Vertretungsfälle",
            demo.Personen, demo.Gremien, demo.Termine, demo.Vertretungsfaelle);
    }
}

// Übungsinstanzen: leere Datenbank mit frischen Demodaten füllen (Zurücksetzen auf der Seite Betrieb)
foreach (var uebung in app.Services.GetRequiredService<IReadOnlyList<FraktionPerfekt.Application.Gemeinsam.MandantOptionen>>().Where(m => m.Uebung))
{
    await using var bereich = app.Services.CreateAsyncScope();
    bereich.ServiceProvider.GetRequiredService<FraktionPerfekt.Application.Gemeinsam.MandantAuswahl>().Festlegen(uebung);
    if ((await bereich.ServiceProvider.GetRequiredService<FraktionPerfekt.Application.IStammdatenSpeicher>().PersonenAsync()).Count == 0)
    {
        await FraktionPerfekt.Web.Betrieb.UebungEndpunkte.NeuAufbauenAsync(app.Services, uebung);
        app.Logger.LogInformation("Übungsinstanz {Kennung}: Demodaten angelegt", uebung.Kennung);
    }
}

if (hinterProxy)
{
    app.UseForwardedHeaders();
}

if (app.Configuration["PathBase"] is { Length: > 1 } pfadBasis)
{
    app.UsePathBase(pfadBasis);
}

// Routing ausdrücklich NACH der Pfad-Basis: sonst ordnet das automatisch vorangestellte Routing die Pfade mit „/fraktionperfekt“
// zu (GET klappt über Umwege, Formular-POSTs enden mit 405).
app.UseRouting();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseSicherheitsheader();
app.UseRateLimiter();
app.UseSerilogRequestLogging();
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseRequestLocalization("de-DE");
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();

// Lebenszeichen für das Ausrollen und den Proxy: Datenbank erreichbar? Ohne Anmeldung, ohne Inhalte.
app.MapGet("/gesund", async (FraktionDbContext db) => await db.Database.CanConnectAsync()
    ? Results.Text("ok")
    : Results.Text("Datenbank nicht erreichbar", statusCode: StatusCodes.Status503ServiceUnavailable)).AllowAnonymous().DisableRateLimiting();
app.MapPost("/abmelden", async (HttpContext http) =>
{
    await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.LocalRedirect("~/anmelden");
});
app.MapPost("/rolle-wechseln", async (HttpContext http, [FromForm] string rolle, [FromForm] string? zurueck, IAuditProtokoll protokoll,
    FraktionDbContext db) =>
{
    if (!Enum.TryParse<Rolle>(rolle, out var neueRolle)
        || MockAnmeldung.RolleWechseln(http.User, neueRolle, CookieAuthenticationDefaults.AuthenticationScheme) is not { } neu)
    {
        return Results.Forbid();
    }

    await protokoll.ProtokollierenAsync("Anmeldung.RolleGewechselt", $"Aktive Rolle gewechselt zu {neueRolle.Anzeigename()}");
    await db.SaveChangesAsync();
    await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, neu);
    return Results.LocalRedirect("~/" + Ruecksprung.Lokal(zurueck));
}).RequireAuthorization();

// Persönliches Kalender-Abo (webcal): ohne Anmeldung, das Token im Pfad ist der Schlüssel (gespeichert nur als Hash).
app.MapGet("/kalender/abo/{token}.ics", async (string token, KalenderDienst kalender, HttpContext http) =>
{
    var inhalt = await kalender.AboKalenderAsync(token);
    if (inhalt is null)
    {
        return Results.NotFound();
    }

    http.Response.Headers.CacheControl = "no-store";
    return Results.File(System.Text.Encoding.UTF8.GetBytes(inhalt), "text/calendar; charset=utf-8", "fraktion.ics");
}).AllowAnonymous();

FraktionPerfekt.Web.Handy.HandyEndpunkte.MapHandy(app);
FraktionPerfekt.Web.Suche.SucheEndpunkte.MapSuche(app);
FraktionPerfekt.Web.Beamer.BeamerEndpunkte.MapBeamer(app);
FraktionPerfekt.Web.Betrieb.UebungEndpunkte.MapUebung(app);
FraktionPerfekt.Web.Dokumente.DokumentEndpunkte.MapDokumente(app);
FraktionPerfekt.Web.Wissen.WissenEndpunkte.MapWissen(app);
FraktionPerfekt.Web.Kampagnen.KampagnenEndpunkte.MapKampagnen(app);
FraktionPerfekt.Web.Spiel.SpielEndpunkte.MapSpiel(app);
// Kommentare zu Konzept, Hilfe und Doku als Markdown (zum Einarbeiten); Rechte prüft der Dienst.
app.MapGet("/dokumentation/kommentare.md", async (FraktionPerfekt.Application.Dokumentation.DokumentationDienst dienst) =>
{
    try
    {
        return Results.File(System.Text.Encoding.UTF8.GetBytes(await dienst.AlsMarkdownAsync()), "text/markdown; charset=utf-8", "kommentare-fraktionperfekt.md");
    }
    catch (InvalidOperationException)
    {
        return Results.StatusCode(StatusCodes.Status403Forbidden);
    }
}).RequireAuthorization();

app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

await app.RunAsync();
return 0;

/// <summary>Für Tests mit dem echten Host.</summary>
public partial class Program;

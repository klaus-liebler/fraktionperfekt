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
using FraktionPerfekt.Web.Zugang;
using Webkern.Sicherheit;
using FraktionPerfekt.Web.Sicherheit;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Radzen;
using Serilog;
using Webkern.Oberflaeche;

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

// Anmeldung: ASP.NET Core Identity (gemeinsamer Baustein „Anmeldung“): SAML, OIDC, Passwort + TOTP, Passkey – je Instanz freischaltbar
// (Abschnitt „Anmeldung“); Klick-Anmeldung ohne Passwort nur in der Übungsinstanz bzw. in der Entwicklung.
var schluesselOrdner = Path.Combine(builder.Environment.ContentRootPath, builder.Configuration["Speicher:Schluessel"] ?? "data/schluessel");
builder.Services.AddAnmeldeOberflaeche<FraktionPerfekt.Web.Components.Layout.LeeresLayout, FraktionPerfekt.Web.Components.Zugang.AnmeldeKopf>();
builder.Services.AddAnmeldung<FraktionDbContext, FraktionBruecke>(builder.Configuration, schluesselOrdner, "fraktionperfekt",
    builder.Configuration["Fraktion:OeffentlicheAdresse"] ?? "http://localhost:5290/", FraktionBruecke.AktiveRolleUebernehmen);
// Mehrsprachige Oberfläche (webkern, WK-701 ff.): Sprachpakete dieses Systems vor denen von webkern.
Webkern.Oberflaeche.Sprache.SprachenErweiterungen.AddWebkernSprachen(builder.Services, builder.Configuration, typeof(App).Assembly);
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<BenutzerKontext>();
builder.Services.AddScoped<IAktuellerBenutzer, AktuellerBenutzer>();
builder.Services.AddScoped<Vorgang>();
builder.Services.AddBefehle(FraktionPerfekt.Web.FraktionPerfektBefehle.Registrieren);   // Befehlssuche und Tastaturbefehle (webkern)
// Hilfe, Konzept und Doku (docs/**/*.md, README.md → Dokumentation/), aus VhsPerfekt übernommen.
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
// Webschutz aus webkern: Sicherheitsheader und Rate-Limits je IP für die ohne Anmeldung erreichbaren Pfade
builder.Services.AddWebschutz(builder.Configuration, o =>
{
    o.OeffentlichePfade.Add("/kalender/abo");
    o.OeffentlichePfade.Add("/beamer");
    // Seiten mit Personendaten, Abwesenheiten oder Protokoll: nie im Browser- oder Proxy-Cache ablegen
    foreach (var p in new[] { "/personen", "/abwesenheit", "/vertretungen", "/protokoll", "/postausgang", "/kalender/abo", "/handy", "/betrieb", "/beamer" })
    {
        o.OhneCache.Add(p);
    }

    o.Csp["img-src"] += " https://tile.openstreetmap.org";   // Kartenkacheln
});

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
    .PersistKeysToFileSystem(new DirectoryInfo(schluesselOrdner));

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

if (Array.IndexOf(args, "--zugangslink") is var stelle and >= 0)
{
    // Ersten Zugang auf einem neuen Server erzeugen (ohne Oberfläche): Link zum Passwort-Setzen für eine Benutzerkennung, Standardmandant.
    await using var bereich = app.Services.CreateAsyncScope();
    var kennung = stelle + 1 < args.Length ? args[stelle + 1] : "";
    if (await bereich.ServiceProvider.GetRequiredService<IAnmeldeBruecke>().KontoNachKennungAsync(kennung) is not { Aktiv: true } fach)
    {
        Console.Error.WriteLine($"Keine aktive Person mit der Benutzerkennung „{kennung}“ und einer Rolle.");
        return 2;
    }

    var link = await bereich.ServiceProvider.GetRequiredService<Zugaenge>().ZugangslinkAsync(fach.Id);
    Console.WriteLine(new Uri(new Uri(app.Configuration["Fraktion:OeffentlicheAdresse"] ?? "http://localhost:5290/"), link));
    return 0;
}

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
app.UseAnmeldung();
app.UseAuthentication();
Webkern.Oberflaeche.Sprache.SprachenErweiterungen.UseWebkernSprachen(app);   // Sprache je Anfrage (Konto, Cookie, Browser); Formate bleiben deutsch
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();

// Lebenszeichen für das Ausrollen und den Proxy: Datenbank erreichbar? Ohne Anmeldung, ohne Inhalte.
app.MapGet("/gesund", async (FraktionDbContext db) => await db.Database.CanConnectAsync()
    ? Results.Text("ok")
    : Results.Text("Datenbank nicht erreichbar", statusCode: StatusCodes.Status503ServiceUnavailable)).AllowAnonymous().DisableRateLimiting();
app.MapAnmeldung();
Webkern.Oberflaeche.Sprache.SprachenErweiterungen.MapWebkernSprachen(app);
app.MapPost("/rolle-wechseln", async (HttpContext http, [FromForm] string rolle, [FromForm] string? zurueck, IAuditProtokoll protokoll,
    FraktionDbContext db) =>
{
    if (!Enum.TryParse<Rolle>(rolle, out var neueRolle) || MockAnmeldung.AlsBenutzer(http.User)?.Rollen.Contains(neueRolle) != true)
    {
        return Results.Forbid();
    }

    await protokoll.ProtokollierenAsync("Anmeldung.RolleGewechselt", $"Aktive Rolle gewechselt zu {neueRolle.Anzeigename()}");
    await db.SaveChangesAsync();
    await AnmeldeEndpunkte.ClaimsErsetzenAsync(http, MockAnmeldung.RollenClaim, [neueRolle.ToString()]);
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

app.MapRazorComponents<App>().AddInteractiveServerRenderMode().AddAdditionalAssemblies(AnmeldeOberflaeche.Seiten);

await app.RunAsync();
return 0;

/// <summary>Für Tests mit dem echten Host.</summary>
public partial class Program;

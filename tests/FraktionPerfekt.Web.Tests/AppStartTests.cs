using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using FraktionPerfekt.Tests.Gemeinsam;

namespace FraktionPerfekt.Web.Tests;

/// <summary>
/// Startet die gebaute Anwendung als eigenen Prozess (Entwicklungsumgebung mit Demodaten, eigene PostgreSQL-Datenbank, freier Port)
/// und prüft per HTTP: Anmeldeseite, Testanmeldung, Startseiten, Handy-Antwort per Formular und Kalender-Abo.
/// </summary>
public sealed partial class AppStartTests : IAsyncLifetime
{
    private Process? _app;
    private string _ordner = string.Empty;
    private string _datenbank = string.Empty;
    private Uri _adresse = null!;

    public async ValueTask InitializeAsync()
    {
        var port = FreierPort();
        _adresse = new Uri($"http://127.0.0.1:{port}/");
        _ordner = Path.Combine(Path.GetTempPath(), "fraktionperfekt-web-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_ordner);
        var dll = Path.Combine(AppContext.BaseDirectory, "FraktionPerfekt.Web.dll");
        var start = new ProcessStartInfo("dotnet", $"\"{dll}\" --urls {_adresse}")
        {
            WorkingDirectory = WebProjektordner(),
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        start.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        // Die Anwendung legt ihre Datenbank selbst an (Migrationen beim Start); gelöscht wird sie in DisposeAsync.
        _datenbank = Wegwerfdatenbanken.Mit(Wegwerfdatenbanken.Name("fp_web"));
        start.Environment["ConnectionStrings__FraktionPerfekt"] = _datenbank;
        start.Environment["Speicher__Schluessel"] = Path.Combine(_ordner, "schluessel");
        start.Environment["Speicher__Logs"] = Path.Combine(_ordner, "logs");
        start.Environment["Hintergrundjobs__Aktiv"] = "false";
        start.Environment["Dateiablage__Pfad"] = Path.Combine(_ordner, "dateien");
        _app = Process.Start(start)!;
        _app.OutputDataReceived += (_, _) => { };
        _app.ErrorDataReceived += (_, _) => { };
        _app.BeginOutputReadLine();
        _app.BeginErrorReadLine();

        using var http = new HttpClient { BaseAddress = _adresse };
        for (var i = 0; i < 120; i++)
        {
            try
            {
                if ((await http.GetAsync("anmelden", TestContext.Current.CancellationToken)).IsSuccessStatusCode)
                {
                    return;
                }
            }
            catch (HttpRequestException)
            {
                // Startet noch.
            }

            if (_app.HasExited)
            {
                throw new InvalidOperationException($"Die Anwendung hat sich beendet (Code {_app.ExitCode}).");
            }

            await Task.Delay(500, TestContext.Current.CancellationToken);
        }

        throw new TimeoutException("Die Anwendung ist nicht rechtzeitig gestartet.");
    }

    public async ValueTask DisposeAsync()
    {
        if (_app is { HasExited: false })
        {
            _app.Kill(entireProcessTree: true);
            _app.WaitForExit(10_000);
        }

        _app?.Dispose();
        try
        {
            Directory.Delete(_ordner, recursive: true);
        }
        catch (IOException)
        {
            // Temporärer Ordner.
        }
        catch (UnauthorizedAccessException)
        {
            // Temporärer Ordner.
        }

        if (_datenbank.Length > 0)
        {
            await Wegwerfdatenbanken.LoeschenAsync(_datenbank);
        }
    }

    [Fact]
    public async Task Seiten_laden_Anmeldung_und_Ein_Tipp_Antwort_auf_dem_Handy_funktionieren()
    {
        var abbruch = TestContext.Current.CancellationToken;
        using var http = new HttpClient(new HttpClientHandler { CookieContainer = new CookieContainer(), AllowAutoRedirect = true }) { BaseAddress = _adresse };

        // Ohne Anmeldung: Umleitung zur Anmeldung; Kalender-Abo mit falschem Token: 404.
        (await http.GetStringAsync("", abbruch)).ShouldContain("Übungszugang");
        (await http.GetAsync("kalender/abo/falsch.ics", abbruch)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var beamer = await http.GetAsync("beamer/falsch", abbruch); // ohne Anmeldung erreichbar, aber nur mit gültigem Token
        beamer.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await beamer.Content.ReadAsStringAsync(abbruch)).ShouldContain("gilt nicht");
        beamer.Headers.CacheControl!.NoStore.ShouldBeTrue();
        (await http.GetAsync("manifest.webmanifest", abbruch)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await http.GetAsync("sw.js", abbruch)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await http.GetAsync("offline.html", abbruch)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await http.GetStringAsync("spiel/", abbruch)).ShouldContain("Übungszugang"); // Easteregg nur angemeldet
        var impressum = await http.GetStringAsync("impressum", abbruch); // öffentlich, ohne Anmeldung
        impressum.ShouldContain("Impressum");
        impressum.ShouldContain("src=\"hymne.mp3\""); // Player für die Hymne
        impressum.ShouldContain("href=\"spiel3d/\""); // Link zum Spiel (Standard: 3D-Fassung)
        var hymne = await http.GetAsync("hymne.mp3", HttpCompletionOption.ResponseHeadersRead, abbruch); // öffentlich wie das Impressum
        hymne.StatusCode.ShouldBe(HttpStatusCode.OK);
        hymne.Content.Headers.ContentType!.MediaType.ShouldBe("audio/mpeg");

        // Sicherheitsheader (CSP mit Hash der Import-Map, kein Framing) und no-store auf dem Kalender-Abo.
        var kopf = await http.GetAsync("anmelden", abbruch);
        kopf.Headers.GetValues("Content-Security-Policy").Single().ShouldContain("script-src 'self' 'sha256-");
        kopf.Headers.GetValues("X-Frame-Options").Single().ShouldBe("DENY");
        (await http.GetAsync("kalender/abo/falsch.ics", abbruch)).Headers.CacheControl!.NoStore.ShouldBeTrue();

        // Testanmeldung als Dames Joud (Demodaten: für den HFWA als Vertretung gefragt).
        var anmelden = await http.GetStringAsync("anmelden", abbruch);
        anmelden.ShouldContain("CDU-Fraktion Greven");
        anmelden.ShouldContain("Dr. Klaus Liebler");
        anmelden.ShouldNotContain("Prof.");
        var antwort = await http.PostAsync("anmelden", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = Token(anmelden),
            ["_handler"] = "test",
            ["Test"] = Uebungskonto(anmelden, "djoud"),
        }), abbruch);
        antwort.IsSuccessStatusCode.ShouldBeTrue();

        // Alles-Suche: Vorschläge als JSON, Befehle (Ansichten, Funktionen) zuerst und nur mit Recht (Kassier darf keine Fraktionssitzung einladen), unscharf.
        var vorschlaege = await http.GetStringAsync("suche/vorschlaege?q=abwesen", abbruch);
        vorschlaege.ShouldContain("\"bereich\":\"Befehle\"");
        vorschlaege.ShouldContain("Abwesenheit melden");
        (await http.GetStringAsync("suche/vorschlaege?q=Fraktionssitzung%20einladen", abbruch)).ShouldNotContain("\"ziel\":\"sitzungen\"");
        (await http.GetStringAsync("suche/vorschlaege?q=Kuehlert", abbruch)).ShouldContain("Kühlert");

        // Alle Hauptseiten laden (vorgerendert, Status 200).
        foreach (var seite in new[] { "", "kalender", "kalender-abo", "abwesenheit", "vertretungen", "gremien", "personen", "handy", "handy/abwesenheit", "sitzungen", "aufgaben", "antraege", "abstimmungen", "wahlen", "rundschreiben", "ressourcen", "besetzung", "wahlkampf", "auslagen", "handy/plakat", "handy/auslage", "anfragen", "beschluesse", "anliegen", "presse", "kontakte", "suche?q=Haushalt", "wiki", "wiki/vorschlaege", "wiki/seite/Fraktionssitzung", "dateien", "hilfe", "dokumentation", "impressum" })
        {
            var r = await http.GetAsync(seite, abbruch);
            r.StatusCode.ShouldBe(HttpStatusCode.OK, $"Seite /{seite}");
        }

        (await http.GetStringAsync("hilfe", abbruch)).ShouldContain("Grundprinzipien");
        (await http.GetAsync("dokumentation/kommentare.md", abbruch)).StatusCode.ShouldBe(HttpStatusCode.Forbidden); // Mitglied: kein Zugang

        // Easteregg-Spiel (angemeldet)
        (await http.GetStringAsync("spiel3d/", abbruch)).ShouldContain("Gral der Demokratie 3D");
        (await http.GetStringAsync("spiel/", abbruch)).ShouldContain("Gral der Demokratie 3D"); // frühere Pixel-Fassung: Umleitung
        (await http.GetStringAsync("spiel/logik.js", abbruch)).ShouldContain("Gral der Demokratie 3D");
        (await http.GetAsync("spiel3d/darstellung3d.js", abbruch)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await http.GetAsync("spiel3d/logik.js", abbruch)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await http.GetStringAsync("cheatsheet", abbruch)).ShouldContain("Spickzettel");
        (await http.GetAsync("spiel3d/welt_rathaus.json", abbruch)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await http.GetAsync("spiel3d/figur_joe.glb", abbruch)).Content.Headers.ContentType!.MediaType.ShouldBe("model/gltf-binary");
        (await http.GetAsync("spiel3d/tex_backstein_farbe.jpg", abbruch)).Content.Headers.ContentType!.MediaType.ShouldBe("image/jpeg");
        (await http.GetAsync("spiel3d/..%2Fspiel%2FSpielEndpunkte.cs", abbruch)).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        // KI-Schnittstelle: nur mit Schlüssel, eigenes Konto ohne vertrauliche Seiten; MCP mit Werkzeugen.
        using var ki = new HttpClient { BaseAddress = _adresse };
        (await ki.GetAsync("api/wiki/seiten", abbruch)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        ki.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "demo-ki-schluessel");
        var kiSeiten = await ki.GetStringAsync("api/wiki/seiten", abbruch);
        kiSeiten.ShouldContain("Grundschullandschaft");
        kiSeiten.ShouldNotContain("Personalfragen");
        (await ki.GetStringAsync("api/wiki/suche?q=Grundschule", abbruch)).ShouldContain("Grundschullandschaft");
        var mcp = await ki.PostAsync("mcp", new StringContent("""{"jsonrpc":"2.0","id":1,"method":"tools/list"}""", System.Text.Encoding.UTF8, "application/json"), abbruch);
        (await mcp.Content.ReadAsStringAsync(abbruch)).ShouldContain("wiki_vorschlagen");
        var aufruf = await ki.PostAsync("mcp", new StringContent("""{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"wiki_lesen","arguments":{"titel":"Antrag stellen"}}}""",
            System.Text.Encoding.UTF8, "application/json"), abbruch);
        (await aufruf.Content.ReadAsStringAsync(abbruch)).ShouldContain("zwei Wochen");

        // Wiki-Bilder: Einfügen aus der Zwischenablage (Datei „image.png“) über den Upload-Endpunkt mit Antiforgery-Token,
        // Auslieferung mit privatem Cache; Nicht-Bilder und Anfragen ohne Token werden abgewiesen.
        var seitenId = System.Text.Json.JsonDocument.Parse(kiSeiten).RootElement.EnumerateArray()
            .First(e => e.GetProperty("titel").GetString() == "Fraktionssitzung").GetProperty("id").GetString()!;
        var wikiHtml = await http.GetStringAsync("wiki/seite/Fraktionssitzung", abbruch);
        MultipartFormDataContent Formular(byte[] inhalt, string name, bool mitToken)
        {
            var f = new MultipartFormDataContent();
            var datei = new ByteArrayContent(inhalt);
            datei.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
            f.Add(datei, "datei", name);
            f.Add(new StringContent("Wiki"), "bezugArt");
            f.Add(new StringContent(seitenId), "bezugId");
            if (mitToken)
            {
                f.Add(new StringContent(Token(wikiHtml)), "__RequestVerificationToken");
            }

            return f;
        }

        var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");
        var hoch = await http.PostAsync("dateien/bild", Formular(png, "image.png", true), abbruch);
        var hochText = await hoch.Content.ReadAsStringAsync(abbruch);
        hoch.StatusCode.ShouldBe(HttpStatusCode.OK, hochText);
        var hochJson = System.Text.Json.JsonDocument.Parse(hochText).RootElement;
        hochJson.GetProperty("name").GetString()!.ShouldStartWith("Eingefügt ");
        var adresse = hochJson.GetProperty("adresse").GetString()!;
        var bildAntwort = await http.GetAsync(adresse, abbruch);
        bildAntwort.StatusCode.ShouldBe(HttpStatusCode.OK);
        bildAntwort.Content.Headers.ContentType!.MediaType.ShouldBe("image/png");
        bildAntwort.Headers.CacheControl!.Private.ShouldBeTrue();
        (await http.PostAsync("dateien/bild", Formular("kein Bild"u8.ToArray(), "trick.png", true), abbruch)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await http.PostAsync("dateien/bild", Formular(png, "image.png", false), abbruch)).IsSuccessStatusCode.ShouldBeFalse();
        using (var fremd = new HttpClient { BaseAddress = _adresse })
        {
            (await fremd.GetStringAsync(adresse, abbruch)).ShouldContain("Übungszugang"); // ohne Anmeldung kein Bild
        }

        // Helfer:innen: gesperrte Bereiche auch über die direkte Adresse nicht – mit Erklärung statt leerer Seite.
        using (var helfer = new HttpClient(new HttpClientHandler { CookieContainer = new CookieContainer(), AllowAutoRedirect = true }) { BaseAddress = _adresse })
        {
            var seite = await helfer.GetStringAsync("anmelden", abbruch);
            (await helfer.PostAsync("anmelden", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(seite),
                ["_handler"] = "test",
                ["Test"] = Uebungskonto(seite, "fbaeumer"),
            }), abbruch)).IsSuccessStatusCode.ShouldBeTrue();
            foreach (var gesperrt in new[] { "antraege", "sitzungen", "anfragen", "anliegen", "presse", "abstimmungen", "besetzung", "kontakte" })
            {
                (await helfer.GetStringAsync(gesperrt, abbruch)).ShouldContain("für diese Rolle gesperrt", Case.Insensitive, $"/{gesperrt}");
            }

            (await helfer.GetStringAsync("wahlkampf", abbruch)).ShouldNotContain("für diese Rolle gesperrt");
        }

        // Handy: Vertretungsanfrage mit Ein-Tipp-Antwort „Ich vertrete“.
        var handy = await http.GetStringAsync("handy", abbruch);
        handy.ShouldContain("Vertretung gesucht");
        var ziel = AnfrageZiel().Match(handy).Groups[1].Value;
        ziel.ShouldNotBeNullOrEmpty();
        var bestaetigung = await http.PostAsync(ziel, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = Token(handy),
            ["zusage"] = "ja",
        }), abbruch);
        var seiteDanach = await bestaetigung.Content.ReadAsStringAsync(abbruch);
        seiteDanach.ShouldContain("Zugesagt. Danke");
    }

    /// <summary>
    /// Anmeldung über ASP.NET Core Identity: Die Verwaltung erzeugt einen Zugangslink, die Person setzt ihr Passwort und meldet sich mit
    /// Passwort an; für Rollen mit Verwaltungsrechten verlangt die Anmeldung danach den zweiten Faktor (Einrichtung mit QR-Code).
    /// </summary>
    [Fact]
    public async Task Zugangslink_Passwort_und_Pflicht_zum_zweiten_Faktor()
    {
        var abbruch = TestContext.Current.CancellationToken;
        HttpClient Neu() => new(new HttpClientHandler { CookieContainer = new CookieContainer(), AllowAutoRedirect = true }) { BaseAddress = _adresse };

        using var verwaltung = Neu();
        var anmelden = await verwaltung.GetStringAsync("anmelden", abbruch);
        var helfer = Uebungskonto(anmelden, "fbaeumer");   // Kampagnenteam: kein zweiter Faktor nötig
        var kalbers = Uebungskonto(anmelden, "kalbers");
        (await verwaltung.PostAsync("anmelden", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = Token(anmelden), ["_handler"] = "test", ["Test"] = kalbers,
        }), abbruch)).IsSuccessStatusCode.ShouldBeTrue();

        async Task<string> LinkAsync(string id)
        {
            var seite = await verwaltung.GetStringAsync("verwaltung/zugaenge", abbruch);
            seite.ShouldContain("Zugänge");
            var antwort = await verwaltung.PostAsync("verwaltung/zugaenge", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(seite), ["_handler"] = "link-" + id,
            }), abbruch);
            var html = await antwort.Content.ReadAsStringAsync(abbruch);
            var link = Regex.Match(html, "anm-umbruch\"[^>]*>([^<]+)<").Groups[1].Value;
            link.ShouldContain("zugang?konto=" + id + "#");
            return WebUtility.HtmlDecode(link);
        }

        async Task<HttpResponseMessage> PasswortSetzenAsync(HttpClient http, string link, string passwort)
        {
            var uri = new Uri(link);
            var seite = await http.GetStringAsync(uri.PathAndQuery.TrimStart('/'), abbruch);
            return await http.PostAsync(uri.PathAndQuery.TrimStart('/'), new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(seite), ["_handler"] = "zugang", ["Konto"] = uri.Query.Split('=')[1],
                ["Token"] = uri.Fragment.TrimStart('#'), ["Passwort"] = passwort, ["Passwort2"] = passwort,
            }), abbruch);
        }

        // Kampagnenteam: Passwort über den Link, danach angemeldet; der Link gilt nur einmal
        var link = await LinkAsync(helfer);
        using (var person = Neu())
        {
            var nachLink = await PasswortSetzenAsync(person, link, "ein langes Passwort für Frieda");
            (await nachLink.Content.ReadAsStringAsync(abbruch)).ShouldContain("Angemeldet als");
        }

        using (var zweitesMal = Neu())
        {
            (await (await PasswortSetzenAsync(zweitesMal, link, "noch ein langes Passwort")).Content.ReadAsStringAsync(abbruch)).ShouldContain("abgelaufen");
        }

        // Anmeldung mit Kennung und Passwort (falsch, dann richtig)
        using (var person = Neu())
        {
            var seite = await person.GetStringAsync("anmelden", abbruch);
            var falsch = await person.PostAsync("anmelden", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(seite), ["_handler"] = "passwort", ["Kennung"] = "fbaeumer", ["Passwort"] = "falsch falsch falsch",
            }), abbruch);
            (await falsch.Content.ReadAsStringAsync(abbruch)).ShouldContain("Kennung oder Passwort stimmen nicht");
            seite = await person.GetStringAsync("anmelden", abbruch);
            var richtig = await person.PostAsync("anmelden", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(seite), ["_handler"] = "passwort", ["Kennung"] = "fbaeumer", ["Passwort"] = "ein langes Passwort für Frieda",
            }), abbruch);
            (await richtig.Content.ReadAsStringAsync(abbruch)).ShouldContain("Angemeldet als");
            (await person.GetStringAsync("konto/sicherheit", abbruch)).ShouldContain("Anmeldung und Sicherheit");
            (await person.GetStringAsync("verwaltung/zugaenge", abbruch)).ShouldContain("Zugänge verwaltet nur die Verwaltung");
        }

        // Verwaltung (Administration): nach dem Passwort ist der zweite Faktor Pflicht – Einrichtung mit QR-Code
        using (var admin = Neu())
        {
            var nachLink = await (await PasswortSetzenAsync(admin, await LinkAsync(kalbers), "ein langes Passwort für Katrin")).Content.ReadAsStringAsync(abbruch);
            nachLink.ShouldContain("Zweiten Faktor einrichten");
            nachLink.ShouldContain("class=\"anm-qr\" src=\"data:image/svg");
            (await admin.GetAsync("verwaltung/zugaenge", abbruch)).RequestMessage!.RequestUri!.AbsolutePath.ShouldEndWith("/anmelden");   // noch nicht angemeldet
        }
    }

    /// <summary>Id der Person zum Knopf des Übungszugangs (Klick-Anmeldung) mit dieser Benutzerkennung.</summary>
    private static string Uebungskonto(string html, string kennung)
    {
        var id = System.Text.RegularExpressions.Regex.Match(html, "name=\"Test\" value=\"([0-9a-f-]{36})\" data-kennung=\"" + kennung + "\"").Groups[1].Value;
        id.ShouldNotBeEmpty($"Übungszugang für {kennung}");
        return id;
    }

    private static string Token(string html) => TokenMuster().Match(html).Groups[1].Value;

    private static int FreierPort()
    {
        using var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        return ((IPEndPoint)l.LocalEndpoint).Port;
    }

    /// <summary>Projektordner der Web-App (für appsettings und statische Dateien), sonst das Testausgabeverzeichnis.</summary>
    private static string WebProjektordner()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
        {
            var kandidat = Path.Combine(d.FullName, "src", "FraktionPerfekt.Web");
            if (Directory.Exists(kandidat))
            {
                return kandidat;
            }
        }

        return AppContext.BaseDirectory;
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"")]
    private static partial Regex TokenMuster();

    [GeneratedRegex("action=\"(handy-aktion/anfrage/[0-9a-f-]+/antwort)\"")]
    private static partial Regex AnfrageZiel();
}

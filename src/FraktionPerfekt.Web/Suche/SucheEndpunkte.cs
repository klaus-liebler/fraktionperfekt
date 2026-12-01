using FraktionPerfekt.Application.Suche;

using Webkern.Oberflaeche.Suche;

namespace FraktionPerfekt.Web.Suche;

/// <summary>
/// Vorschläge der Alles-Suche beim Tippen (Kopfzeile am Rechner, <c>wwwroot/suche.js</c>): zuerst die Gruppe „Befehle“ (Ansichten und
/// Formulare aus der webkern-Befehlssuche, nur mit Recht), dann die Datentreffer; Rechte prüft der Dienst je Bereich.
/// </summary>
public static class SucheEndpunkte
{
    public const string BereichBefehle = "Befehle";

    public const int BefehleHoechstens = 5;

    public static void MapSuche(WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        app.MapGet("/suche/vorschlaege", async (string? q, SucheDienst suche, BefehlsSuche befehle, HttpContext http) =>
        {
            http.Response.Headers.CacheControl = "no-store";
            if ((q?.Trim().Length ?? 0) < 2)
            {
                return Results.Json(Array.Empty<object>());
            }

            var befehlstreffer = (await befehle.SuchenAsync(q, http.User, BefehleHoechstens, http.RequestAborted)).Select(Vorschlag.AusBefehl);
            var daten = (await suche.VorschlaegeAsync(q, http.RequestAborted)).Select(t => new Vorschlag(t.Bereich, t.Titel, t.Text, t.Ziel, null));
            return Results.Json(befehlstreffer.Concat(daten));
        }).RequireAuthorization();
    }

    /// <summary>Ein Vorschlag für <c>suche.js</c>: entweder Ziel (Adresse) oder Aktion (<c>window.webkern.ausfuehren</c>).</summary>
    public sealed record Vorschlag(string Bereich, string Titel, string? Text, string? Ziel, string? Aktion)
    {
        public static Vorschlag AusBefehl(Befehlstreffer t)
        {
            ArgumentNullException.ThrowIfNull(t);
            var b = t.Befehl;
            var text = string.Join(" · ", new[] { b.Bereich, b.Kuerzel?.ToString() }.Where(s => !string.IsNullOrEmpty(s)));
            return new(BereichBefehle, b.Titel, text.Length == 0 ? null : text, b.Ziel, b.Aktion);
        }
    }
}

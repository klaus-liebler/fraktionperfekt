using System.Security.Claims;
using FraktionPerfekt.Adapters.Mocks;
using FraktionPerfekt.Application;
using FraktionPerfekt.Application.Gemeinsam;
using FraktionPerfekt.Application.Protokoll;
using FraktionPerfekt.Application.Sicherheit;
using FraktionPerfekt.Domain.Personen;
using FraktionPerfekt.Infrastructure.Datenbank;
using Webkern.Sicherheit;

namespace FraktionPerfekt.Web.Zugang;

/// <summary>
/// Brücke des Bausteins „Anmeldung“ zu FraktionPerfekt (systemeigen): Konten sind Personen mit Benutzerkennung und mindestens einer
/// Rolle am heutigen Tag; die Sitzung trägt dieselben Claims wie bisher (Kennung, Name, aktive und verfügbare Rollen, Person), sodass
/// Rechte, Rollenwechsel und Protokoll unverändert bleiben.
/// </summary>
internal sealed class FraktionBruecke(IStammdatenSpeicher stammdaten, Betriebsart betriebsart, IAuditProtokoll protokoll, FraktionDbContext db,
    TimeProvider uhr, IWebHostEnvironment umgebung, IConfiguration k) : IAnmeldeBruecke
{
    /// <summary>Rollen mit Verwaltungs-, Freigabe- oder Kassenrechten: zweiter Faktor Pflicht.</summary>
    public static readonly IReadOnlySet<Rolle> PflichtZumZweitenFaktor = new HashSet<Rolle> { Rolle.Administration, Rolle.Vorstand, Rolle.Kassier };

    public string Produkt => "FraktionPerfekt";

    public bool TestanmeldungErlaubt => betriebsart.IstUebung || (umgebung.IsDevelopment() && k.GetValue("Anmeldung:TestanmeldungErlaubt", false));

    public async Task<Fachkonto?> KontoAsync(Guid id, CancellationToken abbruch = default)
        => await stammdaten.PersonAsync(id, abbruch) is { } p ? Fach(p) : null;

    public async Task<Fachkonto?> KontoNachKennungAsync(string kennung, CancellationToken abbruch = default)
        => await stammdaten.PersonNachKennungAsync(kennung, abbruch) is { } p ? Fach(p) : null;

    public async Task<Fachkonto?> KontoNachMailAsync(string email, CancellationToken abbruch = default)
    {
        var treffer = (await stammdaten.PersonenAsync(abbruch))
            .Where(p => p.Benutzerkennung is not null && string.Equals(p.EMail, email.Trim(), StringComparison.OrdinalIgnoreCase)).Take(2).ToList();
        return treffer.Count == 1 ? Fach(treffer[0]) : null;
    }

    /// <summary>Sortiert wie bisher die Testanmeldung: nach der „höchsten“ Rolle, dann nach Nachnamen.</summary>
    public async Task<IReadOnlyList<Fachkonto>> KontenAsync(CancellationToken abbruch = default)
    {
        var heute = Ortszeit.Heute(uhr);
        var jetzt = uhr.GetUtcNow();
        return (await stammdaten.PersonenAsync(abbruch)).Where(p => p.Benutzerkennung is not null)
            .Select(p => (Person: p, Rollen: p.RollenAm(heute, jetzt)))
            .OrderBy(x => x.Rollen.Count == 0).ThenBy(x => x.Rollen.Count == 0 ? default : x.Rollen.Min())
            .ThenBy(x => x.Person.Nachname, StringComparer.CurrentCulture).ThenBy(x => x.Person.Vorname, StringComparer.CurrentCulture)
            .Select(x => Fach(x.Person)).ToList();
    }

    public IEnumerable<Claim> Claims(Fachkonto konto)
    {
        ArgumentNullException.ThrowIfNull(konto);
        var rollen = konto.Rollen.Select(r => RollenExtensions.TryParse(r, out var rolle) ? rolle : (Rolle?)null).OfType<Rolle>().Order().ToList();
        if (rollen.Count == 0)
        {
            return [];
        }

        var benutzer = new Benutzer(konto.Kennung, konto.Name, rollen.Min(), rollen, konto.Id);
        return MockAnmeldung.Anmelden(benutzer, "anmeldung").Claims.Select(c => new Claim(c.Type, c.Value)).ToList();
    }

    /// <summary>Aktive Rolle der bisherigen Sitzung behalten, solange die Person sie noch hat.</summary>
    public static void AktiveRolleUebernehmen(ClaimsPrincipal alt, ClaimsIdentity neu)
    {
        ArgumentNullException.ThrowIfNull(alt);
        ArgumentNullException.ThrowIfNull(neu);
        if (alt.FindFirst(MockAnmeldung.RollenClaim)?.Value is not { } aktiv
            || !neu.FindAll(MockAnmeldung.VerfuegbareRolleClaim).Any(c => c.Value == aktiv))
        {
            return;
        }

        foreach (var c in neu.FindAll(MockAnmeldung.RollenClaim).ToList())
        {
            neu.RemoveClaim(c);
        }

        neu.AddClaim(new Claim(MockAnmeldung.RollenClaim, aktiv));
    }

    public bool IstVerwaltung(ClaimsPrincipal benutzer) => MockAnmeldung.AlsBenutzer(benutzer)?.Rollen.Contains(Rolle.Administration) == true;

    public async Task ProtokollierenAsync(string art, Guid? konto, string text, CancellationToken abbruch = default)
    {
        await protokoll.ProtokollierenAsync(art, text, konto is null ? null : "Person", konto, erfolgreich: !art.EndsWith("Fehlversuch", StringComparison.Ordinal)
            && !art.EndsWith("Abgelehnt", StringComparison.Ordinal) && !art.EndsWith("Sperre", StringComparison.Ordinal), abbruch);
        await db.SaveChangesAsync(abbruch);
    }

    private Fachkonto Fach(Person p)
    {
        var rollen = p.RollenAm(Ortszeit.Heute(uhr), uhr.GetUtcNow());
        return new Fachkonto(p.Id, p.Benutzerkennung ?? p.Id.ToString("N"), p.Anzeigename, p.EMail, rollen.Order().Select(r => r.Anzeigename()).ToList(),
            p.Aktiv && p.Benutzerkennung is not null && rollen.Count > 0, rollen.Any(PflichtZumZweitenFaktor.Contains));
    }
}

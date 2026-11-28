using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using FraktionPerfekt.Application.Statistik;
using FraktionPerfekt.Domain.Termine;
using FraktionPerfekt.Domain.Statistik;
using FraktionPerfekt.Infrastructure.Datenbank;

namespace FraktionPerfekt.Infrastructure.Statistik;

/// <summary>Fakten für SmartStatistics: wenige Abfragen ohne Verfolgung, Merkmale zur Laufzeit (Gremium, Terminart, Monat, Wochentag).</summary>
internal sealed class SmartStatistikQuelle(FraktionDbContext db, TimeProvider uhr) : ISmartStatistikQuelle
{
    private static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");

    public async Task<IReadOnlyList<Fakt>> FaktenAsync(string kennzahl, DateOnly von, DateOnly bis, CancellationToken abbruch = default)
    {
        var anfang = von.ToDateTime(TimeOnly.MinValue);
        var ende = bis.ToDateTime(TimeOnly.MaxValue);
        // Name des Gremiums zum Stand heute (aus den Versionen; die Spalte gibt es nicht)
        var gremien = (await db.Gremien.AsNoTracking().AsSplitQuery().ToListAsync(abbruch))
            .Select(g => { g.StandHeuteBerechnen(uhr.GetUtcNow()); return g; }).ToDictionary(g => g.Id, g => g.Name);
        var termine = await db.Termine.AsNoTracking().Where(t => t.Beginn >= anfang && t.Beginn <= ende).ToListAsync(abbruch);
        Dictionary<string, string> Merkmale(Termin t) => new()
        {
            ["gremium"] = t.GremiumId is { } g ? gremien.GetValueOrDefault(g, "–") : "ohne Gremium",
            ["terminart"] = t.Art.ToString(),
            ["monat"] = t.Beginn.ToString("yyyy-MM", CultureInfo.InvariantCulture),
            ["wochentag"] = De.DateTimeFormat.GetDayName(t.Beginn.DayOfWeek),
        };

        switch (kennzahl)
        {
            case "termine":
                return termine.Where(t => !t.Abgesagt).Select(t => new Fakt(null, Merkmale(t), 1)).ToList();
            case "sitzungsstunden":
                return termine.Where(t => !t.Abgesagt).Select(t => new Fakt(null, Merkmale(t), Math.Round((decimal)(t.Ende - t.Beginn).TotalHours, 2))).ToList();
            case "rueckmeldungen":
            {
                var ids = termine.Select(t => t.Id).ToList();
                var jeTermin = termine.ToDictionary(t => t.Id);
                var teilnahmen = await db.Teilnahmen.AsNoTracking().Where(t => ids.Contains(t.TerminId)).ToListAsync(abbruch);
                return teilnahmen.Select(t =>
                {
                    var m = Merkmale(jeTermin[t.TerminId]);
                    m["rueckmeldung"] = t.Status.ToString();
                    return new Fakt(SmartStatistikSpeicher.Pseudonym(t.PersonId), m, 1);
                }).ToList();
            }

            case "vertretungsfaelle":
            {
                var ids = termine.Select(t => t.Id).ToList();
                var jeTermin = termine.ToDictionary(t => t.Id);
                var faelle = await db.Vertretungsfaelle.AsNoTracking().Where(f => ids.Contains(f.TerminId)).ToListAsync(abbruch);
                return faelle.Select(f =>
                {
                    var m = Merkmale(jeTermin[f.TerminId]);
                    m["gremium"] = gremien.GetValueOrDefault(f.GremiumId, m["gremium"]);
                    m["vertretungsstand"] = f.Status.ToString();
                    return new Fakt(SmartStatistikSpeicher.Pseudonym(f.VertretenePersonId), m, 1);
                }).ToList();
            }

            default:
                return [];
        }
    }
}

internal sealed class SmartStatistikSpeicher(FraktionDbContext db) : ISmartStatistikSpeicher
{
    /// <summary>Einwegwert der Person für den Differenzschutz (nicht die Id, nicht das Protokoll-Pseudonym).</summary>
    public static string Pseudonym(Guid person)
        => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes("smartstatistik:" + person.ToString("N"))))[..16];

    public async Task<IReadOnlyList<Smartstatistik>> SichtbareAsync(string kennung, CancellationToken abbruch = default)
        => await db.Set<Smartstatistik>().Include(s => s.Dimensionen).Include(s => s.Filter).AsSplitQuery()
            .Where(s => s.BesitzerKennung == kennung || s.Geteilt).OrderBy(s => s.Titel).ThenBy(s => s.Id).ToListAsync(abbruch);

    public Task<Smartstatistik?> LadenAsync(Guid id, CancellationToken abbruch = default)
        => db.Set<Smartstatistik>().Include(s => s.Dimensionen).Include(s => s.Filter).AsSplitQuery().FirstOrDefaultAsync(s => s.Id == id, abbruch);

    public void Hinzufuegen(Smartstatistik statistik) => db.Add(statistik);

    public void Entfernen(Smartstatistik statistik) => db.Remove(statistik);

    public void LaufHinzufuegen(Smartstatistiklauf lauf, IEnumerable<string> grundgesamtheit)
    {
        db.Add(lauf);
        db.AddRange(grundgesamtheit.Select(p => new Smartstatistiklaufperson(lauf.Id, p)));
    }

    public async Task<IReadOnlyList<IReadOnlySet<string>>> FruehereGrundgesamtheitenAsync(string kennung, string kennzahl, DateTimeOffset seit,
        CancellationToken abbruch = default)
    {
        var laeufe = await db.Set<Smartstatistiklauf>().AsNoTracking()
            .Where(l => l.Kennung == kennung && l.Kennzahl == kennzahl && !l.Probelauf && l.Grund == null && l.Zeitpunkt >= seit).Select(l => l.Id).ToListAsync(abbruch);
        if (laeufe.Count == 0)
        {
            return [];
        }

        var personen = (await db.Set<Smartstatistiklaufperson>().AsNoTracking().Where(p => laeufe.Contains(p.SmartstatistiklaufId)).ToListAsync(abbruch))
            .ToLookup(p => p.SmartstatistiklaufId, p => p.Pseudonym);
        return laeufe.Select(l => (IReadOnlySet<string>)personen[l].ToHashSet()).ToList();
    }

    public Task SpeichernAsync(CancellationToken abbruch = default) => db.SaveChangesAsync(abbruch);
}

internal static class SmartStatistikMapping
{
    public static void Anwenden(ModelBuilder mb)
    {
        mb.Entity<Smartstatistik>(b =>
        {
            b.ToTable("Smartstatistiken");
            b.HasKey(s => s.Id);
            b.Property(s => s.Id).ValueGeneratedNever();
            b.Property(s => s.BesitzerKennung).HasMaxLength(100);
            b.Property(s => s.Titel).HasMaxLength(200);
            b.Property(s => s.Kennzahl).HasMaxLength(60);
            b.Property(s => s.Darstellung).HasMaxLength(20);
            b.Ignore(s => s.Beschreibung);
            b.HasMany(s => s.Dimensionen).WithOne().HasForeignKey(d => d.SmartstatistikId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(s => s.Filter).WithOne().HasForeignKey(f => f.SmartstatistikId).OnDelete(DeleteBehavior.Cascade);
            b.Navigation(s => s.Dimensionen).UsePropertyAccessMode(PropertyAccessMode.Field);
            b.Navigation(s => s.Filter).UsePropertyAccessMode(PropertyAccessMode.Field);
            b.HasIndex(s => s.BesitzerKennung);
        });
        mb.Entity<Smartstatistikdimension>(b =>
        {
            b.ToTable("SmartstatistikDimensionen");
            b.HasKey(d => d.Id);
            b.Property(d => d.Id).ValueGeneratedNever();
            b.Property(d => d.Dimension).HasMaxLength(60);
        });
        mb.Entity<Smartstatistikfilter>(b =>
        {
            b.ToTable("SmartstatistikFilter");
            b.HasKey(f => f.Id);
            b.Property(f => f.Id).ValueGeneratedNever();
            b.Property(f => f.Dimension).HasMaxLength(60);
            b.Property(f => f.Wert).HasMaxLength(200);
        });
        mb.Entity<Smartstatistiklauf>(b =>
        {
            b.ToTable("Smartstatistiklaeufe");
            b.HasKey(l => l.Id);
            b.Property(l => l.Id).ValueGeneratedNever();
            b.Property(l => l.Kennung).HasMaxLength(100);
            b.Property(l => l.Kennzahl).HasMaxLength(60);
            b.Property(l => l.Grund).HasMaxLength(2000);
            b.Ignore(l => l.Abgelehnt);
            b.HasOne<Smartstatistik>().WithMany().HasForeignKey(l => l.SmartstatistikId).OnDelete(DeleteBehavior.SetNull);
            b.HasIndex(l => new { l.Kennung, l.Kennzahl, l.Zeitpunkt });
        });
        mb.Entity<Smartstatistiklaufperson>(b =>
        {
            b.ToTable("SmartstatistiklaufPersonen");
            b.HasKey(p => p.Id);
            b.Property(p => p.Id).ValueGeneratedNever();
            b.Property(p => p.Pseudonym).HasMaxLength(32);
            b.HasOne<Smartstatistiklauf>().WithMany().HasForeignKey(p => p.SmartstatistiklaufId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(p => p.SmartstatistiklaufId);
        });
    }
}

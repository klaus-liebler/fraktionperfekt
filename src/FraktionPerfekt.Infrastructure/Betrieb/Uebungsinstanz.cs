using FraktionPerfekt.Application.Gemeinsam;
using FraktionPerfekt.Infrastructure.Datenbank;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace FraktionPerfekt.Infrastructure.Betrieb;

/// <summary>
/// Übungsinstanz zurücksetzen (aus SchoolCraft „instanzen.ps1“ übertragen): eine frische Datenbank unter einem Zwischennamen aufbauen
/// (Migrationen, dann <paramref name="befuellen"/> – in der Anwendung die Demodaten, mit Datum relativ zu heute) und sie danach gegen die
/// Datenbank der Übungsinstanz tauschen (umbenennen, Sekundenbruchteile). Die laufende Anwendung bleibt dabei an; die Datenbank des
/// Echtbetriebs wird nie berührt.
/// </summary>
public static class Uebungsinstanz
{
    public static async Task NeuAufbauenAsync(IServiceProvider dienste, MandantOptionen uebung, Func<IServiceProvider, Task> befuellen, CancellationToken abbruch = default)
    {
        ArgumentNullException.ThrowIfNull(dienste);
        ArgumentNullException.ThrowIfNull(uebung);
        ArgumentNullException.ThrowIfNull(befuellen);
        if (!uebung.Uebung)
        {
            throw new InvalidOperationException("Zurücksetzen gibt es nur für Übungsinstanzen.");
        }

        NpgsqlConnectionStringBuilder ziel;
        await using (var bereich = dienste.CreateAsyncScope())
        {
            bereich.ServiceProvider.GetRequiredService<MandantAuswahl>().Festlegen(uebung);
            ziel = new NpgsqlConnectionStringBuilder(bereich.ServiceProvider.GetRequiredService<FraktionDbContext>().Database.GetConnectionString());
        }

        var zwischen = $"{ziel.Database}_neu_{Guid.NewGuid():N}"[..Math.Min(63, ziel.Database!.Length + 13)];
        var tempMandant = new MandantOptionen
        {
            Kennung = uebung.Kennung, Name = uebung.Name, Zusatz = uebung.Zusatz, Region = uebung.Region, Logo = uebung.Logo, Absender = uebung.Absender,
            Zeitzone = uebung.Zeitzone, Hosts = uebung.Hosts, Uebung = true,
            Datenbank = new NpgsqlConnectionStringBuilder(ziel.ConnectionString) { Database = zwischen, Pooling = false }.ConnectionString,
        };
        try
        {
            await using (var bereich = dienste.CreateAsyncScope())
            {
                bereich.ServiceProvider.GetRequiredService<MandantAuswahl>().Festlegen(tempMandant);
                await bereich.ServiceProvider.GetRequiredService<FraktionDbContext>().Database.MigrateAsync(abbruch);
                await befuellen(bereich.ServiceProvider);
            }

            await Datenbankverwaltung.LoeschenAsync(ziel, ziel.Database!, abbruch);
            await Datenbankverwaltung.UmbenennenAsync(ziel, zwischen, ziel.Database!, abbruch);
        }
        finally
        {
            await Datenbankverwaltung.LoeschenAsync(ziel, zwischen, CancellationToken.None);
        }
    }
}

using FraktionPerfekt.Application;
using FraktionPerfekt.Domain.Gemeinsam;
using FraktionPerfekt.Domain.Personen;
using FraktionPerfekt.Infrastructure.Datenbank;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FraktionPerfekt.Infrastructure.Tests;

/// <summary>Sortierung nach DIN 5007-2 in SQL über die Collation „DIN5007_2“ (kein gespeicherter Sortierschlüssel) und ihr Index.</summary>
public sealed class Din5007Tests
{
    [Fact]
    public async Task Personenliste_sortiert_in_SQL_nach_DIN_5007_2_ueber_den_Index()
    {
        await using var u = await TestUmgebung.ErzeugenAsync();
        await u.InAsync(async d =>
        {
            var s = d.GetRequiredService<IStammdatenSpeicher>();
            var jetzt = u.Uhr.GetUtcNow();
            s.Hinzufuegen(new Person("Anna", "Berg", null, null, jetzt, vorsatz: "von", gueltigAb: new DateOnly(2025, 1, 1)));
            s.Hinzufuegen(new Person("Jens", "Bärmann", null, null, jetzt, gueltigAb: new DateOnly(2025, 1, 1)));
            s.Hinzufuegen(new Person("Carl", "baer", null, null, jetzt, gueltigAb: new DateOnly(2025, 1, 1)));
            s.Hinzufuegen(new Person("Alfons", "Schulze Höping Pellengahr", null, null, jetzt, gueltigAb: new DateOnly(2025, 1, 1)));
            await s.SpeichernAsync();
        });

        var namen = (await u.InAsync(d => d.GetRequiredService<IStammdatenSpeicher>().PersonenAsync())).Select(p => p.Anzeigename).ToList();
        var b = namen.Where(n => n is "Carl baer" or "Jens Bärmann" or "Anna von Berg").ToList();
        b.ShouldBe(["Carl baer", "Jens Bärmann", "Anna von Berg"]);   // baer < baermann < berg; „von Berg“ unter B
        namen.IndexOf("Alfons Schulze Höping Pellengahr").ShouldBeGreaterThan(namen.IndexOf("Anna von Berg"));   // mehrteilig, kein Vorsatz

        // Abfrageplan: die Liste kann den Index mit der Collation nutzen und braucht dann nicht extra zu sortieren
        // (bei wenigen Zeilen wählt PostgreSQL sonst den sequentiellen Scan – deshalb hier abgeschaltet).
        var plan = await u.InAsync(async d =>
        {
            var db = d.GetRequiredService<FraktionDbContext>();
            await db.Database.OpenConnectionAsync();
            await using var cmd = db.Database.GetDbConnection().CreateCommand();
            cmd.CommandText = """
                SET enable_seqscan = off;
                EXPLAIN SELECT "PersonId" FROM "PersonNamen" ORDER BY "Nachname", "Vorname", "Namensvorsatz"
                """;
            var zeilen = new List<string>();
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
            {
                zeilen.Add(r.GetString(0));
            }

            return string.Join(" | ", zeilen);
        });
        plan.ShouldContain("IX_PersonNamen_DIN5007");
        plan.ShouldNotContain("Sort");
    }

    /// <summary>
    /// Die Collation ist eine ICU-Collation des Servers (de-DE, Telefonbuch): Anders als früher in SQLite kennen sie auch psql, pg_dump und
    /// andere Werkzeuge – Lesen, Sortieren und Schreiben gehen dort ebenso.
    /// </summary>
    [Fact]
    public async Task Collation_ist_ICU_Telefonbuch_und_jedem_Werkzeug_bekannt()
    {
        await using var u = await TestUmgebung.ErzeugenAsync();
        await using var c = new Npgsql.NpgsqlConnection(new Npgsql.NpgsqlConnectionStringBuilder(u.Verbindung) { Pooling = false }.ConnectionString);
        await c.OpenAsync(TestContext.Current.CancellationToken);
        await using var cmd = new Npgsql.NpgsqlCommand(
            """SELECT collprovider::text || ' ' || colllocale FROM pg_collation WHERE collname = 'DIN5007_2'""", c);
        (await cmd.ExecuteScalarAsync(TestContext.Current.CancellationToken))?.ToString().ShouldBe("i de-DE-u-co-phonebk");
        cmd.CommandText = """SELECT string_agg(n, ',' ORDER BY n COLLATE "DIN5007_2") FROM unnest(ARRAY['Berg', 'Bärmann', 'baer', 'Bach']) AS n""";
        (await cmd.ExecuteScalarAsync(TestContext.Current.CancellationToken))?.ToString().ShouldBe("Bach,baer,Bärmann,Berg");
        _ = Erfassung.System;
    }
}

/// <summary>Datenbank-Regel 3: Ein Speichervorgang ist ein Änderungsvorgang; er verweist auf den Protokolleintrag desselben Speicherns.</summary>
public sealed class AenderungsvorgangTests
{
    [Fact]
    public async Task Eine_Aenderung_ist_ein_Vorgang_mit_Verweis_aufs_Protokoll()
    {
        await using var u = await TestUmgebung.ErzeugenAsync(mitDemodaten: true);
        var liz = await u.AnmeldenAsync("lkuehlert");
        var heute = FraktionPerfekt.Application.Gemeinsam.Ortszeit.Heute(u.Uhr);
        await u.InAsync(d => d.GetRequiredService<FraktionPerfekt.Application.Stammdaten.StammdatenDienst>()
            .RufnummerSpeichernAsync(liz.Id, null, RufnummerArt.Mobil, "+49 151 0000077", Messagingdienst.Anruf, false, true, heute, false, "neue Nummer"));
        await u.InAsync(async d =>
        {
            var db = d.GetRequiredService<FraktionDbContext>();
            var nummer = await db.Set<Rufnummer>().Where(r => r.Nummer == "+49 151 0000077").SingleAsync();
            nummer.Vorgang.Grund.ShouldBe("neue Nummer");
            nummer.Vorgang.ProtokollId.ShouldNotBeNull();
            var eintrag = await db.Protokoll.SingleAsync(p => p.Id == nummer.Vorgang.ProtokollId);
            eintrag.Aktion.ShouldBe("Person.KontaktGeaendert");
            (await db.Set<Erfassung>().CountAsync(e => e.ProtokollId == eintrag.Id)).ShouldBe(1);
        });
    }
}

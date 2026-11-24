using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FraktionPerfekt.Infrastructure.Datenbank.Migrationen;

/// <inheritdoc />
public partial class _20261124231606_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:CollationDefinition:DIN5007_2", "de-DE-u-co-phonebk,de-DE-u-co-phonebk,icu,True")
            .Annotation("Npgsql:CollationSchemasResolved", true);

        migrationBuilder.CreateTable(
            name: "Aenderungsvorgaenge",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Am = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Von = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Art = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Grund = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                ProtokollId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Aenderungsvorgaenge", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Aenderungsvorschlaege",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                AntragId = table.Column<Guid>(type: "uuid", nullable: false),
                Fassung = table.Column<int>(type: "integer", nullable: false),
                PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                Alt = table.Column<string>(type: "text", nullable: false),
                Neu = table.Column<string>(type: "text", nullable: false),
                Begruendung = table.Column<string>(type: "text", nullable: true),
                Am = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                EntschiedenVonPersonId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Aenderungsvorschlaege", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Amtszeiten",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                Amt = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Bezeichnung = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                GremiumId = table.Column<Guid>(type: "uuid", nullable: true),
                Von = table.Column<DateOnly>(type: "date", nullable: false),
                Bis = table.Column<DateOnly>(type: "date", nullable: true),
                WahlId = table.Column<Guid>(type: "uuid", nullable: false),
                NeuwahlErinnertAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Amtszeiten", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Anfragen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Titel = table.Column<string>(type: "text", nullable: false),
                Text = table.Column<string>(type: "text", nullable: false),
                AutorPersonId = table.Column<Guid>(type: "uuid", nullable: false),
                GremiumId = table.Column<Guid>(type: "uuid", nullable: true),
                Thema = table.Column<string>(type: "text", nullable: true),
                Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                ErstelltAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                EingereichtAm = table.Column<DateOnly>(type: "date", nullable: true),
                FristBis = table.Column<DateOnly>(type: "date", nullable: true),
                Antwort = table.Column<string>(type: "text", nullable: true),
                BeantwortetAm = table.Column<DateOnly>(type: "date", nullable: true),
                ErinnertAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Anfragen", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Antraege",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Nummer = table.Column<string>(type: "text", nullable: true),
                Titel = table.Column<string>(type: "text", nullable: false),
                Thema = table.Column<string>(type: "text", nullable: true),
                Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                AutorPersonId = table.Column<Guid>(type: "uuid", nullable: false),
                ZielGremiumId = table.Column<Guid>(type: "uuid", nullable: true),
                SitzungTerminId = table.Column<Guid>(type: "uuid", nullable: true),
                AbstimmungId = table.Column<Guid>(type: "uuid", nullable: true),
                ErstelltAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                GeaendertAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                EingereichtAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                Vermerk = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Antraege", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "AntragFassungen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                AntragId = table.Column<Guid>(type: "uuid", nullable: false),
                Nummer = table.Column<int>(type: "integer", nullable: false),
                Text = table.Column<string>(type: "text", nullable: false),
                PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                Am = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Notiz = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AntragFassungen", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "AntragKommentare",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                AntragId = table.Column<Guid>(type: "uuid", nullable: false),
                Fassung = table.Column<int>(type: "integer", nullable: false),
                PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                Zitat = table.Column<string>(type: "text", nullable: true),
                Text = table.Column<string>(type: "text", nullable: false),
                Am = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Erledigt = table.Column<bool>(type: "boolean", nullable: false),
                ZurueckgezogenAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                Korrekturgrund = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AntragKommentare", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Aufgaben",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Titel = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                Beschreibung = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                Zustaendig = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                ZugewiesenPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                Anlass = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                AnlassId = table.Column<Guid>(type: "uuid", nullable: false),
                Ziel = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                Thema = table.Column<string>(type: "text", nullable: true),
                ErstelltAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                FaelligAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                ErledigtAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                ErledigtVonPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                Vermerk = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                ErinnertAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Aufgaben", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Auslagen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                Kasse = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Datum = table.Column<DateOnly>(type: "date", nullable: false),
                Betrag = table.Column<decimal>(type: "numeric", nullable: false),
                Zweck = table.Column<string>(type: "text", nullable: false),
                PostenId = table.Column<Guid>(type: "uuid", nullable: true),
                EingereichtAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                BelegSchluessel = table.Column<string>(type: "text", nullable: true),
                BelegName = table.Column<string>(type: "text", nullable: true),
                BelegTyp = table.Column<string>(type: "text", nullable: true),
                Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                EntschiedenVonPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                Vermerk = table.Column<string>(type: "text", nullable: true),
                AusgezahltAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Auslagen", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "BeamerZugaenge",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                SitzungId = table.Column<Guid>(type: "uuid", nullable: false),
                TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                ErstelltVonPersonId = table.Column<Guid>(type: "uuid", nullable: false),
                ErstelltAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                GueltigBis = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                GesperrtAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BeamerZugaenge", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Beschluesse",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Quelle = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Datum = table.Column<DateOnly>(type: "date", nullable: false),
                Titel = table.Column<string>(type: "text", nullable: false),
                Text = table.Column<string>(type: "text", nullable: false),
                Ergebnis = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Ja = table.Column<int>(type: "integer", nullable: false),
                Nein = table.Column<int>(type: "integer", nullable: false),
                Enthaltung = table.Column<int>(type: "integer", nullable: false),
                SitzungId = table.Column<Guid>(type: "uuid", nullable: true),
                TopId = table.Column<Guid>(type: "uuid", nullable: true),
                GremiumId = table.Column<Guid>(type: "uuid", nullable: true),
                AntragId = table.Column<Guid>(type: "uuid", nullable: true),
                RisId = table.Column<string>(type: "text", nullable: true),
                UmfrageId = table.Column<Guid>(type: "uuid", nullable: true),
                ErfasstVonPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                ErfasstAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                ZurueckgezogenAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                Korrekturgrund = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Beschluesse", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Besetzungsanfragen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TerminId = table.Column<Guid>(type: "uuid", nullable: false),
                Plaetze = table.Column<int>(type: "integer", nullable: false),
                Frist = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Modus = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                ErstelltVonPersonId = table.Column<Guid>(type: "uuid", nullable: false),
                ErstelltAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Hinweis = table.Column<string>(type: "text", nullable: true),
                Bericht = table.Column<string>(type: "text", nullable: true),
                BerichtVonPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                BerichtAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Besetzungsanfragen", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Besetzungsmeldungen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                AnfrageId = table.Column<Guid>(type: "uuid", nullable: false),
                PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                Am = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Besetzungsmeldungen", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Bilder",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Schluessel = table.Column<string>(type: "text", nullable: false),
                OriginalName = table.Column<string>(type: "text", nullable: false),
                Typ = table.Column<string>(type: "text", nullable: false),
                Groesse = table.Column<long>(type: "bigint", nullable: false),
                Breite = table.Column<int>(type: "integer", nullable: false),
                Hoehe = table.Column<int>(type: "integer", nullable: false),
                Sha256 = table.Column<string>(type: "text", nullable: false),
                HochgeladenVonPersonId = table.Column<Guid>(type: "uuid", nullable: false),
                Am = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                GeloeschtAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Bilder", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "BildVerwendungen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                BildId = table.Column<Guid>(type: "uuid", nullable: false),
                BezugArt = table.Column<string>(type: "text", nullable: false),
                BezugId = table.Column<Guid>(type: "uuid", nullable: false),
                Am = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BildVerwendungen", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Buchungen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                RessourceId = table.Column<Guid>(type: "uuid", nullable: false),
                PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                Von = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Bis = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Zweck = table.Column<string>(type: "text", nullable: false),
                TerminId = table.Column<Guid>(type: "uuid", nullable: true),
                Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                ErstelltAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                EntschiedenVonPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                Vermerk = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Buchungen", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Buergeranliegen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Betreff = table.Column<string>(type: "text", nullable: false),
                Text = table.Column<string>(type: "text", nullable: false),
                Name = table.Column<string>(type: "text", nullable: false),
                Kontaktweg = table.Column<string>(type: "text", nullable: true),
                Kanal = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Thema = table.Column<string>(type: "text", nullable: true),
                Eingang = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                ZugewiesenPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                Antwort = table.Column<string>(type: "text", nullable: true),
                ErledigtAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                Anonymisiert = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Buergeranliegen", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Dateien",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Ordner = table.Column<string>(type: "text", nullable: false),
                Name = table.Column<string>(type: "text", nullable: false),
                Typ = table.Column<string>(type: "text", nullable: false),
                Groesse = table.Column<long>(type: "bigint", nullable: false),
                Schluessel = table.Column<string>(type: "text", nullable: false),
                Sha256 = table.Column<string>(type: "text", nullable: false),
                HochgeladenVonPersonId = table.Column<Guid>(type: "uuid", nullable: false),
                Am = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                GremiumId = table.Column<Guid>(type: "uuid", nullable: true),
                Vertraulich = table.Column<bool>(type: "boolean", nullable: false),
                BezugArt = table.Column<string>(type: "text", nullable: true),
                BezugId = table.Column<Guid>(type: "uuid", nullable: true),
                GeloeschtAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Dateien", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Gremien",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Art = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Sortierung = table.Column<int>(type: "integer", nullable: false),
                RisId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Gremien", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Haushaltsposten",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Kasse = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Jahr = table.Column<int>(type: "integer", nullable: false),
                Bezeichnung = table.Column<string>(type: "text", nullable: false),
                Ansatz = table.Column<decimal>(type: "numeric", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Haushaltsposten", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Impressum",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Text = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true),
                GeaendertAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                GeaendertVonPersonId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Impressum", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Kampagnen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Beschreibung = table.Column<string>(type: "text", nullable: true),
                Beginn = table.Column<DateOnly>(type: "date", nullable: true),
                Ende = table.Column<DateOnly>(type: "date", nullable: true),
                Wahltag = table.Column<DateOnly>(type: "date", nullable: true),
                Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                AngelegtVonPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                AngelegtAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Kampagnen", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Kandidaturen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WahlId = table.Column<Guid>(type: "uuid", nullable: false),
                PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                VorgeschlagenVonPersonId = table.Column<Guid>(type: "uuid", nullable: false),
                Am = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ZurueckgezogenAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Kandidaturen", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Kassenbuchungen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Kasse = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Datum = table.Column<DateOnly>(type: "date", nullable: false),
                Einnahme = table.Column<bool>(type: "boolean", nullable: false),
                Betrag = table.Column<decimal>(type: "numeric", nullable: false),
                PostenId = table.Column<Guid>(type: "uuid", nullable: true),
                Text = table.Column<string>(type: "text", nullable: false),
                ErfasstVonPersonId = table.Column<Guid>(type: "uuid", nullable: false),
                ErfasstAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Quelle = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                QuelleId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Kassenbuchungen", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Kommentare",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Dokument = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Abschnitt = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                AbschnittTitel = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                Text = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                VerfasstVonPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                Am = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                AntwortAuf = table.Column<Guid>(type: "uuid", nullable: true),
                Erledigt = table.Column<bool>(type: "boolean", nullable: false),
                ErledigtVonPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                ErledigtAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Kommentare", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Kontakte",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "text", nullable: false),
                Organisation = table.Column<string>(type: "text", nullable: true),
                Funktion = table.Column<string>(type: "text", nullable: true),
                EMail = table.Column<string>(type: "text", nullable: true),
                Telefon = table.Column<string>(type: "text", nullable: true),
                Themen = table.Column<string>(type: "text", nullable: true),
                Notiz = table.Column<string>(type: "text", nullable: true),
                AngelegtVonPersonId = table.Column<Guid>(type: "uuid", nullable: false),
                AngelegtAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                GeaendertAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Kontakte", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Personen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Benutzerkennung = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                RisId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                AngelegtAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Personen", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Postausgang",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Kanal = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Empfaenger = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                EmpfaengerAnzeige = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Betreff = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                Inhalt = table.Column<string>(type: "text", nullable: false),
                Link = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                Aktion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                PersonId = table.Column<Guid>(type: "uuid", nullable: true),
                ErstelltAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                AusgeloestVon = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Versuche = table.Column<int>(type: "integer", nullable: false),
                ZugestelltAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                Rueckmeldung = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                Fehler = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Postausgang", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Presseartikel",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Medium = table.Column<string>(type: "text", nullable: false),
                Titel = table.Column<string>(type: "text", nullable: false),
                Datum = table.Column<DateOnly>(type: "date", nullable: false),
                Link = table.Column<string>(type: "text", nullable: true),
                Zusammenfassung = table.Column<string>(type: "text", nullable: true),
                Thema = table.Column<string>(type: "text", nullable: true),
                Tonlage = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                PressemitteilungId = table.Column<Guid>(type: "uuid", nullable: true),
                ErfasstVonPersonId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Presseartikel", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Pressemitteilungen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Titel = table.Column<string>(type: "text", nullable: false),
                Text = table.Column<string>(type: "text", nullable: false),
                GeplantAm = table.Column<DateOnly>(type: "date", nullable: true),
                Thema = table.Column<string>(type: "text", nullable: true),
                AutorPersonId = table.Column<Guid>(type: "uuid", nullable: false),
                ErstelltAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                GeaendertAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                FreigegebenVonPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                FreigegebenAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                VeroeffentlichtAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Pressemitteilungen", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Protokoll",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Zeitpunkt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                BenutzerKennung = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Benutzer = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Rolle = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                Aktion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                ObjektTyp = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                ObjektId = table.Column<Guid>(type: "uuid", nullable: true),
                Beschreibung = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                Erfolgreich = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Protokoll", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "PushAbos",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                Endpunkt = table.Column<string>(type: "text", nullable: false),
                P256dh = table.Column<string>(type: "text", nullable: false),
                Auth = table.Column<string>(type: "text", nullable: false),
                Geraet = table.Column<string>(type: "text", nullable: true),
                ErstelltAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ZuletztZugestelltAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PushAbos", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Ressourcen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "text", nullable: false),
                Art = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Beschreibung = table.Column<string>(type: "text", nullable: true),
                FreigabeNoetig = table.Column<bool>(type: "boolean", nullable: false),
                Aktiv = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Ressourcen", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Rundschreiben",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Betreff = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                Text = table.Column<string>(type: "character varying(20000)", maxLength: 20000, nullable: false),
                Gestaltung = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Anredestil = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Sammelanrede = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Kreis = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                ErstelltVonPersonId = table.Column<Guid>(type: "uuid", nullable: false),
                ErstelltAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                VorlageId = table.Column<Guid>(type: "uuid", nullable: true),
                VersandtAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                Empfaenger = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Rundschreiben", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Sitzungen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TerminId = table.Column<Guid>(type: "uuid", nullable: false),
                Art = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Vorlage = table.Column<string>(type: "text", nullable: false),
                Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                TopAnmeldungBis = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                LeitungPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                ProtokollPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                AngelegtAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                EingeladenAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                BegonnenAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                BeendetAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                FreigegebenAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                FreigegebenVonPersonId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Sitzungen", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Sitzungsanwesenheiten",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                SitzungId = table.Column<Guid>(type: "uuid", nullable: false),
                PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Sitzungsanwesenheiten", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Spenden",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Kasse = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Datum = table.Column<DateOnly>(type: "date", nullable: false),
                Spender = table.Column<string>(type: "text", nullable: true),
                Anschrift = table.Column<string>(type: "text", nullable: true),
                Betrag = table.Column<decimal>(type: "numeric", nullable: false),
                Zweck = table.Column<string>(type: "text", nullable: false),
                ErfasstVonPersonId = table.Column<Guid>(type: "uuid", nullable: false),
                QuittungAm = table.Column<DateOnly>(type: "date", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Spenden", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Stimmberechtigungen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UmfrageId = table.Column<Guid>(type: "uuid", nullable: false),
                PersonId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Stimmberechtigungen", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Stimmen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UmfrageId = table.Column<Guid>(type: "uuid", nullable: false),
                OptionId = table.Column<Guid>(type: "uuid", nullable: false),
                PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                Am = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Stimmen", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Stimmvermerke",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UmfrageId = table.Column<Guid>(type: "uuid", nullable: false),
                PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                Am = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Stimmvermerke", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Stimmzettel",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UmfrageId = table.Column<Guid>(type: "uuid", nullable: false),
                OptionId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Stimmzettel", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "TerminErinnerungen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TerminId = table.Column<Guid>(type: "uuid", nullable: false),
                PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                Am = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TerminErinnerungen", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Themenpaten",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Politikfeld = table.Column<string>(type: "text", nullable: false),
                PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                VertretungPersonId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Themenpaten", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "TodoVorlagen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TodoVorlagen", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Tops",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                SitzungId = table.Column<Guid>(type: "uuid", nullable: false),
                Position = table.Column<int>(type: "integer", nullable: false),
                Titel = table.Column<string>(type: "text", nullable: false),
                Beschreibung = table.Column<string>(type: "text", nullable: true),
                Fest = table.Column<bool>(type: "boolean", nullable: false),
                AngemeldetVonPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                AngelegtAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                AntragId = table.Column<Guid>(type: "uuid", nullable: true),
                VertagtAusTopId = table.Column<Guid>(type: "uuid", nullable: true),
                UebernommenInSitzungId = table.Column<Guid>(type: "uuid", nullable: true),
                ZusammengelegtMitTopId = table.Column<Guid>(type: "uuid", nullable: true),
                Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Notiz = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Tops", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Umfragen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Titel = table.Column<string>(type: "text", nullable: false),
                Beschreibung = table.Column<string>(type: "text", nullable: true),
                Art = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Frist = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                QuorumProzent = table.Column<int>(type: "integer", nullable: false),
                Mehrfachauswahl = table.Column<bool>(type: "boolean", nullable: false),
                Berechtigte = table.Column<int>(type: "integer", nullable: false),
                ErstelltVonPersonId = table.Column<Guid>(type: "uuid", nullable: false),
                ErstelltAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                AntragId = table.Column<Guid>(type: "uuid", nullable: true),
                Geheim = table.Column<bool>(type: "boolean", nullable: false),
                WahlId = table.Column<Guid>(type: "uuid", nullable: true),
                TopId = table.Column<Guid>(type: "uuid", nullable: true),
                Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                AbgeschlossenAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                Ergebnis = table.Column<string>(type: "text", nullable: true),
                GewinnerOptionId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Umfragen", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "UmfrageOptionen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UmfrageId = table.Column<Guid>(type: "uuid", nullable: false),
                Position = table.Column<int>(type: "integer", nullable: false),
                Text = table.Column<string>(type: "text", nullable: false),
                Zeitpunkt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                KandidatPersonId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UmfrageOptionen", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Wahlen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Amt = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Bezeichnung = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                GremiumId = table.Column<Guid>(type: "uuid", nullable: true),
                Titel = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                AmtAb = table.Column<DateOnly>(type: "date", nullable: false),
                AmtBis = table.Column<DateOnly>(type: "date", nullable: true),
                Geheim = table.Column<bool>(type: "boolean", nullable: false),
                ErstelltVonPersonId = table.Column<Guid>(type: "uuid", nullable: false),
                ErstelltAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                GewaehltPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                Ergebnis = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                AngenommenAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Wahlen", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "WikiSeiten",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Bereich = table.Column<string>(type: "text", nullable: false),
                Titel = table.Column<string>(type: "text", nullable: false),
                GremiumId = table.Column<Guid>(type: "uuid", nullable: true),
                Vertraulich = table.Column<bool>(type: "boolean", nullable: false),
                ErstelltAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Archiviert = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_WikiSeiten", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "WikiVersionen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                SeiteId = table.Column<Guid>(type: "uuid", nullable: false),
                Nummer = table.Column<int>(type: "integer", nullable: false),
                Text = table.Column<string>(type: "text", nullable: false),
                PersonId = table.Column<Guid>(type: "uuid", nullable: true),
                Kommentar = table.Column<string>(type: "text", nullable: true),
                Am = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                VorschlagId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_WikiVersionen", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "WikiVorschlaege",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                SeiteId = table.Column<Guid>(type: "uuid", nullable: false),
                BasisVersion = table.Column<int>(type: "integer", nullable: false),
                Art = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Begruendung = table.Column<string>(type: "text", nullable: false),
                Vorher = table.Column<string>(type: "text", nullable: false),
                Nachher = table.Column<string>(type: "text", nullable: true),
                Quelle = table.Column<string>(type: "text", nullable: false),
                Am = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                EntschiedenVonPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                EntschiedenAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_WikiVorschlaege", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "GremiumVersionen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                Kurzname = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                Aktiv = table.Column<bool>(type: "boolean", nullable: false),
                GremiumId = table.Column<Guid>(type: "uuid", nullable: false),
                GueltigVon = table.Column<DateOnly>(type: "date", nullable: false),
                GueltigBis = table.Column<DateOnly>(type: "date", nullable: false),
                VorgangId = table.Column<Guid>(type: "uuid", nullable: false),
                ErsetztAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GremiumVersionen", x => x.Id);
                table.ForeignKey(
                    name: "FK_GremiumVersionen_Aenderungsvorgaenge_VorgangId",
                    column: x => x.VorgangId,
                    principalTable: "Aenderungsvorgaenge",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_GremiumVersionen_Gremien_GremiumId",
                    column: x => x.GremiumId,
                    principalTable: "Gremien",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Gebiete",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                KampagneId = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "text", nullable: false),
                Art = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Beschreibung = table.Column<string>(type: "text", nullable: true),
                Breite = table.Column<double>(type: "double precision", nullable: true),
                Laenge = table.Column<double>(type: "double precision", nullable: true),
                Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                ZugeteiltPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                ErledigtAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                Vermerk = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Gebiete", x => x.Id);
                table.ForeignKey(
                    name: "FK_Gebiete_Kampagnen_KampagneId",
                    column: x => x.KampagneId,
                    principalTable: "Kampagnen",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Plakate",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                KampagneId = table.Column<Guid>(type: "uuid", nullable: false),
                Breite = table.Column<double>(type: "double precision", nullable: false),
                Laenge = table.Column<double>(type: "double precision", nullable: false),
                Standort = table.Column<string>(type: "text", nullable: false),
                Art = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Motiv = table.Column<string>(type: "text", nullable: true),
                Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                FotoSchluessel = table.Column<string>(type: "text", nullable: true),
                FotoTyp = table.Column<string>(type: "text", nullable: true),
                ErfasstVonPersonId = table.Column<Guid>(type: "uuid", nullable: false),
                ErfasstAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                GeaendertVonPersonId = table.Column<Guid>(type: "uuid", nullable: false),
                GeaendertAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Plakate", x => x.Id);
                table.ForeignKey(
                    name: "FK_Plakate_Kampagnen_KampagneId",
                    column: x => x.KampagneId,
                    principalTable: "Kampagnen",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Termine",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Titel = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                Art = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Beginn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Ende = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Ort = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                Beschreibung = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                GremiumId = table.Column<Guid>(type: "uuid", nullable: true),
                RisId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                KampagneId = table.Column<Guid>(type: "uuid", nullable: true),
                Plaetze = table.Column<int>(type: "integer", nullable: true),
                Abgesagt = table.Column<bool>(type: "boolean", nullable: false),
                AngelegtVonPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                AngelegtAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Termine", x => x.Id);
                table.ForeignKey(
                    name: "FK_Termine_Gremien_GremiumId",
                    column: x => x.GremiumId,
                    principalTable: "Gremien",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Termine_Kampagnen_KampagneId",
                    column: x => x.KampagneId,
                    principalTable: "Kampagnen",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Abwesenheiten",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                Von = table.Column<DateOnly>(type: "date", nullable: false),
                Bis = table.Column<DateOnly>(type: "date", nullable: false),
                Grund = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                ErfasstAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ZurueckgezogenAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Abwesenheiten", x => x.Id);
                table.ForeignKey(
                    name: "FK_Abwesenheiten_Personen_PersonId",
                    column: x => x.PersonId,
                    principalTable: "Personen",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "KalenderAbos",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                ErstelltAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                WiderrufenAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                ZuletztAbgerufenAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_KalenderAbos", x => x.Id);
                table.ForeignKey(
                    name: "FK_KalenderAbos_Personen_PersonId",
                    column: x => x.PersonId,
                    principalTable: "Personen",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Mitgliedschaften",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                GremiumId = table.Column<Guid>(type: "uuid", nullable: false),
                RisId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Mitgliedschaften", x => x.Id);
                table.ForeignKey(
                    name: "FK_Mitgliedschaften_Gremien_GremiumId",
                    column: x => x.GremiumId,
                    principalTable: "Gremien",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Mitgliedschaften_Personen_PersonId",
                    column: x => x.PersonId,
                    principalTable: "Personen",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "PersonAdressen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                AdressId = table.Column<Guid>(type: "uuid", nullable: false),
                Bereich = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Zusatz = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Strasse = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Postleitzahl = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                Ort = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Bevorzugt = table.Column<bool>(type: "boolean", nullable: false),
                PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                GueltigVon = table.Column<DateOnly>(type: "date", nullable: false),
                GueltigBis = table.Column<DateOnly>(type: "date", nullable: false),
                VorgangId = table.Column<Guid>(type: "uuid", nullable: false),
                ErsetztAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PersonAdressen", x => x.Id);
                table.ForeignKey(
                    name: "FK_PersonAdressen_Aenderungsvorgaenge_VorgangId",
                    column: x => x.VorgangId,
                    principalTable: "Aenderungsvorgaenge",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_PersonAdressen_Personen_PersonId",
                    column: x => x.PersonId,
                    principalTable: "Personen",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "PersonEinwilligungen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Zweck = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Erteilt = table.Column<bool>(type: "boolean", nullable: false),
                PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                GueltigVon = table.Column<DateOnly>(type: "date", nullable: false),
                GueltigBis = table.Column<DateOnly>(type: "date", nullable: false),
                VorgangId = table.Column<Guid>(type: "uuid", nullable: false),
                ErsetztAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PersonEinwilligungen", x => x.Id);
                table.ForeignKey(
                    name: "FK_PersonEinwilligungen_Aenderungsvorgaenge_VorgangId",
                    column: x => x.VorgangId,
                    principalTable: "Aenderungsvorgaenge",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_PersonEinwilligungen_Personen_PersonId",
                    column: x => x.PersonId,
                    principalTable: "Personen",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "PersonEMails",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                AdressId = table.Column<Guid>(type: "uuid", nullable: false),
                Bereich = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Adresse = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                Bevorzugt = table.Column<bool>(type: "boolean", nullable: false),
                PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                GueltigVon = table.Column<DateOnly>(type: "date", nullable: false),
                GueltigBis = table.Column<DateOnly>(type: "date", nullable: false),
                VorgangId = table.Column<Guid>(type: "uuid", nullable: false),
                ErsetztAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PersonEMails", x => x.Id);
                table.ForeignKey(
                    name: "FK_PersonEMails_Aenderungsvorgaenge_VorgangId",
                    column: x => x.VorgangId,
                    principalTable: "Aenderungsvorgaenge",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_PersonEMails_Personen_PersonId",
                    column: x => x.PersonId,
                    principalTable: "Personen",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "PersonMerkmale",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Art = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Inhalt = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                GueltigVon = table.Column<DateOnly>(type: "date", nullable: false),
                GueltigBis = table.Column<DateOnly>(type: "date", nullable: false),
                VorgangId = table.Column<Guid>(type: "uuid", nullable: false),
                ErsetztAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PersonMerkmale", x => x.Id);
                table.ForeignKey(
                    name: "FK_PersonMerkmale_Aenderungsvorgaenge_VorgangId",
                    column: x => x.VorgangId,
                    principalTable: "Aenderungsvorgaenge",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_PersonMerkmale_Personen_PersonId",
                    column: x => x.PersonId,
                    principalTable: "Personen",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "PersonNamen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Vorname = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, collation: "DIN5007_2"),
                Nachname = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, collation: "DIN5007_2"),
                Namensvorsatz = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true, collation: "DIN5007_2"),
                Namenszusatz = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                NurEinName = table.Column<bool>(type: "boolean", nullable: false),
                PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                GueltigVon = table.Column<DateOnly>(type: "date", nullable: false),
                GueltigBis = table.Column<DateOnly>(type: "date", nullable: false),
                VorgangId = table.Column<Guid>(type: "uuid", nullable: false),
                ErsetztAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PersonNamen", x => x.Id);
                table.ForeignKey(
                    name: "FK_PersonNamen_Aenderungsvorgaenge_VorgangId",
                    column: x => x.VorgangId,
                    principalTable: "Aenderungsvorgaenge",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_PersonNamen_Personen_PersonId",
                    column: x => x.PersonId,
                    principalTable: "Personen",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "PersonRollen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Rolle = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                GueltigVon = table.Column<DateOnly>(type: "date", nullable: false),
                GueltigBis = table.Column<DateOnly>(type: "date", nullable: false),
                VorgangId = table.Column<Guid>(type: "uuid", nullable: false),
                ErsetztAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PersonRollen", x => x.Id);
                table.ForeignKey(
                    name: "FK_PersonRollen_Aenderungsvorgaenge_VorgangId",
                    column: x => x.VorgangId,
                    principalTable: "Aenderungsvorgaenge",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_PersonRollen_Personen_PersonId",
                    column: x => x.PersonId,
                    principalTable: "Personen",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "PersonRufnummern",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                NummerId = table.Column<Guid>(type: "uuid", nullable: false),
                Art = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Nummer = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Dienste = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Einwilligung = table.Column<bool>(type: "boolean", nullable: false),
                Bevorzugt = table.Column<bool>(type: "boolean", nullable: false),
                PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                GueltigVon = table.Column<DateOnly>(type: "date", nullable: false),
                GueltigBis = table.Column<DateOnly>(type: "date", nullable: false),
                VorgangId = table.Column<Guid>(type: "uuid", nullable: false),
                ErsetztAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PersonRufnummern", x => x.Id);
                table.ForeignKey(
                    name: "FK_PersonRufnummern_Aenderungsvorgaenge_VorgangId",
                    column: x => x.VorgangId,
                    principalTable: "Aenderungsvorgaenge",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_PersonRufnummern_Personen_PersonId",
                    column: x => x.PersonId,
                    principalTable: "Personen",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "TodoVorlagenPunkte",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                VorlageId = table.Column<Guid>(type: "uuid", nullable: false),
                Position = table.Column<int>(type: "integer", nullable: false),
                Text = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TodoVorlagenPunkte", x => x.Id);
                table.ForeignKey(
                    name: "FK_TodoVorlagenPunkte_TodoVorlagen_VorlageId",
                    column: x => x.VorlageId,
                    principalTable: "TodoVorlagen",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Teilnahmen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TerminId = table.Column<Guid>(type: "uuid", nullable: false),
                PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                VertrittPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                GeantwortetAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Teilnahmen", x => x.Id);
                table.ForeignKey(
                    name: "FK_Teilnahmen_Personen_PersonId",
                    column: x => x.PersonId,
                    principalTable: "Personen",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Teilnahmen_Termine_TerminId",
                    column: x => x.TerminId,
                    principalTable: "Termine",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "TerminTodos",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TerminId = table.Column<Guid>(type: "uuid", nullable: false),
                Position = table.Column<int>(type: "integer", nullable: false),
                Text = table.Column<string>(type: "text", nullable: false),
                ZustaendigPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                ErledigtVonPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                ErledigtAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TerminTodos", x => x.Id);
                table.ForeignKey(
                    name: "FK_TerminTodos_Termine_TerminId",
                    column: x => x.TerminId,
                    principalTable: "Termine",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Tickets",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                KampagneId = table.Column<Guid>(type: "uuid", nullable: false),
                Nummer = table.Column<int>(type: "integer", nullable: false),
                Titel = table.Column<string>(type: "text", nullable: false),
                Beschreibung = table.Column<string>(type: "text", nullable: true),
                Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Prioritaet = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                ZustaendigPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                Faellig = table.Column<DateOnly>(type: "date", nullable: true),
                GebietId = table.Column<Guid>(type: "uuid", nullable: true),
                PlakatId = table.Column<Guid>(type: "uuid", nullable: true),
                TerminId = table.Column<Guid>(type: "uuid", nullable: true),
                ErstelltVonPersonId = table.Column<Guid>(type: "uuid", nullable: false),
                ErstelltAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                GeaendertAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Tickets", x => x.Id);
                table.ForeignKey(
                    name: "FK_Tickets_Gebiete_GebietId",
                    column: x => x.GebietId,
                    principalTable: "Gebiete",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Tickets_Kampagnen_KampagneId",
                    column: x => x.KampagneId,
                    principalTable: "Kampagnen",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Tickets_Plakate_PlakatId",
                    column: x => x.PlakatId,
                    principalTable: "Plakate",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Tickets_Termine_TerminId",
                    column: x => x.TerminId,
                    principalTable: "Termine",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Vertretungsfaelle",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TerminId = table.Column<Guid>(type: "uuid", nullable: false),
                GremiumId = table.Column<Guid>(type: "uuid", nullable: false),
                VertretenePersonId = table.Column<Guid>(type: "uuid", nullable: false),
                AbwesenheitId = table.Column<Guid>(type: "uuid", nullable: true),
                Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                VertreterPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                ErstelltAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                AbgeschlossenAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Vertretungsfaelle", x => x.Id);
                table.ForeignKey(
                    name: "FK_Vertretungsfaelle_Termine_TerminId",
                    column: x => x.TerminId,
                    principalTable: "Termine",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "MitgliedschaftsVersionen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Amt = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                FunktionText = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Funktion = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Rang = table.Column<int>(type: "integer", nullable: true),
                MitgliedschaftId = table.Column<Guid>(type: "uuid", nullable: false),
                GueltigVon = table.Column<DateOnly>(type: "date", nullable: false),
                GueltigBis = table.Column<DateOnly>(type: "date", nullable: false),
                VorgangId = table.Column<Guid>(type: "uuid", nullable: false),
                ErsetztAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MitgliedschaftsVersionen", x => x.Id);
                table.ForeignKey(
                    name: "FK_MitgliedschaftsVersionen_Aenderungsvorgaenge_VorgangId",
                    column: x => x.VorgangId,
                    principalTable: "Aenderungsvorgaenge",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_MitgliedschaftsVersionen_Mitgliedschaften_MitgliedschaftId",
                    column: x => x.MitgliedschaftId,
                    principalTable: "Mitgliedschaften",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "TicketKommentare",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TicketId = table.Column<Guid>(type: "uuid", nullable: false),
                PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                Text = table.Column<string>(type: "text", nullable: false),
                Am = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TicketKommentare", x => x.Id);
                table.ForeignKey(
                    name: "FK_TicketKommentare_Tickets_TicketId",
                    column: x => x.TicketId,
                    principalTable: "Tickets",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Vertretungsanfragen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                VertretungsfallId = table.Column<Guid>(type: "uuid", nullable: false),
                PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                Reihenfolge = table.Column<int>(type: "integer", nullable: false),
                GestelltAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                FristBis = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                BeantwortetAm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Vertretungsanfragen", x => x.Id);
                table.ForeignKey(
                    name: "FK_Vertretungsanfragen_Vertretungsfaelle_VertretungsfallId",
                    column: x => x.VertretungsfallId,
                    principalTable: "Vertretungsfaelle",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Vertretungskandidaten",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                VertretungsfallId = table.Column<Guid>(type: "uuid", nullable: false),
                Position = table.Column<int>(type: "integer", nullable: false),
                PersonId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Vertretungskandidaten", x => x.Id);
                table.ForeignKey(
                    name: "FK_Vertretungskandidaten_Personen_PersonId",
                    column: x => x.PersonId,
                    principalTable: "Personen",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Vertretungskandidaten_Vertretungsfaelle_VertretungsfallId",
                    column: x => x.VertretungsfallId,
                    principalTable: "Vertretungsfaelle",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Abwesenheiten_PersonId_Von",
            table: "Abwesenheiten",
            columns: new[] { "PersonId", "Von" });

        migrationBuilder.CreateIndex(
            name: "IX_Abwesenheiten_Von_Bis",
            table: "Abwesenheiten",
            columns: new[] { "Von", "Bis" });

        migrationBuilder.CreateIndex(
            name: "IX_Aenderungsvorgaenge_Am",
            table: "Aenderungsvorgaenge",
            column: "Am");

        migrationBuilder.CreateIndex(
            name: "IX_Aenderungsvorgaenge_ProtokollId",
            table: "Aenderungsvorgaenge",
            column: "ProtokollId");

        migrationBuilder.CreateIndex(
            name: "IX_Aenderungsvorschlaege_AntragId",
            table: "Aenderungsvorschlaege",
            column: "AntragId");

        migrationBuilder.CreateIndex(
            name: "IX_Amtszeiten_PersonId",
            table: "Amtszeiten",
            column: "PersonId");

        migrationBuilder.CreateIndex(
            name: "IX_Amtszeiten_WahlId",
            table: "Amtszeiten",
            column: "WahlId");

        migrationBuilder.CreateIndex(
            name: "IX_Anfragen_Status",
            table: "Anfragen",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_Antraege_Nummer",
            table: "Antraege",
            column: "Nummer");

        migrationBuilder.CreateIndex(
            name: "IX_Antraege_Status",
            table: "Antraege",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_AntragFassungen_AntragId_Nummer",
            table: "AntragFassungen",
            columns: new[] { "AntragId", "Nummer" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_AntragKommentare_AntragId",
            table: "AntragKommentare",
            column: "AntragId");

        migrationBuilder.CreateIndex(
            name: "IX_Aufgaben_Anlass_AnlassId",
            table: "Aufgaben",
            columns: new[] { "Anlass", "AnlassId" });

        migrationBuilder.CreateIndex(
            name: "IX_Aufgaben_Status_Zustaendig",
            table: "Aufgaben",
            columns: new[] { "Status", "Zustaendig" });

        migrationBuilder.CreateIndex(
            name: "IX_Auslagen_Status",
            table: "Auslagen",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_BeamerZugaenge_SitzungId",
            table: "BeamerZugaenge",
            column: "SitzungId");

        migrationBuilder.CreateIndex(
            name: "IX_BeamerZugaenge_TokenHash",
            table: "BeamerZugaenge",
            column: "TokenHash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Beschluesse_Datum",
            table: "Beschluesse",
            column: "Datum");

        migrationBuilder.CreateIndex(
            name: "IX_Besetzungsanfragen_TerminId",
            table: "Besetzungsanfragen",
            column: "TerminId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Besetzungsmeldungen_AnfrageId_PersonId",
            table: "Besetzungsmeldungen",
            columns: new[] { "AnfrageId", "PersonId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Bilder_Sha256",
            table: "Bilder",
            column: "Sha256");

        migrationBuilder.CreateIndex(
            name: "IX_BildVerwendungen_BezugArt_BezugId",
            table: "BildVerwendungen",
            columns: new[] { "BezugArt", "BezugId" });

        migrationBuilder.CreateIndex(
            name: "IX_BildVerwendungen_BildId_BezugArt_BezugId",
            table: "BildVerwendungen",
            columns: new[] { "BildId", "BezugArt", "BezugId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Buchungen_RessourceId_Von",
            table: "Buchungen",
            columns: new[] { "RessourceId", "Von" });

        migrationBuilder.CreateIndex(
            name: "IX_Buergeranliegen_Status",
            table: "Buergeranliegen",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_Dateien_BezugArt_BezugId",
            table: "Dateien",
            columns: new[] { "BezugArt", "BezugId" });

        migrationBuilder.CreateIndex(
            name: "IX_Dateien_Ordner",
            table: "Dateien",
            column: "Ordner");

        migrationBuilder.CreateIndex(
            name: "IX_Gebiete_KampagneId",
            table: "Gebiete",
            column: "KampagneId");

        migrationBuilder.CreateIndex(
            name: "IX_Gremien_RisId",
            table: "Gremien",
            column: "RisId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_GremiumVersionen_GremiumId_GueltigVon",
            table: "GremiumVersionen",
            columns: new[] { "GremiumId", "GueltigVon" });

        migrationBuilder.CreateIndex(
            name: "IX_GremiumVersionen_VorgangId",
            table: "GremiumVersionen",
            column: "VorgangId");

        migrationBuilder.CreateIndex(
            name: "IX_Haushaltsposten_Kasse_Jahr",
            table: "Haushaltsposten",
            columns: new[] { "Kasse", "Jahr" });

        migrationBuilder.CreateIndex(
            name: "IX_KalenderAbos_PersonId",
            table: "KalenderAbos",
            column: "PersonId");

        migrationBuilder.CreateIndex(
            name: "IX_KalenderAbos_TokenHash",
            table: "KalenderAbos",
            column: "TokenHash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Kampagnen_Status",
            table: "Kampagnen",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_Kandidaturen_WahlId_PersonId",
            table: "Kandidaturen",
            columns: new[] { "WahlId", "PersonId" });

        migrationBuilder.CreateIndex(
            name: "IX_Kassenbuchungen_Kasse_Datum",
            table: "Kassenbuchungen",
            columns: new[] { "Kasse", "Datum" });

        migrationBuilder.CreateIndex(
            name: "IX_Kommentare_AntwortAuf",
            table: "Kommentare",
            column: "AntwortAuf");

        migrationBuilder.CreateIndex(
            name: "IX_Kommentare_Dokument_Abschnitt",
            table: "Kommentare",
            columns: new[] { "Dokument", "Abschnitt" });

        migrationBuilder.CreateIndex(
            name: "IX_Kontakte_Name",
            table: "Kontakte",
            column: "Name");

        migrationBuilder.CreateIndex(
            name: "IX_Mitgliedschaften_GremiumId",
            table: "Mitgliedschaften",
            column: "GremiumId");

        migrationBuilder.CreateIndex(
            name: "IX_Mitgliedschaften_PersonId",
            table: "Mitgliedschaften",
            column: "PersonId");

        migrationBuilder.CreateIndex(
            name: "IX_Mitgliedschaften_RisId",
            table: "Mitgliedschaften",
            column: "RisId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_MitgliedschaftsVersionen_MitgliedschaftId_GueltigVon",
            table: "MitgliedschaftsVersionen",
            columns: new[] { "MitgliedschaftId", "GueltigVon" });

        migrationBuilder.CreateIndex(
            name: "IX_MitgliedschaftsVersionen_VorgangId",
            table: "MitgliedschaftsVersionen",
            column: "VorgangId");

        migrationBuilder.CreateIndex(
            name: "IX_PersonAdressen_AdressId",
            table: "PersonAdressen",
            column: "AdressId");

        migrationBuilder.CreateIndex(
            name: "IX_PersonAdressen_PersonId_GueltigVon",
            table: "PersonAdressen",
            columns: new[] { "PersonId", "GueltigVon" });

        migrationBuilder.CreateIndex(
            name: "IX_PersonAdressen_VorgangId",
            table: "PersonAdressen",
            column: "VorgangId");

        migrationBuilder.CreateIndex(
            name: "IX_PersonEinwilligungen_PersonId_GueltigVon",
            table: "PersonEinwilligungen",
            columns: new[] { "PersonId", "GueltigVon" });

        migrationBuilder.CreateIndex(
            name: "IX_PersonEinwilligungen_VorgangId",
            table: "PersonEinwilligungen",
            column: "VorgangId");

        migrationBuilder.CreateIndex(
            name: "IX_PersonEMails_AdressId",
            table: "PersonEMails",
            column: "AdressId");

        migrationBuilder.CreateIndex(
            name: "IX_PersonEMails_PersonId_GueltigVon",
            table: "PersonEMails",
            columns: new[] { "PersonId", "GueltigVon" });

        migrationBuilder.CreateIndex(
            name: "IX_PersonEMails_VorgangId",
            table: "PersonEMails",
            column: "VorgangId");

        migrationBuilder.CreateIndex(
            name: "IX_Personen_Benutzerkennung",
            table: "Personen",
            column: "Benutzerkennung",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Personen_RisId",
            table: "Personen",
            column: "RisId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_PersonMerkmale_PersonId_GueltigVon",
            table: "PersonMerkmale",
            columns: new[] { "PersonId", "GueltigVon" });

        migrationBuilder.CreateIndex(
            name: "IX_PersonMerkmale_VorgangId",
            table: "PersonMerkmale",
            column: "VorgangId");

        migrationBuilder.CreateIndex(
            name: "IX_PersonNamen_DIN5007",
            table: "PersonNamen",
            columns: new[] { "Nachname", "Vorname", "Namensvorsatz" });

        migrationBuilder.CreateIndex(
            name: "IX_PersonNamen_PersonId_GueltigVon",
            table: "PersonNamen",
            columns: new[] { "PersonId", "GueltigVon" });

        migrationBuilder.CreateIndex(
            name: "IX_PersonNamen_VorgangId",
            table: "PersonNamen",
            column: "VorgangId");

        migrationBuilder.CreateIndex(
            name: "IX_PersonRollen_PersonId_GueltigVon",
            table: "PersonRollen",
            columns: new[] { "PersonId", "GueltigVon" });

        migrationBuilder.CreateIndex(
            name: "IX_PersonRollen_VorgangId",
            table: "PersonRollen",
            column: "VorgangId");

        migrationBuilder.CreateIndex(
            name: "IX_PersonRufnummern_NummerId",
            table: "PersonRufnummern",
            column: "NummerId");

        migrationBuilder.CreateIndex(
            name: "IX_PersonRufnummern_PersonId_GueltigVon",
            table: "PersonRufnummern",
            columns: new[] { "PersonId", "GueltigVon" });

        migrationBuilder.CreateIndex(
            name: "IX_PersonRufnummern_VorgangId",
            table: "PersonRufnummern",
            column: "VorgangId");

        migrationBuilder.CreateIndex(
            name: "IX_Plakate_KampagneId_Status",
            table: "Plakate",
            columns: new[] { "KampagneId", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_Postausgang_Status_ErstelltAm",
            table: "Postausgang",
            columns: new[] { "Status", "ErstelltAm" });

        migrationBuilder.CreateIndex(
            name: "IX_Presseartikel_Datum",
            table: "Presseartikel",
            column: "Datum");

        migrationBuilder.CreateIndex(
            name: "IX_Pressemitteilungen_Status",
            table: "Pressemitteilungen",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_Protokoll_ObjektTyp_ObjektId",
            table: "Protokoll",
            columns: new[] { "ObjektTyp", "ObjektId" });

        migrationBuilder.CreateIndex(
            name: "IX_Protokoll_Zeitpunkt",
            table: "Protokoll",
            column: "Zeitpunkt");

        migrationBuilder.CreateIndex(
            name: "IX_PushAbos_Endpunkt",
            table: "PushAbos",
            column: "Endpunkt",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_PushAbos_PersonId",
            table: "PushAbos",
            column: "PersonId");

        migrationBuilder.CreateIndex(
            name: "IX_Rundschreiben_ErstelltAm",
            table: "Rundschreiben",
            column: "ErstelltAm");

        migrationBuilder.CreateIndex(
            name: "IX_Sitzungen_TerminId",
            table: "Sitzungen",
            column: "TerminId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Sitzungsanwesenheiten_SitzungId_PersonId",
            table: "Sitzungsanwesenheiten",
            columns: new[] { "SitzungId", "PersonId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Stimmberechtigungen_UmfrageId_PersonId",
            table: "Stimmberechtigungen",
            columns: new[] { "UmfrageId", "PersonId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Stimmen_UmfrageId_PersonId",
            table: "Stimmen",
            columns: new[] { "UmfrageId", "PersonId" });

        migrationBuilder.CreateIndex(
            name: "IX_Stimmvermerke_UmfrageId_PersonId",
            table: "Stimmvermerke",
            columns: new[] { "UmfrageId", "PersonId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Stimmzettel_UmfrageId",
            table: "Stimmzettel",
            column: "UmfrageId");

        migrationBuilder.CreateIndex(
            name: "IX_Teilnahmen_PersonId",
            table: "Teilnahmen",
            column: "PersonId");

        migrationBuilder.CreateIndex(
            name: "IX_Teilnahmen_TerminId_PersonId",
            table: "Teilnahmen",
            columns: new[] { "TerminId", "PersonId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Termine_Beginn",
            table: "Termine",
            column: "Beginn");

        migrationBuilder.CreateIndex(
            name: "IX_Termine_GremiumId",
            table: "Termine",
            column: "GremiumId");

        migrationBuilder.CreateIndex(
            name: "IX_Termine_KampagneId",
            table: "Termine",
            column: "KampagneId");

        migrationBuilder.CreateIndex(
            name: "IX_Termine_RisId",
            table: "Termine",
            column: "RisId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_TerminErinnerungen_TerminId_PersonId",
            table: "TerminErinnerungen",
            columns: new[] { "TerminId", "PersonId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_TerminTodos_TerminId_Position",
            table: "TerminTodos",
            columns: new[] { "TerminId", "Position" });

        migrationBuilder.CreateIndex(
            name: "IX_TicketKommentare_TicketId",
            table: "TicketKommentare",
            column: "TicketId");

        migrationBuilder.CreateIndex(
            name: "IX_Tickets_GebietId",
            table: "Tickets",
            column: "GebietId");

        migrationBuilder.CreateIndex(
            name: "IX_Tickets_KampagneId_Nummer",
            table: "Tickets",
            columns: new[] { "KampagneId", "Nummer" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Tickets_PlakatId",
            table: "Tickets",
            column: "PlakatId");

        migrationBuilder.CreateIndex(
            name: "IX_Tickets_TerminId",
            table: "Tickets",
            column: "TerminId");

        migrationBuilder.CreateIndex(
            name: "IX_Tickets_ZustaendigPersonId",
            table: "Tickets",
            column: "ZustaendigPersonId");

        migrationBuilder.CreateIndex(
            name: "IX_TodoVorlagenPunkte_VorlageId_Position",
            table: "TodoVorlagenPunkte",
            columns: new[] { "VorlageId", "Position" });

        migrationBuilder.CreateIndex(
            name: "IX_Tops_SitzungId_Position",
            table: "Tops",
            columns: new[] { "SitzungId", "Position" });

        migrationBuilder.CreateIndex(
            name: "IX_Umfragen_Status",
            table: "Umfragen",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_Umfragen_WahlId",
            table: "Umfragen",
            column: "WahlId");

        migrationBuilder.CreateIndex(
            name: "IX_UmfrageOptionen_UmfrageId",
            table: "UmfrageOptionen",
            column: "UmfrageId");

        migrationBuilder.CreateIndex(
            name: "IX_Vertretungsanfragen_PersonId_Status",
            table: "Vertretungsanfragen",
            columns: new[] { "PersonId", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_Vertretungsanfragen_VertretungsfallId",
            table: "Vertretungsanfragen",
            column: "VertretungsfallId");

        migrationBuilder.CreateIndex(
            name: "IX_Vertretungsfaelle_AbwesenheitId",
            table: "Vertretungsfaelle",
            column: "AbwesenheitId");

        migrationBuilder.CreateIndex(
            name: "IX_Vertretungsfaelle_Status",
            table: "Vertretungsfaelle",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_Vertretungsfaelle_TerminId",
            table: "Vertretungsfaelle",
            column: "TerminId");

        migrationBuilder.CreateIndex(
            name: "IX_Vertretungskandidaten_PersonId",
            table: "Vertretungskandidaten",
            column: "PersonId");

        migrationBuilder.CreateIndex(
            name: "IX_Vertretungskandidaten_VertretungsfallId_Position",
            table: "Vertretungskandidaten",
            columns: new[] { "VertretungsfallId", "Position" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Wahlen_Status",
            table: "Wahlen",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_WikiSeiten_Titel",
            table: "WikiSeiten",
            column: "Titel",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_WikiVersionen_SeiteId_Nummer",
            table: "WikiVersionen",
            columns: new[] { "SeiteId", "Nummer" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_WikiVorschlaege_SeiteId_Status",
            table: "WikiVorschlaege",
            columns: new[] { "SeiteId", "Status" });

        // Volltextsuche des Wikis (nicht im EF-Modell): Tabelle mit berechnetem Suchvektor und GIN-Index, siehe Wissen.WikiSuche
        migrationBuilder.Sql(Wissen.WikiSuche.Anlegen);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP TABLE IF EXISTS \"WikiSuche\"");

        migrationBuilder.DropTable(
            name: "Abwesenheiten");

        migrationBuilder.DropTable(
            name: "Aenderungsvorschlaege");

        migrationBuilder.DropTable(
            name: "Amtszeiten");

        migrationBuilder.DropTable(
            name: "Anfragen");

        migrationBuilder.DropTable(
            name: "Antraege");

        migrationBuilder.DropTable(
            name: "AntragFassungen");

        migrationBuilder.DropTable(
            name: "AntragKommentare");

        migrationBuilder.DropTable(
            name: "Aufgaben");

        migrationBuilder.DropTable(
            name: "Auslagen");

        migrationBuilder.DropTable(
            name: "BeamerZugaenge");

        migrationBuilder.DropTable(
            name: "Beschluesse");

        migrationBuilder.DropTable(
            name: "Besetzungsanfragen");

        migrationBuilder.DropTable(
            name: "Besetzungsmeldungen");

        migrationBuilder.DropTable(
            name: "Bilder");

        migrationBuilder.DropTable(
            name: "BildVerwendungen");

        migrationBuilder.DropTable(
            name: "Buchungen");

        migrationBuilder.DropTable(
            name: "Buergeranliegen");

        migrationBuilder.DropTable(
            name: "Dateien");

        migrationBuilder.DropTable(
            name: "GremiumVersionen");

        migrationBuilder.DropTable(
            name: "Haushaltsposten");

        migrationBuilder.DropTable(
            name: "Impressum");

        migrationBuilder.DropTable(
            name: "KalenderAbos");

        migrationBuilder.DropTable(
            name: "Kandidaturen");

        migrationBuilder.DropTable(
            name: "Kassenbuchungen");

        migrationBuilder.DropTable(
            name: "Kommentare");

        migrationBuilder.DropTable(
            name: "Kontakte");

        migrationBuilder.DropTable(
            name: "MitgliedschaftsVersionen");

        migrationBuilder.DropTable(
            name: "PersonAdressen");

        migrationBuilder.DropTable(
            name: "PersonEinwilligungen");

        migrationBuilder.DropTable(
            name: "PersonEMails");

        migrationBuilder.DropTable(
            name: "PersonMerkmale");

        migrationBuilder.DropTable(
            name: "PersonNamen");

        migrationBuilder.DropTable(
            name: "PersonRollen");

        migrationBuilder.DropTable(
            name: "PersonRufnummern");

        migrationBuilder.DropTable(
            name: "Postausgang");

        migrationBuilder.DropTable(
            name: "Presseartikel");

        migrationBuilder.DropTable(
            name: "Pressemitteilungen");

        migrationBuilder.DropTable(
            name: "Protokoll");

        migrationBuilder.DropTable(
            name: "PushAbos");

        migrationBuilder.DropTable(
            name: "Ressourcen");

        migrationBuilder.DropTable(
            name: "Rundschreiben");

        migrationBuilder.DropTable(
            name: "Sitzungen");

        migrationBuilder.DropTable(
            name: "Sitzungsanwesenheiten");

        migrationBuilder.DropTable(
            name: "Spenden");

        migrationBuilder.DropTable(
            name: "Stimmberechtigungen");

        migrationBuilder.DropTable(
            name: "Stimmen");

        migrationBuilder.DropTable(
            name: "Stimmvermerke");

        migrationBuilder.DropTable(
            name: "Stimmzettel");

        migrationBuilder.DropTable(
            name: "Teilnahmen");

        migrationBuilder.DropTable(
            name: "TerminErinnerungen");

        migrationBuilder.DropTable(
            name: "TerminTodos");

        migrationBuilder.DropTable(
            name: "Themenpaten");

        migrationBuilder.DropTable(
            name: "TicketKommentare");

        migrationBuilder.DropTable(
            name: "TodoVorlagenPunkte");

        migrationBuilder.DropTable(
            name: "Tops");

        migrationBuilder.DropTable(
            name: "Umfragen");

        migrationBuilder.DropTable(
            name: "UmfrageOptionen");

        migrationBuilder.DropTable(
            name: "Vertretungsanfragen");

        migrationBuilder.DropTable(
            name: "Vertretungskandidaten");

        migrationBuilder.DropTable(
            name: "Wahlen");

        migrationBuilder.DropTable(
            name: "WikiSeiten");

        migrationBuilder.DropTable(
            name: "WikiVersionen");

        migrationBuilder.DropTable(
            name: "WikiVorschlaege");

        migrationBuilder.DropTable(
            name: "Mitgliedschaften");

        migrationBuilder.DropTable(
            name: "Aenderungsvorgaenge");

        migrationBuilder.DropTable(
            name: "Tickets");

        migrationBuilder.DropTable(
            name: "TodoVorlagen");

        migrationBuilder.DropTable(
            name: "Vertretungsfaelle");

        migrationBuilder.DropTable(
            name: "Personen");

        migrationBuilder.DropTable(
            name: "Gebiete");

        migrationBuilder.DropTable(
            name: "Plakate");

        migrationBuilder.DropTable(
            name: "Termine");

        migrationBuilder.DropTable(
            name: "Gremien");

        migrationBuilder.DropTable(
            name: "Kampagnen");

        migrationBuilder.AlterDatabase()
            .OldAnnotation("Npgsql:CollationDefinition:DIN5007_2", "de-DE-u-co-phonebk,de-DE-u-co-phonebk,icu,True")
            .OldAnnotation("Npgsql:CollationSchemasResolved", true);
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FraktionPerfekt.Infrastructure.Datenbank.Migrationen;

/// <inheritdoc />
public partial class _20261128140142_SmartStatistik : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Smartstatistiken",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                BesitzerKennung = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Titel = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Kennzahl = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                Von = table.Column<DateOnly>(type: "date", nullable: false),
                Bis = table.Column<DateOnly>(type: "date", nullable: false),
                Darstellung = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Geteilt = table.Column<bool>(type: "boolean", nullable: false),
                Angelegt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Smartstatistiken", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "SmartstatistikDimensionen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                SmartstatistikId = table.Column<Guid>(type: "uuid", nullable: false),
                Reihenfolge = table.Column<int>(type: "integer", nullable: false),
                Dimension = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SmartstatistikDimensionen", x => x.Id);
                table.ForeignKey(
                    name: "FK_SmartstatistikDimensionen_Smartstatistiken_SmartstatistikId",
                    column: x => x.SmartstatistikId,
                    principalTable: "Smartstatistiken",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "SmartstatistikFilter",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                SmartstatistikId = table.Column<Guid>(type: "uuid", nullable: false),
                Dimension = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                Wert = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SmartstatistikFilter", x => x.Id);
                table.ForeignKey(
                    name: "FK_SmartstatistikFilter_Smartstatistiken_SmartstatistikId",
                    column: x => x.SmartstatistikId,
                    principalTable: "Smartstatistiken",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Smartstatistiklaeufe",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Kennung = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                SmartstatistikId = table.Column<Guid>(type: "uuid", nullable: true),
                Kennzahl = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                Probelauf = table.Column<bool>(type: "boolean", nullable: false),
                Grund = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                Zeilen = table.Column<int>(type: "integer", nullable: false),
                Unterdrueckt = table.Column<int>(type: "integer", nullable: false),
                Zeitpunkt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Smartstatistiklaeufe", x => x.Id);
                table.ForeignKey(
                    name: "FK_Smartstatistiklaeufe_Smartstatistiken_SmartstatistikId",
                    column: x => x.SmartstatistikId,
                    principalTable: "Smartstatistiken",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateTable(
            name: "SmartstatistiklaufPersonen",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                SmartstatistiklaufId = table.Column<Guid>(type: "uuid", nullable: false),
                Pseudonym = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SmartstatistiklaufPersonen", x => x.Id);
                table.ForeignKey(
                    name: "FK_SmartstatistiklaufPersonen_Smartstatistiklaeufe_Smartstatis~",
                    column: x => x.SmartstatistiklaufId,
                    principalTable: "Smartstatistiklaeufe",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_SmartstatistikDimensionen_SmartstatistikId",
            table: "SmartstatistikDimensionen",
            column: "SmartstatistikId");

        migrationBuilder.CreateIndex(
            name: "IX_Smartstatistiken_BesitzerKennung",
            table: "Smartstatistiken",
            column: "BesitzerKennung");

        migrationBuilder.CreateIndex(
            name: "IX_SmartstatistikFilter_SmartstatistikId",
            table: "SmartstatistikFilter",
            column: "SmartstatistikId");

        migrationBuilder.CreateIndex(
            name: "IX_Smartstatistiklaeufe_Kennung_Kennzahl_Zeitpunkt",
            table: "Smartstatistiklaeufe",
            columns: new[] { "Kennung", "Kennzahl", "Zeitpunkt" });

        migrationBuilder.CreateIndex(
            name: "IX_Smartstatistiklaeufe_SmartstatistikId",
            table: "Smartstatistiklaeufe",
            column: "SmartstatistikId");

        migrationBuilder.CreateIndex(
            name: "IX_SmartstatistiklaufPersonen_SmartstatistiklaufId",
            table: "SmartstatistiklaufPersonen",
            column: "SmartstatistiklaufId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "SmartstatistikDimensionen");

        migrationBuilder.DropTable(
            name: "SmartstatistikFilter");

        migrationBuilder.DropTable(
            name: "SmartstatistiklaufPersonen");

        migrationBuilder.DropTable(
            name: "Smartstatistiklaeufe");

        migrationBuilder.DropTable(
            name: "Smartstatistiken");
    }
}

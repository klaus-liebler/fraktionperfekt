using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace FraktionPerfekt.Infrastructure.Datenbank.Migrationen;

/// <inheritdoc />
public partial class _20261128124146_Anmeldung : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Anmeldekonten",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                LetzteAnmeldung = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UserName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                NormalizedUserName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                NormalizedEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                EmailConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                PasswordHash = table.Column<string>(type: "text", nullable: true),
                SecurityStamp = table.Column<string>(type: "text", nullable: true),
                ConcurrencyStamp = table.Column<string>(type: "text", nullable: true),
                PhoneNumber = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                PhoneNumberConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                TwoFactorEnabled = table.Column<bool>(type: "boolean", nullable: false),
                LockoutEnd = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                LockoutEnabled = table.Column<bool>(type: "boolean", nullable: false),
                AccessFailedCount = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Anmeldekonten", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "AnmeldeClaims",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                ClaimType = table.Column<string>(type: "text", nullable: true),
                ClaimValue = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AnmeldeClaims", x => x.Id);
                table.ForeignKey(
                    name: "FK_AnmeldeClaims_Anmeldekonten_UserId",
                    column: x => x.UserId,
                    principalTable: "Anmeldekonten",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AnmeldePasskeys",
            columns: table => new
            {
                CredentialId = table.Column<byte[]>(type: "bytea", maxLength: 1024, nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                Data = table.Column<string>(type: "jsonb", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AnmeldePasskeys", x => x.CredentialId);
                table.ForeignKey(
                    name: "FK_AnmeldePasskeys_Anmeldekonten_UserId",
                    column: x => x.UserId,
                    principalTable: "Anmeldekonten",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AnmeldeTokens",
            columns: table => new
            {
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                LoginProvider = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                Name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                Value = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AnmeldeTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                table.ForeignKey(
                    name: "FK_AnmeldeTokens_Anmeldekonten_UserId",
                    column: x => x.UserId,
                    principalTable: "Anmeldekonten",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AnmeldeVerknuepfungen",
            columns: table => new
            {
                LoginProvider = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                ProviderKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                ProviderDisplayName = table.Column<string>(type: "text", nullable: true),
                UserId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AnmeldeVerknuepfungen", x => new { x.LoginProvider, x.ProviderKey });
                table.ForeignKey(
                    name: "FK_AnmeldeVerknuepfungen_Anmeldekonten_UserId",
                    column: x => x.UserId,
                    principalTable: "Anmeldekonten",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AnmeldeClaims_UserId",
            table: "AnmeldeClaims",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "EmailIndex",
            table: "Anmeldekonten",
            column: "NormalizedEmail");

        migrationBuilder.CreateIndex(
            name: "UserNameIndex",
            table: "Anmeldekonten",
            column: "NormalizedUserName",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_AnmeldePasskeys_UserId",
            table: "AnmeldePasskeys",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_AnmeldeVerknuepfungen_UserId",
            table: "AnmeldeVerknuepfungen",
            column: "UserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AnmeldeClaims");

        migrationBuilder.DropTable(
            name: "AnmeldePasskeys");

        migrationBuilder.DropTable(
            name: "AnmeldeTokens");

        migrationBuilder.DropTable(
            name: "AnmeldeVerknuepfungen");

        migrationBuilder.DropTable(
            name: "Anmeldekonten");
    }
}

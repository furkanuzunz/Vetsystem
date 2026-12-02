using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Vetsystem.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddClinicAndServices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Klinikler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    Telefon = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Eposta = table.Column<string>(type: "TEXT", maxLength: 254, nullable: true),
                    Adres = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    Aciklama = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Klinikler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Hizmetler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    Aciklama = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    SureDakika = table.Column<int>(type: "INTEGER", nullable: false),
                    UcretKurus = table.Column<long>(type: "INTEGER", nullable: false),
                    Aktif = table.Column<bool>(type: "INTEGER", nullable: false),
                    KlinikId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Hizmetler", x => x.Id);
                    table.CheckConstraint("CK_Hizmet_Sure", "\"SureDakika\" BETWEEN 1 AND 1440");
                    table.CheckConstraint("CK_Hizmet_Ucret", "typeof(\"UcretKurus\") = 'integer' AND \"UcretKurus\" BETWEEN 0 AND 100000000");
                    table.ForeignKey(
                        name: "FK_Hizmetler_Klinikler_KlinikId",
                        column: x => x.KlinikId,
                        principalTable: "Klinikler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "KlinikCalismaSaatleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    KlinikId = table.Column<int>(type: "INTEGER", nullable: false),
                    Gun = table.Column<int>(type: "INTEGER", nullable: false),
                    AcilisSaati = table.Column<TimeOnly>(type: "TEXT", nullable: true),
                    KapanisSaati = table.Column<TimeOnly>(type: "TEXT", nullable: true),
                    Kapali = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KlinikCalismaSaatleri", x => x.Id);
                    table.CheckConstraint("CK_Calisma_Gun", "\"Gun\" BETWEEN 0 AND 6");
                    table.CheckConstraint("CK_Calisma_Saat", "(\"Kapali\" = 1 AND \"AcilisSaati\" IS NULL AND \"KapanisSaati\" IS NULL) OR (\"Kapali\" = 0 AND \"AcilisSaati\" IS NOT NULL AND \"KapanisSaati\" IS NOT NULL AND \"KapanisSaati\" > \"AcilisSaati\")");
                    table.ForeignKey(
                        name: "FK_KlinikCalismaSaatleri_Klinikler_KlinikId",
                        column: x => x.KlinikId,
                        principalTable: "Klinikler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Hizmetler_KlinikId",
                table: "Hizmetler",
                column: "KlinikId");

            migrationBuilder.CreateIndex(
                name: "IX_KlinikCalismaSaatleri_KlinikId_Gun",
                table: "KlinikCalismaSaatleri",
                columns: new[] { "KlinikId", "Gun" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Hizmetler");

            migrationBuilder.DropTable(
                name: "KlinikCalismaSaatleri");

            migrationBuilder.DropTable(
                name: "Klinikler");
        }
    }
}

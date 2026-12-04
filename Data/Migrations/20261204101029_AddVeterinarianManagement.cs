using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Vetsystem.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddVeterinarianManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_Hizmetler_Id_KlinikId",
                table: "Hizmetler",
                columns: new[] { "Id", "KlinikId" });

            migrationBuilder.CreateTable(
                name: "Uzmanliklar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    NormalizeAd = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    Aciklama = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Uzmanliklar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Veterinerler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    Soyad = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    Telefon = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Eposta = table.Column<string>(type: "TEXT", maxLength: 254, nullable: true),
                    Aciklama = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Aktif = table.Column<bool>(type: "INTEGER", nullable: false),
                    KlinikId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Veterinerler", x => x.Id);
                    table.UniqueConstraint("AK_Veterinerler_Id_KlinikId", x => new { x.Id, x.KlinikId });
                    table.ForeignKey(
                        name: "FK_Veterinerler_Klinikler_KlinikId",
                        column: x => x.KlinikId,
                        principalTable: "Klinikler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VeterinerHizmetleri",
                columns: table => new
                {
                    VeterinerId = table.Column<int>(type: "INTEGER", nullable: false),
                    HizmetId = table.Column<int>(type: "INTEGER", nullable: false),
                    KlinikId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VeterinerHizmetleri", x => new { x.VeterinerId, x.HizmetId });
                    table.ForeignKey(
                        name: "FK_VeterinerHizmetleri_Hizmetler_HizmetId_KlinikId",
                        columns: x => new { x.HizmetId, x.KlinikId },
                        principalTable: "Hizmetler",
                        principalColumns: new[] { "Id", "KlinikId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VeterinerHizmetleri_Veterinerler_VeterinerId_KlinikId",
                        columns: x => new { x.VeterinerId, x.KlinikId },
                        principalTable: "Veterinerler",
                        principalColumns: new[] { "Id", "KlinikId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VeterinerMusaitlikleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    VeterinerId = table.Column<int>(type: "INTEGER", nullable: false),
                    Gun = table.Column<int>(type: "INTEGER", nullable: false),
                    BaslangicSaati = table.Column<TimeOnly>(type: "TEXT", nullable: false),
                    BitisSaati = table.Column<TimeOnly>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VeterinerMusaitlikleri", x => x.Id);
                    table.CheckConstraint("CK_Musaitlik_Dakika", "\"BaslangicSaati\" GLOB '[0-2][0-9]:[0-5][0-9]:00' AND \"BitisSaati\" GLOB '[0-2][0-9]:[0-5][0-9]:00'");
                    table.CheckConstraint("CK_Musaitlik_Gun", "\"Gun\" BETWEEN 0 AND 6");
                    table.CheckConstraint("CK_Musaitlik_Saat", "\"BitisSaati\" > \"BaslangicSaati\" AND \"BaslangicSaati\" >= '00:00:00' AND \"BitisSaati\" < '24:00:00'");
                    table.ForeignKey(
                        name: "FK_VeterinerMusaitlikleri_Veterinerler_VeterinerId",
                        column: x => x.VeterinerId,
                        principalTable: "Veterinerler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VeterinerUzmanliklari",
                columns: table => new
                {
                    VeterinerId = table.Column<int>(type: "INTEGER", nullable: false),
                    UzmanlikId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VeterinerUzmanliklari", x => new { x.VeterinerId, x.UzmanlikId });
                    table.ForeignKey(
                        name: "FK_VeterinerUzmanliklari_Uzmanliklar_UzmanlikId",
                        column: x => x.UzmanlikId,
                        principalTable: "Uzmanliklar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VeterinerUzmanliklari_Veterinerler_VeterinerId",
                        column: x => x.VeterinerId,
                        principalTable: "Veterinerler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Uzmanliklar_NormalizeAd",
                table: "Uzmanliklar",
                column: "NormalizeAd",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VeterinerHizmetleri_HizmetId_KlinikId",
                table: "VeterinerHizmetleri",
                columns: new[] { "HizmetId", "KlinikId" });

            migrationBuilder.CreateIndex(
                name: "IX_VeterinerHizmetleri_VeterinerId_KlinikId",
                table: "VeterinerHizmetleri",
                columns: new[] { "VeterinerId", "KlinikId" });

            migrationBuilder.CreateIndex(
                name: "IX_Veterinerler_KlinikId",
                table: "Veterinerler",
                column: "KlinikId");

            migrationBuilder.CreateIndex(
                name: "IX_VeterinerMusaitlikleri_VeterinerId_Gun_BaslangicSaati_BitisSaati",
                table: "VeterinerMusaitlikleri",
                columns: new[] { "VeterinerId", "Gun", "BaslangicSaati", "BitisSaati" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VeterinerUzmanliklari_UzmanlikId",
                table: "VeterinerUzmanliklari",
                column: "UzmanlikId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "VeterinerHizmetleri");

            migrationBuilder.DropTable(
                name: "VeterinerMusaitlikleri");

            migrationBuilder.DropTable(
                name: "VeterinerUzmanliklari");

            migrationBuilder.DropTable(
                name: "Uzmanliklar");

            migrationBuilder.DropTable(
                name: "Veterinerler");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Hizmetler_Id_KlinikId",
                table: "Hizmetler");
        }
    }
}

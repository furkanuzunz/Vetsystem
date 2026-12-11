using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Vetsystem.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddHealthRecordsAndClinicPatients : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "KlinikHastaKayitlari",
                columns: table => new
                {
                    EvcilHayvanId = table.Column<int>(type: "INTEGER", nullable: false),
                    KlinikId = table.Column<int>(type: "INTEGER", nullable: false),
                    OlusturanKullaniciId = table.Column<string>(type: "TEXT", nullable: false),
                    OlusturulmaZamani = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KlinikHastaKayitlari", x => new { x.EvcilHayvanId, x.KlinikId });
                    table.ForeignKey(
                        name: "FK_KlinikHastaKayitlari_AspNetUsers_OlusturanKullaniciId",
                        column: x => x.OlusturanKullaniciId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_KlinikHastaKayitlari_EvcilHayvanlar_EvcilHayvanId",
                        column: x => x.EvcilHayvanId,
                        principalTable: "EvcilHayvanlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_KlinikHastaKayitlari_Klinikler_KlinikId",
                        column: x => x.KlinikId,
                        principalTable: "Klinikler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AsiKayitlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    EvcilHayvanId = table.Column<int>(type: "INTEGER", nullable: false),
                    KlinikId = table.Column<int>(type: "INTEGER", nullable: false),
                    AsiAdi = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    UygulamaTarihi = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    SonrakiDozTarihi = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    Aciklama = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    OlusturanKullaniciId = table.Column<string>(type: "TEXT", nullable: false),
                    OlusturulmaZamani = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AsiKayitlari", x => x.Id);
                    table.CheckConstraint("CK_Asi_Aciklama", "\"Aciklama\" IS NULL OR length(\"Aciklama\") <= 2000");
                    table.CheckConstraint("CK_Asi_Ad", "length(trim(\"AsiAdi\")) BETWEEN 1 AND 120");
                    table.CheckConstraint("CK_Asi_Tarih", "\"UygulamaTarihi\" > '0001-01-01' AND (\"SonrakiDozTarihi\" IS NULL OR \"SonrakiDozTarihi\" >= \"UygulamaTarihi\")");
                    table.ForeignKey(
                        name: "FK_AsiKayitlari_AspNetUsers_OlusturanKullaniciId",
                        column: x => x.OlusturanKullaniciId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AsiKayitlari_EvcilHayvanlar_EvcilHayvanId",
                        column: x => x.EvcilHayvanId,
                        principalTable: "EvcilHayvanlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AsiKayitlari_KlinikHastaKayitlari_EvcilHayvanId_KlinikId",
                        columns: x => new { x.EvcilHayvanId, x.KlinikId },
                        principalTable: "KlinikHastaKayitlari",
                        principalColumns: new[] { "EvcilHayvanId", "KlinikId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MuayeneKayitlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    EvcilHayvanId = table.Column<int>(type: "INTEGER", nullable: false),
                    KlinikId = table.Column<int>(type: "INTEGER", nullable: false),
                    VeterinerId = table.Column<int>(type: "INTEGER", nullable: false),
                    MuayeneTarihi = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Sikayet = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    KlinikGozlem = table.Column<string>(type: "TEXT", maxLength: 4000, nullable: true),
                    TaniNotu = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    TedaviOneriNotu = table.Column<string>(type: "TEXT", maxLength: 4000, nullable: true),
                    Kaynak = table.Column<int>(type: "INTEGER", nullable: false),
                    OlusturanKullaniciId = table.Column<string>(type: "TEXT", nullable: false),
                    OlusturulmaZamani = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MuayeneKayitlari", x => x.Id);
                    table.CheckConstraint("CK_Muayene_Gozlem", "\"KlinikGozlem\" IS NULL OR length(\"KlinikGozlem\") <= 4000");
                    table.CheckConstraint("CK_Muayene_Kaynak", "\"Kaynak\" = 0");
                    table.CheckConstraint("CK_Muayene_Sikayet", "length(trim(\"Sikayet\")) BETWEEN 1 AND 1000");
                    table.CheckConstraint("CK_Muayene_Tani", "\"TaniNotu\" IS NULL OR length(\"TaniNotu\") <= 2000");
                    table.CheckConstraint("CK_Muayene_Tarih", "\"MuayeneTarihi\" > '0001-01-01'");
                    table.CheckConstraint("CK_Muayene_Tedavi", "\"TedaviOneriNotu\" IS NULL OR length(\"TedaviOneriNotu\") <= 4000");
                    table.ForeignKey(
                        name: "FK_MuayeneKayitlari_AspNetUsers_OlusturanKullaniciId",
                        column: x => x.OlusturanKullaniciId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MuayeneKayitlari_EvcilHayvanlar_EvcilHayvanId",
                        column: x => x.EvcilHayvanId,
                        principalTable: "EvcilHayvanlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MuayeneKayitlari_KlinikHastaKayitlari_EvcilHayvanId_KlinikId",
                        columns: x => new { x.EvcilHayvanId, x.KlinikId },
                        principalTable: "KlinikHastaKayitlari",
                        principalColumns: new[] { "EvcilHayvanId", "KlinikId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MuayeneKayitlari_Veterinerler_VeterinerId_KlinikId",
                        columns: x => new { x.VeterinerId, x.KlinikId },
                        principalTable: "Veterinerler",
                        principalColumns: new[] { "Id", "KlinikId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AsiKayitlari_EvcilHayvanId_KlinikId",
                table: "AsiKayitlari",
                columns: new[] { "EvcilHayvanId", "KlinikId" });

            migrationBuilder.CreateIndex(
                name: "IX_AsiKayitlari_EvcilHayvanId_UygulamaTarihi",
                table: "AsiKayitlari",
                columns: new[] { "EvcilHayvanId", "UygulamaTarihi" });

            migrationBuilder.CreateIndex(
                name: "IX_AsiKayitlari_KlinikId_UygulamaTarihi",
                table: "AsiKayitlari",
                columns: new[] { "KlinikId", "UygulamaTarihi" });

            migrationBuilder.CreateIndex(
                name: "IX_AsiKayitlari_OlusturanKullaniciId",
                table: "AsiKayitlari",
                column: "OlusturanKullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_AsiKayitlari_SonrakiDozTarihi",
                table: "AsiKayitlari",
                column: "SonrakiDozTarihi");

            migrationBuilder.CreateIndex(
                name: "IX_KlinikHastaKayitlari_KlinikId_EvcilHayvanId",
                table: "KlinikHastaKayitlari",
                columns: new[] { "KlinikId", "EvcilHayvanId" });

            migrationBuilder.CreateIndex(
                name: "IX_KlinikHastaKayitlari_OlusturanKullaniciId",
                table: "KlinikHastaKayitlari",
                column: "OlusturanKullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_MuayeneKayitlari_EvcilHayvanId_KlinikId",
                table: "MuayeneKayitlari",
                columns: new[] { "EvcilHayvanId", "KlinikId" });

            migrationBuilder.CreateIndex(
                name: "IX_MuayeneKayitlari_EvcilHayvanId_MuayeneTarihi",
                table: "MuayeneKayitlari",
                columns: new[] { "EvcilHayvanId", "MuayeneTarihi" });

            migrationBuilder.CreateIndex(
                name: "IX_MuayeneKayitlari_KlinikId_MuayeneTarihi",
                table: "MuayeneKayitlari",
                columns: new[] { "KlinikId", "MuayeneTarihi" });

            migrationBuilder.CreateIndex(
                name: "IX_MuayeneKayitlari_OlusturanKullaniciId",
                table: "MuayeneKayitlari",
                column: "OlusturanKullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_MuayeneKayitlari_VeterinerId_KlinikId",
                table: "MuayeneKayitlari",
                columns: new[] { "VeterinerId", "KlinikId" });

            migrationBuilder.CreateIndex(
                name: "IX_MuayeneKayitlari_VeterinerId_MuayeneTarihi",
                table: "MuayeneKayitlari",
                columns: new[] { "VeterinerId", "MuayeneTarihi" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AsiKayitlari");

            migrationBuilder.DropTable(
                name: "MuayeneKayitlari");

            migrationBuilder.DropTable(
                name: "KlinikHastaKayitlari");
        }
    }
}

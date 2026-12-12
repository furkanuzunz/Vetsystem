using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Vetsystem.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAppointmentSchedulingAndExamLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {


            migrationBuilder.AddColumn<bool>(
                name: "Aktif",
                table: "Klinikler",
                type: "INTEGER",
                nullable: false,
                defaultValue: true);

            migrationBuilder.CreateTable(
                name: "Randevular",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    KlinikId = table.Column<int>(type: "INTEGER", nullable: false),
                    EvcilHayvanId = table.Column<int>(type: "INTEGER", nullable: false),
                    VeterinerId = table.Column<int>(type: "INTEGER", nullable: false),
                    HizmetId = table.Column<int>(type: "INTEGER", nullable: false),
                    RandevuTarihi = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    BaslangicSaati = table.Column<TimeOnly>(type: "TEXT", nullable: false),
                    BitisSaati = table.Column<TimeOnly>(type: "TEXT", nullable: false),
                    HizmetSuresiDakika = table.Column<int>(type: "INTEGER", nullable: false),
                    HizmetUcreti = table.Column<long>(type: "INTEGER", nullable: false),
                    Durum = table.Column<int>(type: "INTEGER", nullable: false),
                    OlusturanKullaniciId = table.Column<string>(type: "TEXT", nullable: false),
                    OlusturulmaZamani = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    Aciklama = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    OnayRedKullaniciId = table.Column<string>(type: "TEXT", nullable: true),
                    OnayRedZamani = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    SonIslemKullaniciId = table.Column<string>(type: "TEXT", nullable: true),
                    SonIslemZamani = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    IslemNotu = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Randevular", x => x.Id);
                    table.UniqueConstraint("AK_Randevular_Id_EvcilHayvanId_KlinikId_VeterinerId_RandevuTarihi", x => new { x.Id, x.EvcilHayvanId, x.KlinikId, x.VeterinerId, x.RandevuTarihi });
                    table.CheckConstraint("CK_Randevu_Aciklama", "\"Aciklama\" IS NULL OR length(\"Aciklama\") <= 2000");
                    table.CheckConstraint("CK_Randevu_Durum", "\"Durum\" BETWEEN 0 AND 4");
                    table.CheckConstraint("CK_Randevu_IslemNotu", "\"IslemNotu\" IS NULL OR length(\"IslemNotu\") <= 1000");
                    table.CheckConstraint("CK_Randevu_OnayAudit", "(\"OnayRedKullaniciId\" IS NULL AND \"OnayRedZamani\" IS NULL) OR (\"OnayRedKullaniciId\" IS NOT NULL AND \"OnayRedZamani\" IS NOT NULL)");
                    table.CheckConstraint("CK_Randevu_Saat", "\"BaslangicSaati\" GLOB '[0-2][0-9]:[0-5][0-9]:00' AND \"BitisSaati\" GLOB '[0-2][0-9]:[0-5][0-9]:00' AND \"BaslangicSaati\" < \"BitisSaati\" AND \"BitisSaati\" < '24:00:00' AND (CAST(substr(\"BitisSaati\",1,2) AS INTEGER)*60 + CAST(substr(\"BitisSaati\",4,2) AS INTEGER) - CAST(substr(\"BaslangicSaati\",1,2) AS INTEGER)*60 - CAST(substr(\"BaslangicSaati\",4,2) AS INTEGER)) = \"HizmetSuresiDakika\"");
                    table.CheckConstraint("CK_Randevu_Sure", "\"HizmetSuresiDakika\" BETWEEN 1 AND 1440");
                    table.CheckConstraint("CK_Randevu_Tarih", "\"RandevuTarihi\" > '0001-01-01'");
                    table.CheckConstraint("CK_Randevu_Ucret", "typeof(\"HizmetUcreti\") = 'integer' AND \"HizmetUcreti\" BETWEEN 0 AND 100000000");
                    table.ForeignKey(
                        name: "FK_Randevular_AspNetUsers_OlusturanKullaniciId",
                        column: x => x.OlusturanKullaniciId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Randevular_AspNetUsers_OnayRedKullaniciId",
                        column: x => x.OnayRedKullaniciId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Randevular_AspNetUsers_SonIslemKullaniciId",
                        column: x => x.SonIslemKullaniciId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Randevular_Hizmetler_HizmetId_KlinikId",
                        columns: x => new { x.HizmetId, x.KlinikId },
                        principalTable: "Hizmetler",
                        principalColumns: new[] { "Id", "KlinikId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Randevular_KlinikHastaKayitlari_EvcilHayvanId_KlinikId",
                        columns: x => new { x.EvcilHayvanId, x.KlinikId },
                        principalTable: "KlinikHastaKayitlari",
                        principalColumns: new[] { "EvcilHayvanId", "KlinikId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Randevular_Veterinerler_VeterinerId_KlinikId",
                        columns: x => new { x.VeterinerId, x.KlinikId },
                        principalTable: "Veterinerler",
                        principalColumns: new[] { "Id", "KlinikId" },
                        onDelete: ReferentialAction.Restrict);
                });




            migrationBuilder.CreateIndex(
                name: "IX_Randevular_EvcilHayvanId_KlinikId",
                table: "Randevular",
                columns: new[] { "EvcilHayvanId", "KlinikId" });

            migrationBuilder.CreateIndex(
                name: "IX_Randevular_EvcilHayvanId_RandevuTarihi",
                table: "Randevular",
                columns: new[] { "EvcilHayvanId", "RandevuTarihi" });

            migrationBuilder.CreateIndex(
                name: "IX_Randevular_HizmetId_KlinikId",
                table: "Randevular",
                columns: new[] { "HizmetId", "KlinikId" });

            migrationBuilder.CreateIndex(
                name: "IX_Randevular_KlinikId_RandevuTarihi",
                table: "Randevular",
                columns: new[] { "KlinikId", "RandevuTarihi" });

            migrationBuilder.CreateIndex(
                name: "IX_Randevular_OlusturanKullaniciId",
                table: "Randevular",
                column: "OlusturanKullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_Randevular_OnayRedKullaniciId",
                table: "Randevular",
                column: "OnayRedKullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_Randevular_SonIslemKullaniciId",
                table: "Randevular",
                column: "SonIslemKullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_Randevular_VeterinerId_KlinikId",
                table: "Randevular",
                columns: new[] { "VeterinerId", "KlinikId" });

            migrationBuilder.CreateIndex(
                name: "IX_Randevular_VeterinerId_RandevuTarihi_Durum_BaslangicSaati",
                table: "Randevular",
                columns: new[] { "VeterinerId", "RandevuTarihi", "Durum", "BaslangicSaati" });


            // SQLite tablo yeniden kurmayı erteler. Not kısıtlarını açık sırayla
            // ve aynı transaction içinde taşıyarak trigger'ları en son kurarız.
            migrationBuilder.Sql("""
                CREATE TABLE "ef_temp_MuayeneKayitlari" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_MuayeneKayitlari" PRIMARY KEY AUTOINCREMENT,
                    "EvcilHayvanId" INTEGER NOT NULL,
                    "Kaynak" INTEGER NOT NULL,
                    "KlinikGozlem" TEXT NULL,
                    "KlinikId" INTEGER NOT NULL,
                    "MuayeneTarihi" TEXT NOT NULL,
                    "OlusturanKullaniciId" TEXT NOT NULL,
                    "OlusturulmaZamani" TEXT NOT NULL,
                    "RandevuId" INTEGER NULL,
                    "Sikayet" TEXT NOT NULL,
                    "TaniNotu" TEXT NULL,
                    "TedaviOneriNotu" TEXT NULL,
                    "VeterinerId" INTEGER NOT NULL,
                    CONSTRAINT "CK_Muayene_Gozlem" CHECK ("KlinikGozlem" IS NULL OR length("KlinikGozlem") <= 4000),
                    CONSTRAINT "CK_Muayene_Kaynak" CHECK (("Kaynak" = 0 AND "RandevuId" IS NULL) OR ("Kaynak" = 1 AND "RandevuId" IS NOT NULL)),
                    CONSTRAINT "CK_Muayene_Sikayet" CHECK (length(trim("Sikayet")) BETWEEN 1 AND 1000),
                    CONSTRAINT "CK_Muayene_Tani" CHECK ("TaniNotu" IS NULL OR length("TaniNotu") <= 2000),
                    CONSTRAINT "CK_Muayene_Tarih" CHECK ("MuayeneTarihi" > '0001-01-01'),
                    CONSTRAINT "CK_Muayene_Tedavi" CHECK ("TedaviOneriNotu" IS NULL OR length("TedaviOneriNotu") <= 4000),
                    CONSTRAINT "FK_MuayeneKayitlari_AspNetUsers_OlusturanKullaniciId" FOREIGN KEY ("OlusturanKullaniciId") REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT,
                    CONSTRAINT "FK_MuayeneKayitlari_EvcilHayvanlar_EvcilHayvanId" FOREIGN KEY ("EvcilHayvanId") REFERENCES "EvcilHayvanlar" ("Id") ON DELETE RESTRICT,
                    CONSTRAINT "FK_MuayeneKayitlari_KlinikHastaKayitlari_EvcilHayvanId_KlinikId" FOREIGN KEY ("EvcilHayvanId", "KlinikId") REFERENCES "KlinikHastaKayitlari" ("EvcilHayvanId", "KlinikId") ON DELETE RESTRICT,
                    CONSTRAINT "FK_MuayeneKayitlari_Randevular_RandevuId_EvcilHayvanId_KlinikId_VeterinerId_MuayeneTarihi" FOREIGN KEY ("RandevuId", "EvcilHayvanId", "KlinikId", "VeterinerId", "MuayeneTarihi") REFERENCES "Randevular" ("Id", "EvcilHayvanId", "KlinikId", "VeterinerId", "RandevuTarihi") ON DELETE RESTRICT,
                    CONSTRAINT "FK_MuayeneKayitlari_Veterinerler_VeterinerId_KlinikId" FOREIGN KEY ("VeterinerId", "KlinikId") REFERENCES "Veterinerler" ("Id", "KlinikId") ON DELETE RESTRICT
                );

                INSERT INTO "ef_temp_MuayeneKayitlari" ("Id", "EvcilHayvanId", "Kaynak", "KlinikGozlem", "KlinikId", "MuayeneTarihi", "OlusturanKullaniciId", "OlusturulmaZamani", "RandevuId", "Sikayet", "TaniNotu", "TedaviOneriNotu", "VeterinerId")
                SELECT "Id", "EvcilHayvanId", "Kaynak", "KlinikGozlem", "KlinikId", "MuayeneTarihi", "OlusturanKullaniciId", "OlusturulmaZamani", NULL, "Sikayet", "TaniNotu", "TedaviOneriNotu", "VeterinerId"
                FROM "MuayeneKayitlari";
                DROP TABLE "MuayeneKayitlari";
                ALTER TABLE "ef_temp_MuayeneKayitlari" RENAME TO "MuayeneKayitlari";
                CREATE INDEX "IX_MuayeneKayitlari_EvcilHayvanId_KlinikId" ON "MuayeneKayitlari" ("EvcilHayvanId", "KlinikId");
                CREATE INDEX "IX_MuayeneKayitlari_EvcilHayvanId_MuayeneTarihi" ON "MuayeneKayitlari" ("EvcilHayvanId", "MuayeneTarihi");
                CREATE INDEX "IX_MuayeneKayitlari_KlinikId_MuayeneTarihi" ON "MuayeneKayitlari" ("KlinikId", "MuayeneTarihi");
                CREATE INDEX "IX_MuayeneKayitlari_OlusturanKullaniciId" ON "MuayeneKayitlari" ("OlusturanKullaniciId");
                CREATE UNIQUE INDEX "IX_MuayeneKayitlari_RandevuId" ON "MuayeneKayitlari" ("RandevuId") WHERE "RandevuId" IS NOT NULL;
                CREATE UNIQUE INDEX "IX_MuayeneKayitlari_RandevuId_EvcilHayvanId_KlinikId_VeterinerId_MuayeneTarihi" ON "MuayeneKayitlari" ("RandevuId", "EvcilHayvanId", "KlinikId", "VeterinerId", "MuayeneTarihi");
                CREATE INDEX "IX_MuayeneKayitlari_VeterinerId_KlinikId" ON "MuayeneKayitlari" ("VeterinerId", "KlinikId");
                CREATE INDEX "IX_MuayeneKayitlari_VeterinerId_MuayeneTarihi" ON "MuayeneKayitlari" ("VeterinerId", "MuayeneTarihi");
                """);

            // Transaction'a ek savunma: SQLite da çakışan rezervasyonu reddeder.
            migrationBuilder.Sql("""
                CREATE TRIGGER TR_Randevu_Cakisma_Ekle BEFORE INSERT ON Randevular
                WHEN NEW.Durum IN (0,1,4) AND EXISTS (
                    SELECT 1 FROM Randevular r WHERE r.VeterinerId=NEW.VeterinerId
                    AND r.RandevuTarihi=NEW.RandevuTarihi AND r.Durum IN (0,1,4)
                    AND NEW.BaslangicSaati<r.BitisSaati AND r.BaslangicSaati<NEW.BitisSaati)
                BEGIN SELECT RAISE(ABORT,'Randevu saatleri cakisiyor'); END;

                CREATE TRIGGER TR_Randevu_Cakisma_Guncelle BEFORE UPDATE ON Randevular
                WHEN NEW.Durum IN (0,1,4) AND EXISTS (
                    SELECT 1 FROM Randevular r WHERE r.Id<>NEW.Id AND r.VeterinerId=NEW.VeterinerId
                    AND r.RandevuTarihi=NEW.RandevuTarihi AND r.Durum IN (0,1,4)
                    AND NEW.BaslangicSaati<r.BitisSaati AND r.BaslangicSaati<NEW.BitisSaati)
                BEGIN SELECT RAISE(ABORT,'Randevu saatleri cakisiyor'); END;

                CREATE TRIGGER TR_Randevu_Durum BEFORE UPDATE OF Durum ON Randevular
                WHEN OLD.Durum<>NEW.Durum AND NOT (
                    (OLD.Durum=0 AND NEW.Durum IN (1,2,3)) OR
                    (OLD.Durum=1 AND NEW.Durum IN (3,4)))
                BEGIN SELECT RAISE(ABORT,'Gecersiz randevu durum gecisi'); END;

                CREATE TRIGGER TR_Randevu_Snapshot BEFORE UPDATE ON Randevular
                WHEN NEW.KlinikId IS NOT OLD.KlinikId OR NEW.EvcilHayvanId IS NOT OLD.EvcilHayvanId
                    OR NEW.VeterinerId IS NOT OLD.VeterinerId OR NEW.HizmetId IS NOT OLD.HizmetId
                    OR NEW.RandevuTarihi IS NOT OLD.RandevuTarihi
                    OR NEW.BaslangicSaati IS NOT OLD.BaslangicSaati OR NEW.BitisSaati IS NOT OLD.BitisSaati
                    OR NEW.HizmetSuresiDakika IS NOT OLD.HizmetSuresiDakika
                    OR NEW.HizmetUcreti IS NOT OLD.HizmetUcreti
                    OR NEW.OlusturanKullaniciId IS NOT OLD.OlusturanKullaniciId
                    OR NEW.OlusturulmaZamani IS NOT OLD.OlusturulmaZamani
                BEGIN SELECT RAISE(ABORT,'Randevu rezervasyon bilgileri degistirilemez'); END;

                CREATE TRIGGER TR_Muayene_Tamamlanmis_Ekle BEFORE INSERT ON MuayeneKayitlari
                WHEN NEW.RandevuId IS NOT NULL AND NOT EXISTS (
                    SELECT 1 FROM Randevular r WHERE r.Id=NEW.RandevuId AND r.Durum=4)
                BEGIN SELECT RAISE(ABORT,'Randevu tamamlanmis olmalidir'); END;

                CREATE TRIGGER TR_Muayene_Tamamlanmis_Guncelle BEFORE UPDATE ON MuayeneKayitlari
                WHEN NEW.RandevuId IS NOT NULL AND NOT EXISTS (
                    SELECT 1 FROM Randevular r WHERE r.Id=NEW.RandevuId AND r.Durum=4)
                BEGIN SELECT RAISE(ABORT,'Randevu tamamlanmis olmalidir'); END;

                CREATE TRIGGER TR_Muayene_RandevuSabit BEFORE UPDATE OF RandevuId ON MuayeneKayitlari
                WHEN NEW.RandevuId IS NOT OLD.RandevuId
                BEGIN SELECT RAISE(ABORT,'Muayene randevu bagi degistirilemez'); END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS TR_Muayene_RandevuSabit;
                DROP TRIGGER IF EXISTS TR_Muayene_Tamamlanmis_Guncelle;
                DROP TRIGGER IF EXISTS TR_Muayene_Tamamlanmis_Ekle;
                DROP TRIGGER IF EXISTS TR_Randevu_Snapshot;
                DROP TRIGGER IF EXISTS TR_Randevu_Durum;
                DROP TRIGGER IF EXISTS TR_Randevu_Cakisma_Guncelle;
                DROP TRIGGER IF EXISTS TR_Randevu_Cakisma_Ekle;
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_MuayeneKayitlari_Randevular_RandevuId_EvcilHayvanId_KlinikId_VeterinerId_MuayeneTarihi",
                table: "MuayeneKayitlari");

            migrationBuilder.DropTable(
                name: "Randevular");

            migrationBuilder.DropIndex(
                name: "IX_MuayeneKayitlari_RandevuId",
                table: "MuayeneKayitlari");

            migrationBuilder.DropIndex(
                name: "IX_MuayeneKayitlari_RandevuId_EvcilHayvanId_KlinikId_VeterinerId_MuayeneTarihi",
                table: "MuayeneKayitlari");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Muayene_Kaynak",
                table: "MuayeneKayitlari");

            migrationBuilder.DropColumn(
                name: "RandevuId",
                table: "MuayeneKayitlari");

            migrationBuilder.DropColumn(
                name: "Aktif",
                table: "Klinikler");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Muayene_Kaynak",
                table: "MuayeneKayitlari",
                sql: "\"Kaynak\" = 0");
        }
    }
}

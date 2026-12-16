using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Vetsystem.Data.Migrations;

// Veri veya tablo değiştirmez; eski altı migration korunur.
public partial class EnablePendingAppointmentEditing : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
                DROP TRIGGER TR_Randevu_Snapshot;
                CREATE TRIGGER TR_Randevu_Snapshot BEFORE UPDATE ON Randevular
                WHEN NEW.OlusturanKullaniciId IS NOT OLD.OlusturanKullaniciId
                OR NEW.OlusturulmaZamani IS NOT OLD.OlusturulmaZamani
                OR ((NEW.KlinikId IS NOT OLD.KlinikId OR NEW.EvcilHayvanId IS NOT OLD.EvcilHayvanId
                OR NEW.VeterinerId IS NOT OLD.VeterinerId OR NEW.HizmetId IS NOT OLD.HizmetId
                OR NEW.RandevuTarihi IS NOT OLD.RandevuTarihi
                OR NEW.BaslangicSaati IS NOT OLD.BaslangicSaati OR NEW.BitisSaati IS NOT OLD.BitisSaati
                OR NEW.HizmetSuresiDakika IS NOT OLD.HizmetSuresiDakika OR NEW.HizmetUcreti IS NOT OLD.HizmetUcreti)
                AND NOT (OLD.Durum=0 AND NEW.Durum=0
                AND NEW.SonIslemKullaniciId IS NOT NULL AND NEW.SonIslemZamani IS NOT NULL
                AND NEW.SonIslemZamani IS NOT OLD.SonIslemZamani
                AND NOT EXISTS (SELECT 1 FROM MuayeneKayitlari m WHERE m.RandevuId=OLD.Id)
                AND (NEW.KlinikId IS NOT OLD.KlinikId OR NEW.EvcilHayvanId IS NOT OLD.EvcilHayvanId
                OR NEW.VeterinerId IS NOT OLD.VeterinerId OR NEW.HizmetId IS NOT OLD.HizmetId
                OR NEW.RandevuTarihi IS NOT OLD.RandevuTarihi OR NEW.BaslangicSaati IS NOT OLD.BaslangicSaati)))
                BEGIN SELECT RAISE(ABORT,'Randevu rezervasyon bilgileri degistirilemez'); END;
                """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
                DROP TRIGGER TR_Randevu_Snapshot;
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
                """);
    }
}

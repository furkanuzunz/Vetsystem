using Microsoft.EntityFrameworkCore;
using Vetsystem.Models.Entities;
using Vetsystem.Models.Identity;

namespace Vetsystem.Data;

internal static class RandevuModelConfiguration
{
    internal static void Configure(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Klinik>().Property(k => k.Aktif).HasDefaultValue(true);
        modelBuilder.Entity<Randevu>(entity =>
        {
            entity.ToTable("Randevular", table =>
            {
                table.HasCheckConstraint("CK_Randevu_Durum", "\"Durum\" BETWEEN 0 AND 4");
                table.HasCheckConstraint("CK_Randevu_Sure",
                    "\"HizmetSuresiDakika\" BETWEEN 1 AND 1440");
                table.HasCheckConstraint("CK_Randevu_Ucret",
                    "typeof(\"HizmetUcreti\") = 'integer' AND \"HizmetUcreti\" BETWEEN 0 AND 100000000");
                table.HasCheckConstraint("CK_Randevu_Tarih", "\"RandevuTarihi\" > '0001-01-01'");
                table.HasCheckConstraint("CK_Randevu_Saat",
                    "\"BaslangicSaati\" GLOB '[0-2][0-9]:[0-5][0-9]:00' AND " +
                    "\"BitisSaati\" GLOB '[0-2][0-9]:[0-5][0-9]:00' AND " +
                    "\"BaslangicSaati\" < \"BitisSaati\" AND \"BitisSaati\" < '24:00:00' AND " +
                    "(CAST(substr(\"BitisSaati\",1,2) AS INTEGER)*60 + " +
                    "CAST(substr(\"BitisSaati\",4,2) AS INTEGER) - " +
                    "CAST(substr(\"BaslangicSaati\",1,2) AS INTEGER)*60 - " +
                    "CAST(substr(\"BaslangicSaati\",4,2) AS INTEGER)) = \"HizmetSuresiDakika\"");
                table.HasCheckConstraint("CK_Randevu_Aciklama",
                    "\"Aciklama\" IS NULL OR length(\"Aciklama\") <= 2000");
                table.HasCheckConstraint("CK_Randevu_IslemNotu",
                    "\"IslemNotu\" IS NULL OR length(\"IslemNotu\") <= 1000");
                table.HasCheckConstraint("CK_Randevu_OnayAudit",
                    "(\"OnayRedKullaniciId\" IS NULL AND \"OnayRedZamani\" IS NULL) OR " +
                    "(\"OnayRedKullaniciId\" IS NOT NULL AND \"OnayRedZamani\" IS NOT NULL)");
            });
            entity.HasKey(r => r.Id);
            entity.HasAlternateKey(r => new
                { r.Id, r.EvcilHayvanId, r.KlinikId, r.VeterinerId, r.RandevuTarihi });
            entity.Property(r => r.Durum).HasConversion<int>().IsConcurrencyToken();
            entity.Property(r => r.HizmetUcreti).HasConversion(
                v => checked((long)(v * 100m)), v => v / 100m).HasColumnType("INTEGER");
            entity.Property(r => r.OlusturanKullaniciId).IsRequired();
            entity.Property(r => r.Aciklama).HasMaxLength(2000);
            entity.Property(r => r.IslemNotu).HasMaxLength(1000);
            entity.HasIndex(r => new { r.VeterinerId, r.RandevuTarihi, r.Durum, r.BaslangicSaati });
            entity.HasIndex(r => new { r.KlinikId, r.RandevuTarihi });
            entity.HasIndex(r => new { r.EvcilHayvanId, r.RandevuTarihi });
            entity.HasOne(r => r.KlinikHastaKaydi).WithMany()
                .HasForeignKey(r => new { r.EvcilHayvanId, r.KlinikId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(r => r.Veteriner).WithMany()
                .HasForeignKey(r => new { r.VeterinerId, r.KlinikId })
                .HasPrincipalKey(v => new { v.Id, v.KlinikId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(r => r.Hizmet).WithMany()
                .HasForeignKey(r => new { r.HizmetId, r.KlinikId })
                .HasPrincipalKey(h => new { h.Id, h.KlinikId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ApplicationUser>().WithMany()
                .HasForeignKey(r => r.OlusturanKullaniciId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ApplicationUser>().WithMany()
                .HasForeignKey(r => r.OnayRedKullaniciId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ApplicationUser>().WithMany()
                .HasForeignKey(r => r.SonIslemKullaniciId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<MuayeneKaydi>(entity =>
        {
            entity.HasIndex(m => m.RandevuId).IsUnique()
                .HasFilter("\"RandevuId\" IS NOT NULL");
            entity.HasOne(m => m.Randevu).WithOne(r => r.MuayeneKaydi)
                .HasForeignKey<MuayeneKaydi>(m => new
                    { m.RandevuId, m.EvcilHayvanId, m.KlinikId, m.VeterinerId, m.MuayeneTarihi })
                .HasPrincipalKey<Randevu>(r => new
                    { r.Id, r.EvcilHayvanId, r.KlinikId, r.VeterinerId, r.RandevuTarihi })
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}

using Microsoft.EntityFrameworkCore;
using Vetsystem.Models.Entities;
using Vetsystem.Models.Identity;

namespace Vetsystem.Data;

public static class SaglikModelConfiguration
{
    public static void Configure(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<KlinikHastaKaydi>(entity =>
        {
            entity.ToTable("KlinikHastaKayitlari");
            entity.HasKey(h => new { h.EvcilHayvanId, h.KlinikId });
            entity.HasIndex(h => new { h.KlinikId, h.EvcilHayvanId });
            entity.Property(h => h.OlusturanKullaniciId).IsRequired();
            entity.HasOne(h => h.EvcilHayvan).WithMany()
                .HasForeignKey(h => h.EvcilHayvanId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(h => h.Klinik).WithMany()
                .HasForeignKey(h => h.KlinikId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ApplicationUser>().WithMany()
                .HasForeignKey(h => h.OlusturanKullaniciId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AsiKaydi>(entity =>
        {
            entity.ToTable("AsiKayitlari", table =>
            {
                table.HasCheckConstraint("CK_Asi_Ad",
                    "length(trim(\"AsiAdi\")) BETWEEN 1 AND 120");
                table.HasCheckConstraint("CK_Asi_Tarih",
                    "\"UygulamaTarihi\" > '0001-01-01' AND " +
                    "(\"SonrakiDozTarihi\" IS NULL OR " +
                    "\"SonrakiDozTarihi\" >= \"UygulamaTarihi\")");
                table.HasCheckConstraint("CK_Asi_Aciklama",
                    "\"Aciklama\" IS NULL OR length(\"Aciklama\") <= 2000");
            });
            entity.HasKey(a => a.Id);
            entity.Property(a => a.AsiAdi).IsRequired().HasMaxLength(120);
            entity.Property(a => a.Aciklama).HasMaxLength(2000);
            entity.Property(a => a.OlusturanKullaniciId).IsRequired();
            entity.HasIndex(a => new { a.EvcilHayvanId, a.UygulamaTarihi });
            entity.HasIndex(a => new { a.KlinikId, a.UygulamaTarihi });
            entity.HasIndex(a => a.SonrakiDozTarihi);
            entity.HasOne(a => a.EvcilHayvan).WithMany()
                .HasForeignKey(a => a.EvcilHayvanId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(a => a.KlinikHastaKaydi).WithMany()
                .HasForeignKey(a => new { a.EvcilHayvanId, a.KlinikId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ApplicationUser>().WithMany()
                .HasForeignKey(a => a.OlusturanKullaniciId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MuayeneKaydi>(entity =>
        {
            entity.ToTable("MuayeneKayitlari", table =>
            {
                table.HasCheckConstraint("CK_Muayene_Kaynak",
                    "(\"Kaynak\" = 0 AND \"RandevuId\" IS NULL) OR " +
                    "(\"Kaynak\" = 1 AND \"RandevuId\" IS NOT NULL)");
                table.HasCheckConstraint("CK_Muayene_Tarih",
                    "\"MuayeneTarihi\" > '0001-01-01'");
                table.HasCheckConstraint("CK_Muayene_Sikayet",
                    "length(trim(\"Sikayet\")) BETWEEN 1 AND 1000");
                table.HasCheckConstraint("CK_Muayene_Gozlem",
                    "\"KlinikGozlem\" IS NULL OR " +
                    "length(\"KlinikGozlem\") <= 4000");
                table.HasCheckConstraint("CK_Muayene_Tani",
                    "\"TaniNotu\" IS NULL OR length(\"TaniNotu\") <= 2000");
                table.HasCheckConstraint("CK_Muayene_Tedavi",
                    "\"TedaviOneriNotu\" IS NULL OR " +
                    "length(\"TedaviOneriNotu\") <= 4000");
            });
            entity.HasKey(m => m.Id);
            entity.Property(m => m.Sikayet).IsRequired().HasMaxLength(1000);
            entity.Property(m => m.KlinikGozlem).HasMaxLength(4000);
            entity.Property(m => m.TaniNotu).HasMaxLength(2000);
            entity.Property(m => m.TedaviOneriNotu).HasMaxLength(4000);
            entity.Property(m => m.OlusturanKullaniciId).IsRequired();
            entity.Property(m => m.Kaynak).HasConversion<int>();
            entity.HasIndex(m => new { m.EvcilHayvanId, m.MuayeneTarihi });
            entity.HasIndex(m => new { m.KlinikId, m.MuayeneTarihi });
            entity.HasIndex(m => new { m.VeterinerId, m.MuayeneTarihi });
            entity.HasOne(m => m.EvcilHayvan).WithMany()
                .HasForeignKey(m => m.EvcilHayvanId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(m => m.KlinikHastaKaydi).WithMany()
                .HasForeignKey(m => new { m.EvcilHayvanId, m.KlinikId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(m => m.Veteriner).WithMany()
                .HasForeignKey(m => new { m.VeterinerId, m.KlinikId })
                .HasPrincipalKey(v => new { v.Id, v.KlinikId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ApplicationUser>().WithMany()
                .HasForeignKey(m => m.OlusturanKullaniciId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}

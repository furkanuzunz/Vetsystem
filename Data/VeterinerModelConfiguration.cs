using Microsoft.EntityFrameworkCore;
using Vetsystem.Models.Entities;

namespace Vetsystem.Data;

internal static class VeterinerModelConfiguration
{
    internal static void Configure(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Veteriner>(entity =>
        {
            entity.ToTable("Veterinerler");
            entity.HasAlternateKey(v => new { v.Id, v.KlinikId });
            entity.HasOne(v => v.Klinik).WithMany(k => k.Veterinerler)
                .HasForeignKey(v => v.KlinikId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<Uzmanlik>(entity =>
        {
            entity.ToTable("Uzmanliklar");
            entity.HasIndex(u => u.NormalizeAd).IsUnique();
        });
        modelBuilder.Entity<VeterinerUzmanlik>(entity =>
        {
            entity.ToTable("VeterinerUzmanliklari");
            entity.HasKey(a => new { a.VeterinerId, a.UzmanlikId });
            entity.HasOne(a => a.Veteriner).WithMany(v => v.Uzmanliklar)
                .HasForeignKey(a => a.VeterinerId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(a => a.Uzmanlik).WithMany(u => u.Veterinerler)
                .HasForeignKey(a => a.UzmanlikId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<Hizmet>()
            .HasAlternateKey(h => new { h.Id, h.KlinikId });
        modelBuilder.Entity<VeterinerHizmet>(entity =>
        {
            entity.ToTable("VeterinerHizmetleri");
            entity.HasKey(a => new { a.VeterinerId, a.HizmetId });
            entity.HasOne(a => a.Veteriner).WithMany(v => v.Hizmetler)
                .HasForeignKey(a => new { a.VeterinerId, a.KlinikId })
                .HasPrincipalKey(v => new { v.Id, v.KlinikId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(a => a.Hizmet).WithMany(h => h.Veterinerler)
                .HasForeignKey(a => new { a.HizmetId, a.KlinikId })
                .HasPrincipalKey(h => new { h.Id, h.KlinikId })
                .OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<VeterinerMusaitlik>(entity =>
        {
            entity.ToTable("VeterinerMusaitlikleri", table =>
            {
                table.HasCheckConstraint("CK_Musaitlik_Gun", "\"Gun\" BETWEEN 0 AND 6");
                table.HasCheckConstraint("CK_Musaitlik_Saat",
                    "\"BitisSaati\" > \"BaslangicSaati\" AND " +
                    "\"BaslangicSaati\" >= '00:00:00' AND " +
                    "\"BitisSaati\" < '24:00:00'");
                table.HasCheckConstraint("CK_Musaitlik_Dakika",
                    "\"BaslangicSaati\" GLOB '[0-2][0-9]:[0-5][0-9]:00' AND " +
                    "\"BitisSaati\" GLOB '[0-2][0-9]:[0-5][0-9]:00'");
            });
            entity.HasIndex(m => new
                { m.VeterinerId, m.Gun, m.BaslangicSaati, m.BitisSaati }).IsUnique();
            entity.HasOne(m => m.Veteriner).WithMany(v => v.Musaitlikler)
                .HasForeignKey(m => m.VeterinerId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}

using Microsoft.EntityFrameworkCore;
using Vetsystem.Models.Entities;

namespace Vetsystem.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<HayvanSahibi> HayvanSahipleri => Set<HayvanSahibi>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<HayvanSahibi>(entity =>
        {
            entity.ToTable("HayvanSahipleri");
            entity.HasKey(sahip => sahip.Id);
        });

        modelBuilder.Entity<EvcilHayvan>(entity =>
        {
            entity.ToTable("EvcilHayvanlar", table =>
                table.HasCheckConstraint("CK_EvcilHayvanlar_Kilo",
                    "\"Kilo\" >= 0.01 AND \"Kilo\" <= 1000"));
            entity.HasKey(hayvan => hayvan.Id);

            entity.HasOne(hayvan => hayvan.HayvanSahibi)
                .WithMany(sahip => sahip.EvcilHayvanlar)
                .HasForeignKey(hayvan => hayvan.HayvanSahibiId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}

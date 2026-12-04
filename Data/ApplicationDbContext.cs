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
    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<KlinikCalismaSaati> KlinikCalismaSaatleri => Set<KlinikCalismaSaati>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<Uzmanlik> Uzmanliklar => Set<Uzmanlik>();
    public DbSet<VeterinerUzmanlik> VeterinerUzmanliklari => Set<VeterinerUzmanlik>();
    public DbSet<VeterinerHizmet> VeterinerHizmetleri => Set<VeterinerHizmet>();
    public DbSet<VeterinerMusaitlik> VeterinerMusaitlikleri => Set<VeterinerMusaitlik>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        VeterinerModelConfiguration.Configure(modelBuilder);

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

        modelBuilder.Entity<Klinik>(entity => entity.ToTable("Klinikler"));
        modelBuilder.Entity<KlinikCalismaSaati>(entity =>
        {
            entity.ToTable("KlinikCalismaSaatleri", table =>
            {
                table.HasCheckConstraint("CK_Calisma_Gun", "\"Gun\" BETWEEN 0 AND 6");
                table.HasCheckConstraint("CK_Calisma_Saat",
                    "(\"Kapali\" = 1 AND \"AcilisSaati\" IS NULL AND " +
                    "\"KapanisSaati\" IS NULL) OR (\"Kapali\" = 0 AND " +
                    "\"AcilisSaati\" IS NOT NULL AND \"KapanisSaati\" IS NOT NULL " +
                    "AND \"KapanisSaati\" > \"AcilisSaati\")");
            });
            entity.HasIndex(s => new { s.KlinikId, s.Gun }).IsUnique();
            entity.HasOne(s => s.Klinik).WithMany(k => k.CalismaSaatleri)
                .HasForeignKey(s => s.KlinikId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<Hizmet>(entity =>
        {
            entity.ToTable("Hizmetler", table =>
            {
                table.HasCheckConstraint("CK_Hizmet_Sure",
                    "\"SureDakika\" BETWEEN 1 AND 1440");
                table.HasCheckConstraint("CK_Hizmet_Ucret",
                    "typeof(\"UcretKurus\") = 'integer' AND " +
                    "\"UcretKurus\" BETWEEN 0 AND 100000000");
            });
            // C#'ta decimal TL, SQLite'ta INTEGER kuruş.
            entity.Property(h => h.Ucret).HasColumnName("UcretKurus")
                .HasConversion(v => decimal.ToInt64(v * 100m), v => v / 100m);
            entity.HasOne(h => h.Klinik).WithMany(k => k.Hizmetler)
                .HasForeignKey(h => h.KlinikId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}

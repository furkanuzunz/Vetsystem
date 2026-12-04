using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Data;
using Vetsystem.Models;
using Vetsystem.Models.InputModels;
using Vetsystem.Services;
using Xunit;

namespace Vetsystem.Tests;

public class VeterinerConcurrencyTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ConcurrentOverlappingWritesPersistOnlyOneInterval()
    {
        await using var database = await DiskDatabase.CreateAsync(Ct);
        using var start = new Barrier(2);

        Task<KayitSonucu> Write(MusaitlikInputModel input) => Task.Run(async () =>
        {
            await using var context = database.Context();
            Meet(start, Ct);
            return await new VeterinerYonetimService(context)
                .MusaitlikKaydetAsync(database.VeterinerId, null, input, Ct);
        }, Ct);

        var results = await Task.WhenAll(
            Write(Interval(9, 12)), Write(Interval(10, 13)));

        var accepted = Assert.Single(results, r => r.Basarili);
        FriendlyRejection(Assert.Single(results, r => !r.Basarili));
        await using var read = database.Context();
        var saved = Assert.Single(await read.VeterinerMusaitlikleri
            .AsNoTracking().ToListAsync(Ct));
        Assert.Equal(accepted.Id, saved.Id);
        Assert.Equal(database.VeterinerId, saved.VeterinerId);
        Assert.Equal(DayOfWeek.Monday, saved.Gun);
    }

    [Fact]
    public async Task ClinicNarrowingAndNewIntervalCannotCommitIncompatiblePlans()
    {
        await using var database = await DiskDatabase.CreateAsync(Ct);
        using var start = new Barrier(2);

        var clinicWrite = Task.Run(async () =>
        {
            await using var context = database.Context();
            Meet(start, Ct);
            return await new KlinikYonetimService(context).SaatleriKaydetAsync(
                database.KlinikId, Week(12), Ct);
        }, Ct);
        var intervalWrite = Task.Run(async () =>
        {
            await using var context = database.Context();
            Meet(start, Ct);
            return await new VeterinerYonetimService(context)
                .MusaitlikKaydetAsync(database.VeterinerId, null,
                    Interval(13, 14), Ct);
        }, Ct);
        var results = await Task.WhenAll(clinicWrite, intervalWrite);

        Assert.Single(results, r => r.Basarili);
        FriendlyRejection(Assert.Single(results, r => !r.Basarili));
        await using var read = database.Context();
        var day = await read.KlinikCalismaSaatleri.AsNoTracking()
            .SingleAsync(s => s.KlinikId == database.KlinikId &&
                s.Gun == DayOfWeek.Monday, Ct);
        var intervals = await read.VeterinerMusaitlikleri.AsNoTracking()
            .Where(m => m.VeterinerId == database.VeterinerId)
            .ToListAsync(Ct);
        Assert.False(day.Kapali);
        Assert.Equal(new TimeOnly(9, 0), day.AcilisSaati);
        if (results[0].Basarili)
        {
            Assert.Equal(new TimeOnly(12, 0), day.KapanisSaati);
            Assert.Empty(intervals);
        }
        else
        {
            Assert.Equal(new TimeOnly(18, 0), day.KapanisSaati);
            Assert.Single(intervals);
        }
        Assert.All(intervals, interval =>
        {
            Assert.Equal(day.Gun, interval.Gun);
            Assert.True(interval.BaslangicSaati >=
                day.AcilisSaati.GetValueOrDefault());
            Assert.True(interval.BitisSaati <=
                day.KapanisSaati.GetValueOrDefault());
        });
    }

    private static void Meet(Barrier barrier, CancellationToken cancellationToken)
    {
        if (!barrier.SignalAndWait(TimeSpan.FromSeconds(10), cancellationToken))
            throw new TimeoutException("Eşzamanlı test işlemleri başlayamadı.");
    }

    private static void FriendlyRejection(KayitSonucu result)
    {
        Assert.False(result.Basarili);
        Assert.False(result.Bulunamadi);
        Assert.NotEmpty(result.Hatalar);
        Assert.All(result.Hatalar, error =>
        {
            Assert.False(string.IsNullOrWhiteSpace(error.ErrorMessage));
            Assert.DoesNotContain("SQLite", error.ErrorMessage!);
            Assert.DoesNotContain("Exception", error.ErrorMessage!);
        });
    }

    private static MusaitlikInputModel Interval(int startHour, int endHour) => new()
    {
        Gun = DayOfWeek.Monday,
        BaslangicSaati = new TimeOnly(startHour, 0),
        BitisSaati = new TimeOnly(endHour, 0)
    };

    private static HaftalikCalismaInputModel Week(int closingHour) => new()
    {
        Gunler = HaftaGunleri.Sira.Select(day => new CalismaGunuInputModel
        {
            Gun = day,
            Kapali = day != DayOfWeek.Monday,
            AcilisSaati = day == DayOfWeek.Monday ? new TimeOnly(9, 0) : null,
            KapanisSaati = day == DayOfWeek.Monday
                ? new TimeOnly(closingHour, 0) : null
        }).ToList()
    };

    private sealed class DiskDatabase : IAsyncDisposable
    {
        private readonly string _path = Path.Combine(Path.GetTempPath(),
            $"vetsystem-concurrency-{Guid.NewGuid():N}.db");
        public int KlinikId { get; private set; }
        public int VeterinerId { get; private set; }

        public ApplicationDbContext Context()
        {
            var connectionString = new SqliteConnectionStringBuilder
            {
                DataSource = _path, ForeignKeys = true,
                DefaultTimeout = 3, Pooling = false
            }.ToString();
            return new ApplicationDbContext(
                new DbContextOptionsBuilder<ApplicationDbContext>()
                    .UseSqlite(connectionString).Options);
        }

        public static async Task<DiskDatabase> CreateAsync(
            CancellationToken cancellationToken)
        {
            var database = new DiskDatabase();
            try
            {
                await using var context = database.Context();
                await context.Database.MigrateAsync(cancellationToken);
                var clinic = new KlinikYonetimService(context);
                var clinicResult = await clinic.KlinikKaydetAsync(new()
                {
                    Ad = "Eşzamanlılık Deneme Kliniği", Telefon = "05000000000",
                    Adres = "Yalnız otomatik test için kurgusal adres"
                }, cancellationToken);
                Assert.True(clinicResult.Basarili);
                database.KlinikId = clinicResult.Id!.Value;
                Assert.True((await clinic.SaatleriKaydetAsync(
                    database.KlinikId, Week(18), cancellationToken)).Basarili);
                var vetResult = await new VeterinerYonetimService(context)
                    .KaydetAsync(null, new()
                    {
                        Ad = "Örnek", Soyad = "Hekim", Telefon = "05000000000",
                        KlinikId = database.KlinikId, Aktif = true
                    }, cancellationToken);
                Assert.True(vetResult.Basarili);
                database.VeterinerId = vetResult.Id!.Value;
                return database;
            }
            catch
            {
                await database.DisposeAsync();
                throw;
            }
        }

        public ValueTask DisposeAsync()
        {
            // Havuz kapalıdır; bütün context'ler kapanınca dosya tutulmaz.
            foreach (var suffix in new[] { "", "-wal", "-shm", "-journal" })
                File.Delete(_path + suffix);
            return ValueTask.CompletedTask;
        }
    }
}

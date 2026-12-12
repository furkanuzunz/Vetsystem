using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Data;
using Vetsystem.Models.Entities;
using Vetsystem.Models.InputModels;
using Vetsystem.Security;
using Vetsystem.Services;
using Xunit;

namespace Vetsystem.Tests;

public class AppointmentConcurrencyTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task TwoConnectionsCreatingTheSameSlotPersistOnlyOneBooking()
    {
        await using var data = await DiskData.CreateAsync(false, Ct);
        using var barrier = new Barrier(2);
        Task<KayitSonucu> Write(string user) => Task.Run(async () =>
        {
            await using var db = data.Database(); Meet(barrier);
            return await new RandevuService(db, new TestActor(user, Roller.Admin), data.Clock)
                .OlusturAsync(data.Input(), Ct);
        }, Ct);
        var results = await Task.WhenAll(Write(HealthTestData.AdminId), Write(HealthTestData.VetAId));
        Assert.Single(results, r => r.Basarili);
        Friendly(Assert.Single(results, r => !r.Basarili));
        await using var read = data.Database();
        var row = Assert.Single(await read.Randevular.AsNoTracking().ToListAsync(Ct));
        Assert.Equal(new TimeOnly(10, 0), row.BaslangicSaati);
        Assert.Equal(RandevuDurumu.OnayBekliyor, row.Durum);
        Assert.Equal(60, row.HizmetSuresiDakika);
    }

    [Fact]
    public async Task CompetingApproveAndRejectCannotBothCommit()
    {
        await using var data = await DiskData.CreateAsync(true, Ct);
        using var barrier = new Barrier(2);
        Task<KayitSonucu> Change(RandevuDurumu state) => Task.Run(async () =>
        {
            await using var db = data.Database(); Meet(barrier);
            return await new RandevuService(db, new TestActor(HealthTestData.AdminId, Roller.Admin), data.Clock)
                .DurumDegistirAsync(data.Id, state, "Kurgusal eşzamanlı işlem", Ct);
        }, Ct);
        var results = await Task.WhenAll(Change(RandevuDurumu.Onaylandi), Change(RandevuDurumu.Reddedildi));
        Assert.Single(results, r => r.Basarili); Assert.Single(results, r => !r.Basarili);
        await using var read = data.Database();
        var row = await read.Randevular.SingleAsync(Ct);
        Assert.Contains(row.Durum, new[] { RandevuDurumu.Onaylandi, RandevuDurumu.Reddedildi });
        Assert.Equal(HealthTestData.AdminId, row.OnayRedKullaniciId);
    }

    [Fact]
    public async Task CancellationAndCompetingCreateCannotLeaveTwoReservingRows()
    {
        await using var data = await DiskData.CreateAsync(true, Ct);
        using var barrier = new Barrier(2);
        var cancel = Task.Run(async () =>
        {
            await using var db = data.Database(); Meet(barrier);
            return await new RandevuService(db, new TestActor(HealthTestData.AdminId, Roller.Admin), data.Clock)
                .DurumDegistirAsync(data.Id, RandevuDurumu.IptalEdildi, null, Ct);
        }, Ct);
        var create = Task.Run(async () =>
        {
            await using var db = data.Database(); Meet(barrier);
            return await new RandevuService(db, new TestActor(HealthTestData.AdminId, Roller.Admin), data.Clock)
                .OlusturAsync(data.Input(), Ct);
        }, Ct);
        var results = await Task.WhenAll(cancel, create);
        await using var read = data.Database();
        Assert.True(await read.Randevular.CountAsync(x => x.Durum == RandevuDurumu.OnayBekliyor ||
            x.Durum == RandevuDurumu.Onaylandi || x.Durum == RandevuDurumu.Tamamlandi, Ct) <= 1);
        Assert.True(await read.Randevular.AnyAsync(x => x.Id == data.Id, Ct));
        if (results[0].Basarili)
            Assert.Equal(RandevuDurumu.IptalEdildi, (await read.Randevular.SingleAsync(x => x.Id == data.Id, Ct)).Durum);
    }

    private static void Meet(Barrier barrier)
    {
        if (!barrier.SignalAndWait(TimeSpan.FromSeconds(15), Ct))
            throw new TimeoutException("Kurgusal paralel istekler başlatılamadı.");
    }
    private static void Friendly(KayitSonucu result)
    {
        Assert.False(result.Basarili); Assert.NotEmpty(result.Hatalar);
        foreach (var error in result.Hatalar)
        {
            Assert.DoesNotContain("SQLite", error.ErrorMessage!);
            Assert.DoesNotContain("Exception", error.ErrorMessage!);
        }
    }
    private sealed class DiskData : IAsyncDisposable
    {
        private readonly string path = Path.Combine(Path.GetTempPath(), "vetsystem-appointment-" + Guid.NewGuid().ToString("N") + ".db");
        public TestClinicClock Clock { get; } = new()
        { Bugun = new DateOnly(2030, 6, 3), UtcSimdi = new DateTimeOffset(2030, 6, 3, 5, 0, 0, TimeSpan.Zero) };
        public int Pet { get; private set; }
        public int Vet { get; private set; }
        public int Service { get; private set; }
        public int Id { get; private set; }
        public ApplicationDbContext Database() => new(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(new SqliteConnectionStringBuilder
            { DataSource = path, ForeignKeys = true, Pooling = false, DefaultTimeout = 5 }.ToString()).Options);
        public RandevuInputModel Input() => new()
        { EvcilHayvanId = Pet, VeterinerId = Vet, HizmetId = Service, RandevuTarihi = Clock.Bugun, BaslangicSaati = new TimeOnly(10, 0) };
        public static async Task<DiskData> CreateAsync(bool reserved, CancellationToken ct)
        {
            var result = new DiskData();
            await using var memory = await AppointmentTestData.CreateAsync(ct);
            result.Pet = memory.Health.PetA; result.Vet = memory.Health.VetA; result.Service = memory.ServiceId;
            if (reserved) result.Id = await memory.AddAsync(ct: ct);
            await using var disk = new SqliteConnection("Data Source=" + result.path + ";Pooling=False");
            await disk.OpenAsync(ct);
            ((SqliteConnection)memory.Db.Database.GetDbConnection()).BackupDatabase(disk);
            return result;
        }
        public ValueTask DisposeAsync()
        {
            foreach (var suffix in new[] { "", "-wal", "-shm", "-journal" }) File.Delete(path + suffix);
            return ValueTask.CompletedTask;
        }
    }
}

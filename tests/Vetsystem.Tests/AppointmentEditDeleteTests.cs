using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Vetsystem.Data;
using Vetsystem.Models.Entities;
using Vetsystem.Models.InputModels;
using Vetsystem.Security;
using Vetsystem.Services;
using Xunit;

namespace Vetsystem.Tests;

public class AppointmentEditDeleteTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static async Task<RandevuDuzenleInputModel> Edit(AppointmentTestData d, int id,
        int hour = 14, string? note = "Yeni açıklama")
    {
        var row = (await d.Service().GetirAsync(id, Ct))!;
        return new() { EvcilHayvanId = row.EvcilHayvanId, HizmetId = row.HizmetId,
            VeterinerId = row.VeterinerId, RandevuTarihi = row.RandevuTarihi,
            BaslangicSaati = new TimeOnly(hour, 0), Aciklama = note, KayitSurumu = row.KayitSurumu };
    }

    [Theory]
    [InlineData(HealthTestData.AdminId, Roller.Admin)]
    [InlineData(HealthTestData.MemberAId, Roller.Uye)]
    [InlineData(HealthTestData.VetAId, Roller.Veteriner)]
    public async Task AuthorizedPendingBookingEditKeepsIdCreatorAndUpdatesReservation(string user, string role)
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct);
        var id = await d.AddAsync(ct: Ct);
        Assert.True((await d.Service(user, role).DuzenleAsync(id, await Edit(d, id), Ct)).Basarili);
        var row = await d.Db.Randevular.AsNoTracking().SingleAsync(Ct);
        Assert.Equal(id, row.Id); Assert.Equal(HealthTestData.AdminId, row.OlusturanKullaniciId);
        Assert.Equal(new TimeOnly(14, 0), row.BaslangicSaati);
        Assert.Equal(new TimeOnly(15, 0), row.BitisSaati);
        Assert.Equal(RandevuDurumu.OnayBekliyor, row.Durum);
        Assert.Equal(user, row.SonIslemKullaniciId);
    }

    [Fact]
    public async Task NoteOnlyEditPreservesSnapshotAndNewReservationUsesCurrentPriceAndDuration()
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct); var id = await d.AddAsync(ct: Ct);
        var service = await d.Db.Hizmetler.SingleAsync(h => h.Id == d.ServiceId, Ct);
        service.SureDakika = 30; service.Ucret = 77.25m; await d.Db.SaveChangesAsync(Ct);
        Assert.True((await d.Service().DuzenleAsync(id, await Edit(d, id, 10), Ct)).Basarili);
        var old = await d.Db.Randevular.AsNoTracking().SingleAsync(Ct);
        Assert.Equal(60, old.HizmetSuresiDakika); Assert.Equal(123.45m, old.HizmetUcreti);
        Assert.True((await d.Service().DuzenleAsync(id, await Edit(d, id, 14), Ct)).Basarili);
        var changed = await d.Db.Randevular.AsNoTracking().SingleAsync(Ct);
        Assert.Equal(30, changed.HizmetSuresiDakika); Assert.Equal(77.25m, changed.HizmetUcreti);
        Assert.Equal(new TimeOnly(14, 30), changed.BitisSaati);
    }

    [Theory]
    [InlineData(HealthTestData.MemberBId, Roller.Uye)]
    [InlineData(HealthTestData.VetPeerId, Roller.Veteriner)]
    [InlineData(HealthTestData.VetBId, Roller.Veteriner)]
    public async Task OtherOwnerOrUnassignedVetCannotEditEvenWithTheCorrectRevision(string user, string role)
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct); var id = await d.AddAsync(ct: Ct);
        Assert.True((await d.Service(user, role).DuzenleAsync(id, await Edit(d, id), Ct)).Bulunamadi);
        Assert.Equal(new TimeOnly(10, 0), (await d.Db.Randevular.AsNoTracking().SingleAsync(Ct)).BaslangicSaati);
    }

    [Theory]
    [InlineData(RandevuDurumu.Onaylandi)]
    [InlineData(RandevuDurumu.Tamamlandi)]
    [InlineData(RandevuDurumu.IptalEdildi)]
    [InlineData(RandevuDurumu.Reddedildi)]
    public async Task NonPendingBookingsKeepTheirHistoryAndCannotBeEdited(RandevuDurumu state)
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct); var id = await d.AddAsync(state, ct: Ct);
        var result = await d.Service().DuzenleAsync(id, await Edit(d, id), Ct);
        Assert.Equal(KayitHataTuru.Cakisma, result.HataTuru);
        var row = await d.Db.Randevular.AsNoTracking().SingleAsync(Ct);
        Assert.Equal(state, row.Durum); Assert.Equal(123.45m, row.HizmetUcreti);
        Assert.Equal(60, row.HizmetSuresiDakika);
    }

    [Theory]
    [InlineData("foreign-pet")]
    [InlineData("foreign-vet")]
    [InlineData("foreign-service")]
    [InlineData("past")]
    [InlineData("closed-gap")]
    [InlineData("seconds")]
    [InlineData("zero")]
    [InlineData("long-note")]
    public async Task InvalidEditCannotPersistAChangedOrPartialReservation(string change)
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct); var id = await d.AddAsync(ct: Ct);
        var input = await Edit(d, id);
        switch (change)
        {
            case "foreign-pet": input.EvcilHayvanId = d.Health.PetB; break;
            case "foreign-vet": input.VeterinerId = d.Health.VetB; break;
            case "foreign-service": input.HizmetId = d.ForeignServiceId; break;
            case "past": input.RandevuTarihi = d.Date.AddDays(-1); break;
            case "closed-gap": input.BaslangicSaati = new TimeOnly(12, 0); break;
            case "seconds": input.BaslangicSaati = new TimeOnly(14, 0, 1); break;
            case "zero": input.HizmetId = 0; break;
            case "long-note": input.Aciklama = new string('x', 2001); break;
        }
        Assert.False((await d.Service(HealthTestData.MemberAId, Roller.Uye).DuzenleAsync(id, input, Ct)).Basarili);
        Assert.Equal(new TimeOnly(10, 0), (await d.Db.Randevular.AsNoTracking().SingleAsync(Ct)).BaslangicSaati);
    }

    [Fact]
    public async Task EditExcludesItsOwnSlotButRejectsAnotherBookingAndStaleForms()
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct); var id = await d.AddAsync(ct: Ct);
        var stale = await Edit(d, id, 10);
        Assert.True((await d.Service().DuzenleAsync(id, stale, Ct)).Basarili);
        Assert.Equal(KayitHataTuru.Cakisma, (await d.Service().DuzenleAsync(id, stale, Ct)).HataTuru);
        await d.AddAsync(hour: 14, ct: Ct);
        var result = await d.Service().DuzenleAsync(id, await Edit(d, id, 14), Ct);
        Assert.Equal(KayitHataTuru.Cakisma, result.HataTuru);
        Assert.Equal(new TimeOnly(10, 0), (await d.Db.Randevular.AsNoTracking().SingleAsync(r => r.Id == id, Ct)).BaslangicSaati);
    }

    [Theory]
    [InlineData(RandevuDurumu.IptalEdildi)]
    [InlineData(RandevuDurumu.Reddedildi)]
    public async Task OnlyAdminMayPhysicallyDeleteATerminalBookingAndOtherRecordsRemain(RandevuDurumu state)
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct); var id = await d.AddAsync(state, ct: Ct);
        var revision = (await d.Service().GetirAsync(id, Ct))!.KayitSurumu;
        Assert.True((await d.Service(HealthTestData.MemberAId, Roller.Uye).SilAsync(id, revision, Ct)).Bulunamadi);
        Assert.True((await d.Service(HealthTestData.VetAId, Roller.Veteriner).SilAsync(id, revision, Ct)).Bulunamadi);
        var patients = await d.Db.KlinikHastaKayitlari.CountAsync(Ct);
        var vaccines = await d.Db.AsiKayitlari.CountAsync(Ct);
        Assert.True((await d.Service().SilAsync(id, revision, Ct)).Basarili);
        Assert.Empty(await d.Db.Randevular.ToListAsync(Ct));
        Assert.Equal(patients, await d.Db.KlinikHastaKayitlari.CountAsync(Ct));
        Assert.Equal(vaccines, await d.Db.AsiKayitlari.CountAsync(Ct));
    }

    [Theory]
    [InlineData(RandevuDurumu.OnayBekliyor)]
    [InlineData(RandevuDurumu.Onaylandi)]
    [InlineData(RandevuDurumu.Tamamlandi)]
    public async Task PendingApprovedAndCompletedBookingsCannotBePhysicallyDeleted(RandevuDurumu state)
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct); var id = await d.AddAsync(state, ct: Ct);
        var result = await d.Service().SilAsync(id, (await d.Service().GetirAsync(id, Ct))!.KayitSurumu, Ct);
        Assert.Equal(KayitHataTuru.Cakisma, result.HataTuru);
        Assert.Single(await d.Db.Randevular.ToListAsync(Ct));
    }

    [Fact]
    public async Task CompletedExaminationAndItsBookingCannotBeChangedOrDeleted()
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct);
        var id = await d.AddAsync(RandevuDurumu.Tamamlandi, ct: Ct);
        d.Db.MuayeneKayitlari.Add(new MuayeneKaydi { RandevuId = id,
            EvcilHayvanId = d.Health.PetA, KlinikId = d.Health.ClinicA,
            VeterinerId = d.Health.VetA, MuayeneTarihi = d.Date,
            Sikayet = "Kurgusal bağlı muayene", Kaynak = MuayeneKaynakTuru.Randevu,
            OlusturanKullaniciId = HealthTestData.AdminId, OlusturulmaZamani = d.Clock.UtcSimdi });
        await d.Db.SaveChangesAsync(Ct); d.Db.ChangeTracker.Clear();
        Assert.False((await d.Service().DuzenleAsync(id, await Edit(d, id), Ct)).Basarili);
        Assert.False((await d.Service().SilAsync(id, (await d.Service().GetirAsync(id, Ct))!.KayitSurumu, Ct)).Basarili);
        Assert.True(await d.Db.MuayeneKayitlari.AnyAsync(m => m.RandevuId == id, Ct));
        Assert.True(await d.Db.Randevular.AnyAsync(r => r.Id == id, Ct));
    }

    [Fact]
    public async Task TriggerUpgradeKeepsEveryTableRowAndSevenTriggers()
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct); await d.AddAsync(ct: Ct);
        var migrator = d.Db.GetService<IMigrator>();
        await migrator.MigrateAsync("20261211204120_AddAppointmentSchedulingAndExamLinks", Ct);
        var before = await DataHashes(d.Db);
        await migrator.MigrateAsync(cancellationToken: Ct);
        Assert.Equal(before, await DataHashes(d.Db));
        Assert.Equal(7, (await d.Db.Database.GetAppliedMigrationsAsync(Ct)).Count());
        using var cmd = d.Db.Database.GetDbConnection().CreateCommand();
        cmd.CommandText = "SELECT count(*) FROM sqlite_master WHERE type='trigger'";
        Assert.Equal(7L, await cmd.ExecuteScalarAsync(Ct));
        cmd.CommandText = "PRAGMA integrity_check"; Assert.Equal("ok", await cmd.ExecuteScalarAsync(Ct));
        cmd.CommandText = "PRAGMA foreign_key_check";
        await using var reader = await cmd.ExecuteReaderAsync(Ct); Assert.False(await reader.ReadAsync(Ct));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ConcurrentEditsOrEditAndCreateLeaveExactlyOneReservationInTheTargetSlot(bool create)
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct); var id = await d.AddAsync(ct: Ct);
        var input = await Edit(d, id, 14);
        var directory = Path.Combine(Path.GetTempPath(), "vetsystem-edit-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory); var file = Path.Combine(directory, "race.db");
        try
        {
            await using (var target = new SqliteConnection("Data Source=" + file + ";Pooling=False;Foreign Keys=True"))
            {
                await target.OpenAsync(Ct);
                ((SqliteConnection)d.Db.Database.GetDbConnection()).BackupDatabase(target);
            }
            using var barrier = new Barrier(2);
            Task<KayitSonucu> Run(bool second) => Task.Run(async () =>
            {
                await using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
                    .UseSqlite("Data Source=" + file + ";Pooling=False;Foreign Keys=True").Options);
                var service = new RandevuService(db, new TestActor(HealthTestData.AdminId, Roller.Admin), d.Clock);
                Assert.True(barrier.SignalAndWait(TimeSpan.FromSeconds(15), Ct));
                if (second && create) return await service.OlusturAsync(d.Input(14), Ct);
                return await service.DuzenleAsync(id, input, Ct);
            }, Ct);
            var results = await Task.WhenAll(Run(false), Run(true));
            Assert.Single(results, x => x.Basarili); Assert.Single(results, x => !x.Basarili);
            await using var read = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlite("Data Source=" + file + ";Pooling=False;Foreign Keys=True").Options);
            Assert.Single(await read.Randevular.Where(r => r.BaslangicSaati == new TimeOnly(14, 0)).ToListAsync(Ct));
        }
        finally { Directory.Delete(directory, true); }
    }

    private static async Task<string[]> DataHashes(ApplicationDbContext db)
    {
        using var cmd = db.Database.GetDbConnection().CreateCommand();
        cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%' AND name <> '__EFMigrationsHistory' ORDER BY name";
        var names = new List<string>();
        await using (var reader = await cmd.ExecuteReaderAsync(Ct))
            while (await reader.ReadAsync(Ct)) names.Add(reader.GetString(0));
        var hashes = new List<string>();
        foreach (var name in names)
        {
            cmd.CommandText = "SELECT * FROM \"" + name.Replace("\"", "\"\"") + "\"";
            var rows = new List<string>();
            await using var reader = await cmd.ExecuteReaderAsync(Ct);
            while (await reader.ReadAsync(Ct))
            {
                var values = new object[reader.FieldCount]; reader.GetValues(values);
                rows.Add(JsonSerializer.Serialize(values));
            }
            rows.Sort(StringComparer.Ordinal);
            hashes.Add(name + ":" + Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(rows))));
        }
        return hashes.ToArray();
    }
}

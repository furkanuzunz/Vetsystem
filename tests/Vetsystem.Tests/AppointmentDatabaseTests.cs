using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Models.Entities;
using Vetsystem.Models.InputModels;
using Vetsystem.Services;
using Xunit;

namespace Vetsystem.Tests;

public class AppointmentDatabaseTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("wrong-clinic")]
    [InlineData("wrong-vet")]
    [InlineData("wrong-service")]
    [InlineData("missing-user")]
    [InlineData("bad-state")]
    [InlineData("duration-mismatch")]
    [InlineData("seconds")]
    [InlineData("overlap")]
    public async Task DirectDatabaseWritesCannotBypassAppointmentRelationshipsAndChecks(string kind)
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct);
        if (kind == "overlap") await d.AddAsync(ct: Ct);
        var row = Row(d);
        switch (kind)
        {
            case "wrong-clinic": row.KlinikId = d.Health.ClinicB; break;
            case "wrong-vet": row.VeterinerId = d.Health.VetB; break;
            case "wrong-service": row.HizmetId = d.ForeignServiceId; break;
            case "missing-user": row.OlusturanKullaniciId = "not-a-test-account"; break;
            case "bad-state": row.Durum = (RandevuDurumu)99; break;
            case "duration-mismatch": row.HizmetSuresiDakika = 59; break;
            case "seconds": row.BaslangicSaati = new TimeOnly(10, 0, 1); break;
        }
        d.Db.Randevular.Add(row);
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => d.Db.SaveChangesAsync(Ct));
        Assert.Equal(19, Assert.IsType<SqliteException>(error.InnerException).SqliteErrorCode);
        d.Db.ChangeTracker.Clear();
        Assert.Equal(kind == "overlap" ? 1 : 0, await d.Db.Randevular.CountAsync(Ct));
    }

    [Theory]
    [InlineData("price")]
    [InlineData("duration")]
    [InlineData("date")]
    [InlineData("creator")]
    public async Task AppointmentSnapshotsAndIdentityFieldsAreImmutableInSQLite(string field)
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct);
        await d.AddAsync(ct: Ct);
        var column = field switch { "price" => "HizmetUcreti", "duration" => "HizmetSuresiDakika", "date" => "RandevuTarihi", _ => "OlusturanKullaniciId" };
        var value = field switch { "price" => "90000", "duration" => "90", "date" => "'2030-06-04'", _ => "'health-member-b'" };
        using var command = d.Db.Database.GetDbConnection().CreateCommand();
        command.CommandText = $"UPDATE Randevular SET \"{column}\" = {value}";
        var error = await Assert.ThrowsAsync<SqliteException>(() => command.ExecuteNonQueryAsync(Ct));
        Assert.Equal(19, error.SqliteErrorCode);
        var row = await d.Db.Randevular.AsNoTracking().SingleAsync(Ct);
        Assert.Equal(123.45m, row.HizmetUcreti); Assert.Equal(60, row.HizmetSuresiDakika);
        Assert.Equal(d.Date, row.RandevuTarihi); Assert.Equal(HealthTestData.AdminId, row.OlusturanKullaniciId);
    }

    [Fact]
    public async Task DirectSqlCannotSkipApprovalOrResetATerminalState()
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct);
        var pending = await d.AddAsync(ct: Ct);
        using var command = d.Db.Database.GetDbConnection().CreateCommand();
        command.CommandText = "UPDATE Randevular SET Durum=4 WHERE Id=" + pending;
        Assert.Equal(19, (await Assert.ThrowsAsync<SqliteException>(() => command.ExecuteNonQueryAsync(Ct))).SqliteErrorCode);
        Assert.True((await d.Service().DurumDegistirAsync(pending, RandevuDurumu.Reddedildi, null, Ct)).Basarili);
        command.CommandText = "UPDATE Randevular SET Durum=0 WHERE Id=" + pending;
        Assert.Equal(19, (await Assert.ThrowsAsync<SqliteException>(() => command.ExecuteNonQueryAsync(Ct))).SqliteErrorCode);
        Assert.Equal(RandevuDurumu.Reddedildi, (await d.Db.Randevular.AsNoTracking().SingleAsync(Ct)).Durum);
    }

    [Theory]
    [InlineData("incomplete")]
    [InlineData("wrong-vet")]
    [InlineData("wrong-pet")]
    [InlineData("wrong-date")]
    [InlineData("source-without-link")]
    [InlineData("legacy-with-link")]
    [InlineData("duplicate")]
    public async Task LinkedNotesRequireACompletedBookingMatchingPetClinicVetAndDate(string kind)
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct);
        var id = await d.AddAsync(kind == "incomplete" ? RandevuDurumu.Onaylandi : RandevuDurumu.Tamamlandi, ct: Ct);
        var note = Note(d, id);
        if (kind == "wrong-vet") note.VeterinerId = d.Health.VetPeer;
        if (kind == "wrong-pet") note.EvcilHayvanId = d.Health.OtherOwnerPetInA;
        if (kind == "wrong-date") note.MuayeneTarihi = d.Date.AddDays(-1);
        if (kind == "source-without-link") note.RandevuId = null;
        if (kind == "legacy-with-link") note.Kaynak = MuayeneKaynakTuru.GecmisKayit;
        if (kind == "duplicate")
        { d.Db.MuayeneKayitlari.Add(Note(d, id)); await d.Db.SaveChangesAsync(Ct); d.Db.ChangeTracker.Clear(); }
        d.Db.MuayeneKayitlari.Add(note);
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => d.Db.SaveChangesAsync(Ct));
        Assert.Equal(19, Assert.IsType<SqliteException>(error.InnerException).SqliteErrorCode);
        d.Db.ChangeTracker.Clear();
        Assert.Equal(kind == "duplicate" ? 1 : 0, await d.Db.MuayeneKayitlari.CountAsync(Ct));
    }

    [Fact]
    public async Task ReferencedAppointmentsCannotBeDeletedAndClinicPatientLinksRemainProtected()
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct);
        var id = await d.AddAsync(RandevuDurumu.Tamamlandi, ct: Ct);
        d.Db.MuayeneKayitlari.Add(Note(d, id)); await d.Db.SaveChangesAsync(Ct); d.Db.ChangeTracker.Clear();
        d.Db.Randevular.Remove(await d.Db.Randevular.SingleAsync(Ct));
        await Assert.ThrowsAsync<DbUpdateException>(() => d.Db.SaveChangesAsync(Ct)); d.Db.ChangeTracker.Clear();
        Assert.False((await d.Health.Patients().AyirAsync(d.Health.PetA, d.Health.ClinicA, Ct)).Basarili);
        Assert.Single(await d.Db.Randevular.ToListAsync(Ct));
    }

    [Fact]
    public async Task PendingBookingPreventsPlanOrAssignmentChangesThatWouldInvalidateIt()
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct);
        await d.AddAsync(ct: Ct);
        var vet = new VeterinerYonetimService(d.Db);
        Assert.False((await vet.AtamalariKaydetAsync(d.Health.VetA, new VeterinerAtamaInputModel(), Ct)).Basarili);
        var morning = await d.Db.VeterinerMusaitlikleri.AsNoTracking().SingleAsync(x => x.VeterinerId == d.Health.VetA && x.Gun == d.Date.DayOfWeek && x.BaslangicSaati == new TimeOnly(9, 0), Ct);
        Assert.False((await vet.MusaitlikSilAsync(morning.Id, Ct)).Basarili);
        Assert.False((await vet.MusaitlikKaydetAsync(d.Health.VetA, morning.Id,
            new MusaitlikInputModel { Gun = d.Date.DayOfWeek, BaslangicSaati = new TimeOnly(9, 0), BitisSaati = new TimeOnly(10, 0) }, Ct)).Basarili);
        Assert.False((await new KlinikYonetimService(d.Db).HizmetKaydetAsync(d.ServiceId,
            new HizmetInputModel { Ad = "AppointmentPrimaryOnly", KlinikId = d.Health.ClinicA, SureDakika = 60, Ucret = 123.45m, Aktif = false }, Ct)).Basarili);
        Assert.Equal(RandevuDurumu.OnayBekliyor, (await d.Db.Randevular.AsNoTracking().SingleAsync(Ct)).Durum);
    }

    private static Randevu Row(AppointmentTestData d) => new()
    {
        KlinikId = d.Health.ClinicA, EvcilHayvanId = d.Health.PetA,
        VeterinerId = d.Health.VetA, HizmetId = d.ServiceId,
        RandevuTarihi = d.Date, BaslangicSaati = new TimeOnly(10, 0), BitisSaati = new TimeOnly(11, 0),
        HizmetSuresiDakika = 60, HizmetUcreti = 123.45m, Durum = RandevuDurumu.OnayBekliyor,
        OlusturanKullaniciId = HealthTestData.AdminId, OlusturulmaZamani = d.Clock.UtcSimdi
    };
    private static MuayeneKaydi Note(AppointmentTestData d, int id) => new()
    {
        RandevuId = id, KlinikId = d.Health.ClinicA, EvcilHayvanId = d.Health.PetA,
        VeterinerId = d.Health.VetA, MuayeneTarihi = d.Date, Kaynak = MuayeneKaynakTuru.Randevu,
        Sikayet = "Kurgusal randevu muayene notu", OlusturanKullaniciId = HealthTestData.AdminId,
        OlusturulmaZamani = d.Clock.UtcSimdi
    };
}

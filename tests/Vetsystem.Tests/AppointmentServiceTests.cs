using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Models.Entities;
using Vetsystem.Models.InputModels;
using Vetsystem.Security;
using Vetsystem.Services;
using Xunit;

namespace Vetsystem.Tests;

public class AppointmentServiceTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task VetCannotCreateEvenAnOtherwiseEligibleOwnBookingThroughTheSharedService()
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct);
        var result = await d.Service(HealthTestData.VetAId, Roller.Veteriner)
            .OlusturAsync(d.Input(), Ct);
        Assert.True(result.Bulunamadi);
        Assert.False(result.Basarili);
        Assert.Empty(await d.Db.Randevular.AsNoTracking().ToListAsync(Ct));
        // Aynı girdinin hekim, hizmet veya müsaitlik hatası yüzünden reddedilmediği doğrulanır.
        var member = await d.Service(HealthTestData.MemberAId, Roller.Uye)
            .OlusturAsync(d.Input(), Ct);
        Assert.True(member.Basarili);
        Assert.Single(await d.Db.Randevular.AsNoTracking().ToListAsync(Ct));
    }

    [Fact]
    public async Task CreateSnapshotsServerPriceDurationEndCreatorAndPendingStatus()
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct);
        var input = d.Input();
        var result = await d.Service(HealthTestData.MemberAId, Roller.Uye).OlusturAsync(input, Ct);
        Assert.True(result.Basarili);
        var row = await d.Db.Randevular.AsNoTracking().SingleAsync(Ct);
        Assert.Equal(result.Id, row.Id); Assert.Equal(d.Health.ClinicA, row.KlinikId);
        Assert.Equal(HealthTestData.MemberAId, row.OlusturanKullaniciId);
        Assert.Equal(d.Clock.UtcSimdi, row.OlusturulmaZamani);
        Assert.Equal(RandevuDurumu.OnayBekliyor, row.Durum);
        Assert.Equal(60, row.HizmetSuresiDakika);
        Assert.Equal(123.45m, row.HizmetUcreti);
        Assert.Equal(new TimeOnly(11, 0), row.BitisSaati);
        Assert.Null(row.OnayRedKullaniciId); Assert.Null(row.OnayRedZamani);
        var view = await d.Service().GetirAsync(row.Id, Ct);
        Assert.NotNull(view); Assert.True(view.Onaylanabilir); Assert.False(view.Tamamlanabilir);
    }

    [Theory]
    [InlineData("missing-pet")]
    [InlineData("unregistered-pet")]
    [InlineData("missing-service")]
    [InlineData("foreign-service")]
    [InlineData("unsupported-service")]
    [InlineData("inactive-service")]
    [InlineData("missing-vet")]
    [InlineData("foreign-vet")]
    [InlineData("inactive-vet")]
    [InlineData("inactive-clinic")]
    [InlineData("clinic-closed")]
    [InlineData("vet-not-working")]
    [InlineData("lunch-overrun")]
    [InlineData("closing-overrun")]
    [InlineData("past-day")]
    [InlineData("past-time")]
    [InlineData("missing-date")]
    [InlineData("default-date")]
    [InlineData("missing-time")]
    [InlineData("seconds")]
    [InlineData("description-long")]
    public async Task InvalidAvailabilityOrInputCannotPersistAnAppointment(string kind)
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct);
        var input = d.Input();
        switch (kind)
        {
            case "missing-pet": input.EvcilHayvanId = int.MaxValue; break;
            case "unregistered-pet": input.EvcilHayvanId = d.Health.UnassignedPet; break;
            case "missing-service": input.HizmetId = int.MaxValue; break;
            case "foreign-service": input.HizmetId = d.ForeignServiceId; break;
            case "unsupported-service": input.HizmetId = d.UnsupportedServiceId; break;
            case "inactive-service": (await d.Db.Hizmetler.SingleAsync(x => x.Id == d.ServiceId, Ct)).Aktif = false; break;
            case "missing-vet": input.VeterinerId = int.MaxValue; break;
            case "foreign-vet": input.VeterinerId = d.Health.VetB; break;
            case "inactive-vet": input.VeterinerId = d.Health.InactiveVet; break;
            case "inactive-clinic": (await d.Db.Klinikler.SingleAsync(x => x.Id == d.Health.ClinicA, Ct)).Aktif = false; break;
            case "clinic-closed":
                var closed = await d.Db.KlinikCalismaSaatleri.SingleAsync(x => x.KlinikId == d.Health.ClinicA && x.Gun == d.Date.DayOfWeek, Ct);
                closed.Kapali = true; closed.AcilisSaati = null; closed.KapanisSaati = null; break;
            case "vet-not-working": d.Db.VeterinerMusaitlikleri.RemoveRange(await d.Db.VeterinerMusaitlikleri.Where(x => x.VeterinerId == d.Health.VetA && x.Gun == d.Date.DayOfWeek).ToListAsync(Ct)); break;
            case "lunch-overrun": input.BaslangicSaati = new TimeOnly(11, 30); break;
            case "closing-overrun": input.BaslangicSaati = new TimeOnly(17, 30); break;
            case "past-day": input.RandevuTarihi = d.Date.AddDays(-1); break;
            case "past-time": input.BaslangicSaati = new TimeOnly(7, 30); break;
            case "missing-date": input.RandevuTarihi = null; break;
            case "default-date": input.RandevuTarihi = default(DateOnly); break;
            case "missing-time": input.BaslangicSaati = null; break;
            case "seconds": input.BaslangicSaati = new TimeOnly(10, 0, 1); break;
            default: input.Aciklama = new string('x', 2001); break;
        }
        await d.Db.SaveChangesAsync(Ct); d.Db.ChangeTracker.Clear();
        Assert.False((await d.Service().OlusturAsync(input, Ct)).Basarili);
        Assert.Empty(await d.Db.Randevular.ToListAsync(Ct));
    }

    [Fact]
    public async Task SlotsContainOnlyWholeServiceIntervalsWithinClinicAndSingleVetWindow()
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct);
        var result = await d.Service().UygunSaatlerAsync(d.Health.PetA, d.ServiceId, d.Health.VetA, d.Date, Ct);
        Assert.Contains(new TimeOnly(9, 0), result.BaslangicSaatleri);
        Assert.Contains(new TimeOnly(9, 1), result.BaslangicSaatleri);
        Assert.Contains(new TimeOnly(11, 0), result.BaslangicSaatleri);
        Assert.DoesNotContain(new TimeOnly(11, 1), result.BaslangicSaatleri);
        Assert.DoesNotContain(new TimeOnly(12, 0), result.BaslangicSaatleri);
        Assert.Contains(new TimeOnly(13, 0), result.BaslangicSaatleri);
        Assert.Contains(new TimeOnly(17, 0), result.BaslangicSaatleri);
        Assert.DoesNotContain(new TimeOnly(17, 1), result.BaslangicSaatleri);
        Assert.All(result.BaslangicSaatleri, t =>
            Assert.True(t.AddMinutes(60) <= new TimeOnly(12, 0) ||
                t >= new TimeOnly(13, 0) && t.AddMinutes(60) <= new TimeOnly(18, 0)));
        Assert.Equal(result.BaslangicSaatleri.Distinct().Order(), result.BaslangicSaatleri);
        Assert.Equal(2, result.CalismaAraliklari.Count);
    }

    [Fact]
    public async Task ClinicClosingBoundaryIsAllowedAndAServiceCannotBridgeTwoTouchingVetWindows()
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct);
        Assert.True((await d.Service().OlusturAsync(d.Input(17), Ct)).Basarili);
        d.Db.VeterinerMusaitlikleri.RemoveRange(await d.Db.VeterinerMusaitlikleri.Where(x => x.VeterinerId == d.Health.VetA && x.Gun == d.Date.DayOfWeek).ToListAsync(Ct));
        d.Db.VeterinerMusaitlikleri.AddRange(
            new VeterinerMusaitlik { VeterinerId = d.Health.VetA, Gun = d.Date.DayOfWeek, BaslangicSaati = new TimeOnly(9, 0), BitisSaati = new TimeOnly(9, 30) },
            new VeterinerMusaitlik { VeterinerId = d.Health.VetA, Gun = d.Date.DayOfWeek, BaslangicSaati = new TimeOnly(9, 30), BitisSaati = new TimeOnly(10, 0) });
        await d.Db.SaveChangesAsync(Ct); d.Db.ChangeTracker.Clear();
        Assert.False((await d.Service().OlusturAsync(d.Input(9), Ct)).Basarili);
    }

    [Theory]
    [InlineData(9, 0, true)]
    [InlineData(9, 1, false)]
    [InlineData(9, 30, false)]
    [InlineData(10, 0, false)]
    [InlineData(10, 30, false)]
    [InlineData(11, 0, true)]
    public async Task HalfOpenConflictFormulaAcceptsOnlyNonOverlappingIntervals(int hour, int minute, bool accepted)
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct);
        await d.AddAsync(ct: Ct);
        var result = await d.Service().OlusturAsync(d.Input(hour, minute), Ct);
        Assert.Equal(accepted, result.Basarili);
        Assert.Equal(accepted ? 2 : 1, await d.Db.Randevular.CountAsync(Ct));
    }

    [Theory]
    [InlineData(RandevuDurumu.OnayBekliyor, false)]
    [InlineData(RandevuDurumu.Onaylandi, false)]
    [InlineData(RandevuDurumu.Tamamlandi, false)]
    [InlineData(RandevuDurumu.Reddedildi, true)]
    [InlineData(RandevuDurumu.IptalEdildi, true)]
    public async Task ReservingStatesBlockTheSlotAndRejectedOrCancelledHistoryReleasesIt(RandevuDurumu state, bool accepted)
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct);
        await d.AddAsync(state, ct: Ct);
        Assert.Equal(accepted, (await d.Service().OlusturAsync(d.Input(), Ct)).Basarili);
        Assert.Equal(accepted ? 2 : 1, await d.Db.Randevular.CountAsync(Ct));
    }

    [Fact]
    public async Task ASlotQueryDoesNotReserveAndCreationRechecksTheDatabase()
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct);
        var choices = await d.Service().UygunSaatlerAsync(d.Health.PetA, d.ServiceId, d.Health.VetA, d.Date, Ct);
        Assert.Contains(new TimeOnly(10, 0), choices.BaslangicSaatleri);
        Assert.Empty(await d.Db.Randevular.ToListAsync(Ct));
        await d.AddAsync(ct: Ct);
        Assert.False((await d.Service().OlusturAsync(d.Input(), Ct)).Basarili);
        var fresh = await d.Service().UygunSaatlerAsync(d.Health.PetA, d.ServiceId, d.Health.VetA, d.Date, Ct);
        Assert.DoesNotContain(new TimeOnly(10, 0), fresh.BaslangicSaatleri);
        Assert.Single(await d.Db.Randevular.ToListAsync(Ct));
    }

    [Fact]
    public async Task WallClockIsIstanbulAndAnAppointmentMustStartStrictlyAfterNow()
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct);
        await d.SetNowAsync(9);
        var hours = await d.Service().UygunSaatlerAsync(d.Health.PetA, d.ServiceId, d.Health.VetA, d.Date, Ct);
        Assert.DoesNotContain(new TimeOnly(9, 0), hours.BaslangicSaatleri);
        Assert.Contains(new TimeOnly(9, 1), hours.BaslangicSaatleri);
        Assert.False((await d.Service().OlusturAsync(d.Input(9), Ct)).Basarili);
        Assert.True((await d.Service().OlusturAsync(d.Input(9, 1), Ct)).Basarili);
        var row = await d.Db.Randevular.SingleAsync(Ct);
        Assert.Equal(d.Date, row.RandevuTarihi);
        Assert.Equal(new TimeOnly(9, 1), row.BaslangicSaati);
        Assert.Equal(TimeSpan.Zero, row.OlusturulmaZamani.Offset);
    }

    [Fact]
    public async Task PriceAndDurationSnapshotsSurviveServiceChangesAndApprovalUsesTheSnapshot()
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct);
        var created = await d.Service().OlusturAsync(d.Input(11), Ct);
        Assert.True(created.Basarili);
        var service = await d.Db.Hizmetler.SingleAsync(x => x.Id == d.ServiceId, Ct);
        service.SureDakika = 120; service.Ucret = 999.99m;
        await d.Db.SaveChangesAsync(Ct); d.Db.ChangeTracker.Clear();
        Assert.True((await d.Service().DurumDegistirAsync(created.Id!.Value, RandevuDurumu.Onaylandi, null, Ct)).Basarili);
        var row = await d.Db.Randevular.SingleAsync(Ct);
        Assert.Equal(60, row.HizmetSuresiDakika); Assert.Equal(123.45m, row.HizmetUcreti);
        Assert.Equal(new TimeOnly(12, 0), row.BitisSaati);
        Assert.Single(await d.Db.Randevular.Where(x => x.HizmetUcreti >= 123.44m && x.HizmetUcreti <= 123.46m).ToListAsync(Ct));
        var property = d.Db.Model.FindEntityType(typeof(Randevu))!.FindProperty(nameof(Randevu.HizmetUcreti))!;
        using var command = d.Db.Database.GetDbConnection().CreateCommand();
        var column = property.GetColumnName();
        command.CommandText = $"SELECT typeof(\"{column}\"), \"{column}\" FROM Randevular";
        await using var reader = await command.ExecuteReaderAsync(Ct);
        Assert.True(await reader.ReadAsync(Ct)); Assert.Equal("integer", reader.GetString(0));
        Assert.Equal(12345L, reader.GetInt64(1));
    }

    [Theory]
    [InlineData("inactive-service")]
    [InlineData("closed-clinic")]
    [InlineData("unassigned-vet")]
    public async Task ApprovalRevalidatesEligibilitySinceTheOriginalReservation(string reason)
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct);
        var id = await d.AddAsync(ct: Ct);
        if (reason == "inactive-service") (await d.Db.Hizmetler.SingleAsync(x => x.Id == d.ServiceId, Ct)).Aktif = false;
        else if (reason == "closed-clinic")
        {
            var day = await d.Db.KlinikCalismaSaatleri.SingleAsync(x => x.KlinikId == d.Health.ClinicA && x.Gun == d.Date.DayOfWeek, Ct);
            day.Kapali = true; day.AcilisSaati = null; day.KapanisSaati = null;
        }
        else d.Db.VeterinerHizmetleri.Remove(await d.Db.VeterinerHizmetleri.SingleAsync(x => x.VeterinerId == d.Health.VetA && x.HizmetId == d.ServiceId, Ct));
        await d.Db.SaveChangesAsync(Ct); d.Db.ChangeTracker.Clear();
        Assert.False((await d.Service().DurumDegistirAsync(id, RandevuDurumu.Onaylandi, null, Ct)).Basarili);
        Assert.Equal(RandevuDurumu.OnayBekliyor, (await d.Db.Randevular.SingleAsync(Ct)).Durum);
    }

    [Fact]
    public async Task ApprovalAndCompletionKeepAuditAndTerminalStatesCannotBeReset()
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct);
        var id = await d.AddAsync(creator: HealthTestData.MemberAId, ct: Ct);
        var vet = d.Service(HealthTestData.VetAId, Roller.Veteriner);
        Assert.True((await vet.DurumDegistirAsync(id, RandevuDurumu.Onaylandi, "Kurgusal onay", Ct)).Basarili);
        Assert.False((await vet.DurumDegistirAsync(id, RandevuDurumu.Tamamlandi, null, Ct)).Basarili);
        await d.SetNowAsync(11);
        Assert.True((await vet.DurumDegistirAsync(id, RandevuDurumu.Tamamlandi, "Kurgusal tamamlanma", Ct)).Basarili);
        var row = await d.Db.Randevular.AsNoTracking().SingleAsync(Ct);
        Assert.Equal(HealthTestData.MemberAId, row.OlusturanKullaniciId);
        Assert.Equal(HealthTestData.VetAId, row.OnayRedKullaniciId);
        Assert.Equal(HealthTestData.VetAId, row.SonIslemKullaniciId);
        Assert.Equal(d.Clock.UtcSimdi, row.SonIslemZamani);
        foreach (var target in Enum.GetValues<RandevuDurumu>())
            Assert.False((await vet.DurumDegistirAsync(id, target, null, Ct)).Basarili);
        Assert.Equal(RandevuDurumu.Tamamlandi, (await d.Db.Randevular.AsNoTracking().SingleAsync(Ct)).Durum);
    }

    [Theory]
    [InlineData(RandevuDurumu.OnayBekliyor)]
    [InlineData(RandevuDurumu.Onaylandi)]
    public async Task MemberMayCancelOwnFutureBookingAndHistoryRemains(RandevuDurumu original)
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct);
        var id = await d.AddAsync(original, creator: HealthTestData.MemberAId, ct: Ct);
        Assert.True((await d.Service(HealthTestData.MemberAId, Roller.Uye)
            .DurumDegistirAsync(id, RandevuDurumu.IptalEdildi, "Kurgusal iptal", Ct)).Basarili);
        var cancelled = await d.Db.Randevular.AsNoTracking().SingleAsync(Ct);
        Assert.Equal(RandevuDurumu.IptalEdildi, cancelled.Durum);
        Assert.Equal(HealthTestData.MemberAId, cancelled.SonIslemKullaniciId);
        Assert.True((await d.Service().OlusturAsync(d.Input(), Ct)).Basarili);
        Assert.Equal(2, await d.Db.Randevular.CountAsync(Ct));
    }

    [Theory]
    [InlineData(RandevuDurumu.Onaylandi)]
    [InlineData(RandevuDurumu.Reddedildi)]
    [InlineData(RandevuDurumu.Tamamlandi)]
    public async Task MemberCannotApproveRejectOrCompleteTheirOwnBooking(RandevuDurumu target)
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct);
        var id = await d.AddAsync(creator: HealthTestData.MemberAId, ct: Ct);
        Assert.False((await d.Service(HealthTestData.MemberAId, Roller.Uye).DurumDegistirAsync(id, target, null, Ct)).Basarili);
        Assert.Equal(RandevuDurumu.OnayBekliyor, (await d.Db.Randevular.SingleAsync(Ct)).Durum);
    }

    [Fact]
    public async Task StartedBookingCannotBeCancelledAndUnknownStateCannotBeAssigned()
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct);
        var id = await d.AddAsync(ct: Ct); await d.SetNowAsync(10);
        Assert.False((await d.Service().DurumDegistirAsync(id, RandevuDurumu.IptalEdildi, null, Ct)).Basarili);
        Assert.False((await d.Service().DurumDegistirAsync(id, (RandevuDurumu)99, null, Ct)).Basarili);
        Assert.False((await d.Service().DurumDegistirAsync(int.MaxValue, RandevuDurumu.Onaylandi, null, Ct)).Basarili);
        Assert.Equal(RandevuDurumu.OnayBekliyor, (await d.Db.Randevular.SingleAsync(Ct)).Durum);
    }

    [Fact]
    public async Task RejectionAuditKeepsOriginalHistoryAndReleasesTheSlot()
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct);
        var id = await d.AddAsync(ct: Ct);
        Assert.True((await d.Service(HealthTestData.VetAId, Roller.Veteriner).DurumDegistirAsync(id, RandevuDurumu.Reddedildi, "Kurgusal red", Ct)).Basarili);
        var row = await d.Db.Randevular.AsNoTracking().SingleAsync(Ct);
        Assert.Equal(RandevuDurumu.Reddedildi, row.Durum);
        Assert.Equal(HealthTestData.VetAId, row.OnayRedKullaniciId);
        Assert.Equal(d.Clock.UtcSimdi, row.OnayRedZamani);
        Assert.Equal("Kurgusal red", row.IslemNotu);
        Assert.True((await d.Service().OlusturAsync(d.Input(), Ct)).Basarili);
        Assert.Equal(2, await d.Db.Randevular.CountAsync(Ct));
    }

    [Fact]
    public async Task MembersAndVetsCannotReadOrMutateAppointmentsOutsideTheirObjectScope()
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct);
        var own = await d.AddAsync(creator: HealthTestData.MemberAId, ct: Ct);
        var foreign = await d.AddAsync(pet: d.Health.PetB, clinic: d.Health.ClinicB,
            vet: d.Health.VetB, service: d.ForeignServiceId, creator: HealthTestData.MemberBId, ct: Ct);
        var peer = await d.AddAsync(pet: d.Health.OtherOwnerPetInA, vet: d.Health.VetPeer,
            creator: HealthTestData.MemberBId, ct: Ct);
        var member = d.Service(HealthTestData.MemberAId, Roller.Uye);
        var vet = d.Service(HealthTestData.VetAId, Roller.Veteriner);
        Assert.Equal(new[] { own }, (await member.ListeleAsync(null, null, null, Ct)).Select(x => x.Id));
        Assert.Equal(new[] { own }, (await vet.ListeleAsync(null, null, null, Ct)).Select(x => x.Id));
        foreach (var forbidden in new[] { foreign, peer })
        {
            Assert.Null(await member.GetirAsync(forbidden, Ct)); Assert.Null(await vet.GetirAsync(forbidden, Ct));
            Assert.False((await member.DurumDegistirAsync(forbidden, RandevuDurumu.IptalEdildi, null, Ct)).Basarili);
            Assert.False((await vet.DurumDegistirAsync(forbidden, RandevuDurumu.Onaylandi, null, Ct)).Basarili);
        }
        var stolen = d.Input(); stolen.EvcilHayvanId = d.Health.OtherOwnerPetInA;
        Assert.False((await member.OlusturAsync(stolen, Ct)).Basarili);
        stolen = d.Input(); stolen.VeterinerId = d.Health.VetPeer;
        Assert.False((await vet.OlusturAsync(stolen, Ct)).Basarili);
        Assert.Equal(3, await d.Db.Randevular.CountAsync(Ct));
    }

    [Theory]
    [InlineData(null, null, false)]
    [InlineData(null, "Admin", true)]
    [InlineData("unknown", "Unknown", true)]
    public async Task MissingIdentityOrUnknownRoleFailsClosed(string? user, string? role, bool authenticated)
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct);
        var service = new RandevuService(d.Db, new TestActor(user, role, authenticated), d.Clock);
        Assert.Empty(await service.ListeleAsync(null, null, null, Ct));
        Assert.Null(await service.GetirAsync(int.MaxValue, Ct));
        Assert.False((await service.OlusturAsync(d.Input(), Ct)).Basarili);
        Assert.Empty((await service.SecenekleriGetirAsync(null, null, Ct)).Hayvanlar);
        Assert.Empty((await service.UygunSaatlerAsync(d.Health.PetA, d.ServiceId, d.Health.VetA, d.Date, Ct)).BaslangicSaatleri);
    }

    [Fact]
    public async Task SelectorsAndFiltersAreScopedToCurrentPetClinicAndAssignedVet()
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct);
        var member = d.Service(HealthTestData.MemberAId, Roller.Uye);
        var choices = await member.SecenekleriGetirAsync(d.Health.PetA, d.ServiceId, Ct);
        Assert.DoesNotContain(choices.Hayvanlar, x => x.Id == d.Health.PetB || x.Id == d.Health.OtherOwnerPetInA);
        Assert.DoesNotContain(choices.Hizmetler, x => x.KlinikId == d.Health.ClinicB);
        Assert.All(choices.Veterinerler, x => Assert.Equal(d.Health.ClinicA, x.KlinikId));
        Assert.DoesNotContain(choices.Veterinerler, x => x.Id == d.Health.InactiveVet || x.Id == d.Health.VetB);
        var a = await d.AddAsync(ct: Ct);
        await d.AddAsync(RandevuDurumu.Reddedildi, hour: 13, ct: Ct);
        await d.AddAsync(hour: 10, date: d.Date.AddDays(1), ct: Ct);
        Assert.Equal(new[] { a }, (await d.Service().ListeleAsync(d.Date, d.Health.VetA, RandevuDurumu.OnayBekliyor, Ct)).Select(x => x.Id));
    }

    [Fact]
    public async Task CompletedBookingCreatesExactlyOneConsistentExamAndLegacyHistoryStillWorks()
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct);
        var id = await d.AddAsync(RandevuDurumu.Onaylandi, ct: Ct);
        var input = Notes();
        Assert.False((await d.Examinations().RandevudanKaydetAsync(id, input, Ct)).Basarili);
        await d.SetNowAsync(11);
        Assert.True((await d.Service().DurumDegistirAsync(id, RandevuDurumu.Tamamlandi, null, Ct)).Basarili);
        var result = await d.Examinations(HealthTestData.VetAId, Roller.Veteriner).RandevudanKaydetAsync(id, input, Ct);
        Assert.True(result.Basarili);
        var row = await d.Db.MuayeneKayitlari.SingleAsync(Ct);
        Assert.Equal(id, row.RandevuId); Assert.Equal(MuayeneKaynakTuru.Randevu, row.Kaynak);
        Assert.Equal(d.Health.PetA, row.EvcilHayvanId); Assert.Equal(d.Health.ClinicA, row.KlinikId);
        Assert.Equal(d.Health.VetA, row.VeterinerId); Assert.Equal(d.Date, row.MuayeneTarihi);
        Assert.Equal(HealthTestData.VetAId, row.OlusturanKullaniciId);
        Assert.False((await d.Examinations().RandevudanKaydetAsync(id, input, Ct)).Basarili);
        Assert.Single(await d.Db.MuayeneKayitlari.ToListAsync(Ct));
        Assert.True((await d.Health.Examinations().KaydetAsync(null, d.Health.ExaminationInput(), Ct)).Basarili);
        Assert.Contains(await d.Db.MuayeneKayitlari.ToListAsync(Ct), x => x.Kaynak == MuayeneKaynakTuru.GecmisKayit && x.RandevuId == null);
    }

    [Theory]
    [InlineData("member")]
    [InlineData("peer-vet")]
    [InlineData("foreign-vet")]
    public async Task OnlyAdminOrAssignedVetCanAttachNotesToACompletedBooking(string kind)
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct);
        var id = await d.AddAsync(RandevuDurumu.Tamamlandi, ct: Ct);
        var user = kind == "member" ? HealthTestData.MemberAId : kind == "peer-vet" ? HealthTestData.VetPeerId : HealthTestData.VetBId;
        Assert.False((await d.Examinations(user, kind == "member" ? Roller.Uye : Roller.Veteriner).RandevudanKaydetAsync(id, Notes(), Ct)).Basarili);
        Assert.Empty(await d.Db.MuayeneKayitlari.ToListAsync(Ct));
    }

    [Fact]
    public async Task LinkedExaminationCannotBeMovedToAnotherDateOrVetByLegacyEditing()
    {
        await using var d = await AppointmentTestData.CreateAsync(Ct);
        var id = await d.AddAsync(RandevuDurumu.Tamamlandi, ct: Ct); await d.SetNowAsync(11);
        var created = await d.Examinations().RandevudanKaydetAsync(id, Notes(), Ct);
        Assert.True(created.Basarili);
        var edit = d.Health.ExaminationInput(); edit.MuayeneTarihi = d.Date.AddDays(-1);
        Assert.False((await d.Examinations().KaydetAsync(created.Id, edit, Ct)).Basarili);
        edit.MuayeneTarihi = d.Date; edit.VeterinerId = d.Health.VetPeer;
        Assert.False((await d.Examinations().KaydetAsync(created.Id, edit, Ct)).Basarili);
        var row = await d.Db.MuayeneKayitlari.SingleAsync(Ct);
        Assert.Equal(id, row.RandevuId); Assert.Equal(d.Date, row.MuayeneTarihi); Assert.Equal(d.Health.VetA, row.VeterinerId);
    }

    internal static RandevuMuayeneInputModel Notes() => new()
    { Sikayet = "Kurgusal randevu başvurusu", KlinikGozlem = "Kurgusal gözlem", TaniNotu = "Kurgusal tanı", TedaviOneriNotu = "Kurgusal öneri" };
}

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Models.Entities;
using Vetsystem.Models.InputModels;
using Vetsystem.Security;
using Vetsystem.Services;
using Xunit;

namespace Vetsystem.Tests;

public class HealthServiceTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AdminVaccineCrudKeepsTheTrustedCreatorAndManualNextDose()
    {
        await using var data = await HealthTestData.CreateAsync(Ct);
        var service = data.Vaccines(); var input = data.VaccineInput();
        var created = await service.KaydetAsync(null, input, Ct);
        Assert.True(created.Basarili); var id = created.Id!.Value;
        var saved = await data.Db.AsiKayitlari.AsNoTracking().SingleAsync(Ct);
        Assert.Equal(HealthTestData.AdminId, saved.OlusturanKullaniciId);
        Assert.Equal(data.Clock.UtcSimdi, saved.OlusturulmaZamani);
        Assert.Equal(input.SonrakiDozTarihi, saved.SonrakiDozTarihi);
        var view = await service.GetirAsync(id, Ct); Assert.NotNull(view);
        Assert.True(view.Duzenlenebilir); Assert.True(view.Silinebilir);
        input.AsiAdi = "Güncellenmiş kurgusal aşı";
        input.SonrakiDozTarihi = null; input.Aciklama = null;
        Assert.True((await service.KaydetAsync(id, input, Ct)).Basarili);
        data.Db.ChangeTracker.Clear();
        var changed = await data.Db.AsiKayitlari.SingleAsync(Ct);
        Assert.Equal(input.AsiAdi, changed.AsiAdi);
        Assert.Null(changed.SonrakiDozTarihi);
        Assert.Equal(HealthTestData.AdminId, changed.OlusturanKullaniciId);
        Assert.Equal(saved.OlusturulmaZamani, changed.OlusturulmaZamani);
        Assert.True((await service.SilAsync(id, Ct)).Basarili);
        Assert.Empty(await data.Db.AsiKayitlari.ToListAsync(Ct));
        Assert.True(await data.Db.KlinikHastaKayitlari.AnyAsync(
            x => x.EvcilHayvanId == data.PetA && x.KlinikId == data.ClinicA, Ct));
    }

    [Theory]
    [InlineData("name-missing")]
    [InlineData("name-long")]
    [InlineData("date-missing")]
    [InlineData("date-default")]
    [InlineData("date-future")]
    [InlineData("next-earlier")]
    [InlineData("description-long")]
    [InlineData("pet-missing")]
    [InlineData("pet-unassigned")]
    [InlineData("wrong-clinic")]
    [InlineData("clinic-missing")]
    public async Task InvalidVaccineInputsDoNotPersistAPartialRecord(string kind)
    {
        await using var data = await HealthTestData.CreateAsync(Ct);
        var input = data.VaccineInput();
        switch (kind)
        {
            case "name-missing": input.AsiAdi = " "; break;
            case "name-long": input.AsiAdi = new string('x', 121); break;
            case "date-missing": input.UygulamaTarihi = null; break;
            case "date-default": input.UygulamaTarihi = default(DateOnly); break;
            case "date-future": input.UygulamaTarihi = data.Clock.Bugun.AddDays(1); break;
            case "next-earlier": input.SonrakiDozTarihi = input.UygulamaTarihi!.Value.AddDays(-1); break;
            case "description-long": input.Aciklama = new string('x', 2001); break;
            case "pet-missing": input.EvcilHayvanId = int.MaxValue; break;
            case "pet-unassigned": input.EvcilHayvanId = data.UnassignedPet; break;
            case "wrong-clinic": input.KlinikId = data.ClinicB; break;
            default: input.KlinikId = int.MaxValue; break;
        }
        Assert.False((await data.Vaccines().KaydetAsync(null, input, Ct)).Basarili);
        Assert.Empty(await data.Db.AsiKayitlari.ToListAsync(Ct));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OptionalNextDoseMayBeOmittedOrEqualToApplicationDate(bool sameDay)
    {
        await using var data = await HealthTestData.CreateAsync(Ct);
        var input = data.VaccineInput(); input.Aciklama = null;
        input.SonrakiDozTarihi = sameDay ? input.UygulamaTarihi : null;
        Assert.True((await data.Vaccines().KaydetAsync(null, input, Ct)).Basarili);
        Assert.Equal(input.SonrakiDozTarihi,
            (await data.Db.AsiKayitlari.SingleAsync(Ct)).SonrakiDozTarihi);
    }

    [Fact]
    public async Task VaccineFilterOrderingAndUpcomingWindowUseOnlyEnteredDates()
    {
        await using var d = await HealthTestData.CreateAsync(Ct);
        var today = await d.AddVaccineAsync(d.PetA, d.ClinicA, HealthTestData.AdminId,
            "DueToday", Ct, d.Clock.Bugun.AddDays(-10), d.Clock.Bugun);
        var day30 = await d.AddVaccineAsync(d.PetA, d.ClinicA, HealthTestData.AdminId,
            "DueDay30", Ct, d.Clock.Bugun.AddDays(-8), d.Clock.Bugun.AddDays(30));
        var day31 = await d.AddVaccineAsync(d.PetA, d.ClinicA, HealthTestData.AdminId,
            "DueDay31", Ct, d.Clock.Bugun.AddDays(-6), d.Clock.Bugun.AddDays(31));
        var past = await d.AddVaccineAsync(d.PetA, d.ClinicA, HealthTestData.AdminId,
            "DuePast", Ct, d.Clock.Bugun.AddDays(-4), d.Clock.Bugun.AddDays(-1));
        var noDate = await d.AddVaccineAsync(d.PetA, d.ClinicA, HealthTestData.AdminId,
            "NoNextDate", Ct, d.Clock.Bugun.AddDays(-2));
        await d.AddVaccineAsync(d.PetB, d.ClinicB, HealthTestData.AdminId,
            "OtherPet", Ct, d.Clock.Bugun.AddDays(-1), d.Clock.Bugun);
        var service = d.Vaccines();
        var newest = await service.ListeleAsync(d.PetA, false, false, Ct);
        Assert.Equal(new[] { noDate, past, day31, day30, today }, newest.Select(x => x.Id));
        Assert.Equal(newest.Reverse().Select(x => x.Id),
            (await service.ListeleAsync(d.PetA, true, false, Ct)).Select(x => x.Id));
        Assert.Equal(new[] { day30, today },
            (await service.ListeleAsync(d.PetA, false, true, Ct)).Select(x => x.Id));
        Assert.All(newest.Where(x => x.Id == today || x.Id == day30), x => Assert.True(x.Yaklasiyor));
        Assert.All(newest.Where(x => x.Id == day31 || x.Id == past || x.Id == noDate),
            x => Assert.False(x.Yaklasiyor));
        Assert.Equal(6, (await service.ListeleAsync(null, false, false, Ct)).Count);
    }

    [Fact]
    public async Task MemberReadsTheirPetsAcrossClinicsButCannotWriteAnyClinicalRecord()
    {
        await using var d = await HealthTestData.CreateAsync(Ct);
        var own = await d.AddVaccineAsync(d.PetA, d.ClinicA, HealthTestData.AdminId, "Own", Ct);
        await d.AddVaccineAsync(d.SharedPet, d.ClinicB, HealthTestData.VetBId, "SharedOtherClinic", Ct);
        var foreign = await d.AddVaccineAsync(d.OtherOwnerPetInA, d.ClinicA,
            HealthTestData.VetAId, "ForeignOwnerSameClinic", Ct);
        var ownExam = await d.AddExaminationAsync(d.PetA, d.ClinicA, d.VetA,
            HealthTestData.VetAId, "OwnExam", Ct);
        var foreignExam = await d.AddExaminationAsync(d.PetB, d.ClinicB, d.VetB,
            HealthTestData.VetBId, "ForeignExam", Ct);
        var vaccines = d.Vaccines(HealthTestData.MemberAId, Roller.Uye);
        var exams = d.Examinations(HealthTestData.MemberAId, Roller.Uye);
        Assert.Equal(2, (await vaccines.ListeleAsync(null, false, false, Ct)).Count);
        Assert.Null(await vaccines.GetirAsync(foreign, Ct));
        Assert.Null(await exams.GetirAsync(foreignExam, Ct));
        Assert.NotNull(await exams.GetirAsync(ownExam, Ct));
        Assert.All(await vaccines.ListeleAsync(null, false, false, Ct), x =>
        { Assert.False(x.Duzenlenebilir); Assert.False(x.Silinebilir); });
        Assert.False((await vaccines.KaydetAsync(null, d.VaccineInput(), Ct)).Basarili);
        Assert.False((await vaccines.KaydetAsync(own, d.VaccineInput(), Ct)).Basarili);
        Assert.False((await vaccines.SilAsync(own, Ct)).Basarili);
        Assert.False((await exams.KaydetAsync(null, d.ExaminationInput(), Ct)).Basarili);
        Assert.False((await exams.KaydetAsync(ownExam, d.ExaminationInput(), Ct)).Basarili);
        Assert.False((await exams.SilAsync(ownExam, Ct)).Basarili);
        var patients = d.Patients(HealthTestData.MemberAId, Roller.Uye);
        Assert.False((await patients.BaglaAsync(new()
            { EvcilHayvanId = d.UnassignedPet, KlinikId = d.ClinicA }, Ct)).Basarili);
        Assert.False((await patients.AyirAsync(d.PetA, d.ClinicA, Ct)).Basarili);
    }

    [Fact]
    public async Task VetQueriesAreClinicScopedEvenForASharedPetAndOnlyOwnAuthorCanEdit()
    {
        await using var d = await HealthTestData.CreateAsync(Ct);
        var own = await d.AddVaccineAsync(d.PetA, d.ClinicA, HealthTestData.VetAId, "Own", Ct);
        var peer = await d.AddVaccineAsync(d.OtherOwnerPetInA, d.ClinicA,
            HealthTestData.VetPeerId, "Peer", Ct);
        var sharedForeign = await d.AddVaccineAsync(d.SharedPet, d.ClinicB,
            HealthTestData.VetBId, "SharedForeign", Ct);
        var service = d.Vaccines(HealthTestData.VetAId, Roller.Veteriner);
        Assert.Equal(new[] { own, peer }.Order(),
            (await service.ListeleAsync(null, false, false, Ct)).Select(x => x.Id).Order());
        Assert.Null(await service.GetirAsync(sharedForeign, Ct));
        Assert.False((await service.GetirAsync(peer, Ct))!.Duzenlenebilir);
        Assert.True((await service.GetirAsync(own, Ct))!.Duzenlenebilir);
        var input = d.VaccineInput(); input.AsiAdi = "OwnUpdated";
        Assert.True((await service.KaydetAsync(own, input, Ct)).Basarili);
        var peerInput = d.VaccineInput(d.OtherOwnerPetInA); peerInput.AsiAdi = "Forbidden";
        Assert.False((await service.KaydetAsync(peer, peerInput, Ct)).Basarili);
        Assert.False((await service.KaydetAsync(null, d.VaccineInput(d.PetB, d.ClinicB), Ct)).Basarili);
        Assert.False((await service.SilAsync(own, Ct)).Basarili);
        d.Db.ChangeTracker.Clear();
        Assert.Equal("Peer", (await d.Db.AsiKayitlari.SingleAsync(x => x.Id == peer, Ct)).AsiAdi);
        Assert.Equal(3, await d.Db.AsiKayitlari.CountAsync(Ct));
        var options = await service.SecenekleriGetirAsync(Ct);
        Assert.DoesNotContain(options.Hayvanlar, x => x.Id == d.PetB || x.Id == d.UnassignedPet);
        Assert.All(options.Klinikler, x => Assert.Equal(d.ClinicA, x.Id));
    }

    [Theory]
    [InlineData(null, "Admin", true)]
    [InlineData("", "Admin", true)]
    [InlineData("health-admin", "Admin", false)]
    [InlineData("health-member-a", "Unknown", true)]
    [InlineData("health-inactive-vet", "Veteriner", true)]
    [InlineData("health-unlinked-vet", "Veteriner", true)]
    public async Task MissingSubjectIdentityKnownRoleOrActiveVetFailsClosed(
        string? id, string role, bool authenticated)
    {
        await using var d = await HealthTestData.CreateAsync(Ct);
        var vaccine = await d.AddVaccineAsync(d.PetA, d.ClinicA,
            HealthTestData.AdminId, "Protected", Ct);
        var exam = await d.AddExaminationAsync(d.PetA, d.ClinicA, d.VetA,
            HealthTestData.AdminId, "ProtectedExam", Ct);
        var actor = new TestActor(id, role, authenticated);
        var service = new AsiKaydiService(d.Db, actor, d.Clock);
        var exams = new MuayeneKaydiService(d.Db, actor, d.Clock);
        Assert.Empty(await service.ListeleAsync(null, false, false, Ct));
        Assert.Empty(await exams.ListeleAsync(null, null, false, Ct));
        Assert.Null(await service.GetirAsync(vaccine, Ct));
        Assert.Null(await exams.GetirAsync(exam, Ct));
        Assert.False((await service.KaydetAsync(null, d.VaccineInput(), Ct)).Basarili);
        Assert.False((await exams.KaydetAsync(null, d.ExaminationInput(), Ct)).Basarili);
    }

    [Fact]
    public async Task AdminExaminationCrudAndFiltersKeepHistoricalSourceAndAudit()
    {
        await using var d = await HealthTestData.CreateAsync(Ct);
        var service = d.Examinations(); var input = d.ExaminationInput();
        var created = await service.KaydetAsync(null, input, Ct);
        Assert.True(created.Basarili); var id = created.Id!.Value;
        var saved = await d.Db.MuayeneKayitlari.AsNoTracking().SingleAsync(Ct);
        Assert.Equal(MuayeneKaynakTuru.GecmisKayit, saved.Kaynak);
        Assert.Equal(HealthTestData.AdminId, saved.OlusturanKullaniciId);
        Assert.Equal(d.Clock.UtcSimdi, saved.OlusturulmaZamani);
        input.Sikayet = "UpdatedComplaint"; input.TaniNotu = null;
        Assert.True((await service.KaydetAsync(id, input, Ct)).Basarili);
        var other = await d.AddExaminationAsync(d.PetB, d.ClinicB, d.VetB,
            HealthTestData.VetBId, "OtherComplaint", Ct, d.Clock.Bugun.AddDays(-1));
        Assert.Equal(new[] { other, id },
            (await service.ListeleAsync(null, null, false, Ct)).Select(x => x.Id));
        Assert.Equal(new[] { id },
            (await service.ListeleAsync(d.PetA, d.VetA, false, Ct)).Select(x => x.Id));
        Assert.Equal(new[] { id, other },
            (await service.ListeleAsync(null, null, true, Ct)).Select(x => x.Id));
        d.Db.ChangeTracker.Clear();
        var changed = await d.Db.MuayeneKayitlari.SingleAsync(x => x.Id == id, Ct);
        Assert.Equal("UpdatedComplaint", changed.Sikayet); Assert.Null(changed.TaniNotu);
        Assert.Equal(saved.OlusturanKullaniciId, changed.OlusturanKullaniciId);
        Assert.Equal(saved.OlusturulmaZamani, changed.OlusturulmaZamani);
        Assert.Equal(MuayeneKaynakTuru.GecmisKayit, changed.Kaynak);
        Assert.True((await service.SilAsync(id, Ct)).Basarili);
        Assert.False(await d.Db.MuayeneKayitlari.AnyAsync(x => x.Id == id, Ct));
    }

    [Theory]
    [InlineData("date-missing")]
    [InlineData("date-default")]
    [InlineData("date-future")]
    [InlineData("complaint-missing")]
    [InlineData("complaint-long")]
    [InlineData("observation-long")]
    [InlineData("diagnosis-long")]
    [InlineData("recommendation-long")]
    [InlineData("vet-missing")]
    [InlineData("vet-foreign-clinic")]
    [InlineData("pet-missing")]
    [InlineData("pet-unassigned")]
    [InlineData("wrong-clinic")]
    public async Task InvalidExaminationInputCannotPersistACompletedOrPartialVisit(string kind)
    {
        await using var d = await HealthTestData.CreateAsync(Ct);
        var input = d.ExaminationInput();
        switch (kind)
        {
            case "date-missing": input.MuayeneTarihi = null; break;
            case "date-default": input.MuayeneTarihi = default(DateOnly); break;
            case "date-future": input.MuayeneTarihi = d.Clock.Bugun.AddDays(1); break;
            case "complaint-missing": input.Sikayet = " "; break;
            case "complaint-long": input.Sikayet = new string('x', 1001); break;
            case "observation-long": input.KlinikGozlem = new string('x', 4001); break;
            case "diagnosis-long": input.TaniNotu = new string('x', 2001); break;
            case "recommendation-long": input.TedaviOneriNotu = new string('x', 4001); break;
            case "vet-missing": input.VeterinerId = int.MaxValue; break;
            case "vet-foreign-clinic": input.VeterinerId = d.VetB; break;
            case "pet-missing": input.EvcilHayvanId = int.MaxValue; break;
            case "pet-unassigned": input.EvcilHayvanId = d.UnassignedPet; break;
            default: input.KlinikId = d.ClinicB; break;
        }
        Assert.False((await d.Examinations().KaydetAsync(null, input, Ct)).Basarili);
        Assert.Empty(await d.Db.MuayeneKayitlari.ToListAsync(Ct));
    }

    [Fact]
    public async Task VetCannotCreateOrUpdateExaminationOnBehalfOfAnotherVet()
    {
        await using var d = await HealthTestData.CreateAsync(Ct);
        var service = d.Examinations(HealthTestData.VetAId, Roller.Veteriner);
        var input = d.ExaminationInput(vet: d.VetPeer);
        Assert.False((await service.KaydetAsync(null, input, Ct)).Basarili);
        Assert.Empty(await d.Db.MuayeneKayitlari.ToListAsync(Ct));
        input.VeterinerId = d.VetA;
        var own = await service.KaydetAsync(null, input, Ct); Assert.True(own.Basarili);
        var peer = await d.AddExaminationAsync(d.OtherOwnerPetInA, d.ClinicA, d.VetPeer,
            HealthTestData.VetPeerId, "PeerHistory", Ct);
        var outside = await d.AddExaminationAsync(d.SharedPet, d.ClinicB, d.VetB,
            HealthTestData.VetBId, "ForeignClinicHistory", Ct);
        Assert.NotNull(await service.GetirAsync(peer, Ct));
        Assert.Null(await service.GetirAsync(outside, Ct));
        Assert.False((await service.GetirAsync(peer, Ct))!.Duzenlenebilir);
        input.VeterinerId = d.VetPeer;
        Assert.False((await service.KaydetAsync(own.Id, input, Ct)).Basarili);
        Assert.False((await service.SilAsync(own.Id!.Value, Ct)).Basarili);
        d.Db.ChangeTracker.Clear();
        Assert.Equal(d.VetA, (await d.Db.MuayeneKayitlari.SingleAsync(
            x => x.Id == own.Id, Ct)).VeterinerId);
        var options = await service.SecenekleriGetirAsync(Ct);
        Assert.Equal(new[] { d.VetA }, options.Veterinerler
            .Where(x => x.KayitIcinSecilebilir).Select(x => x.Id));
        Assert.All(options.Veterinerler.Where(x => x.Id != d.VetA),
            x => Assert.False(x.KayitIcinSecilebilir));
    }

    [Theory]
    [InlineData("vaccine", "pet")]
    [InlineData("vaccine", "clinic")]
    [InlineData("examination", "pet")]
    [InlineData("examination", "clinic")]
    public async Task EvenAdminCannotMoveAnExistingHealthRecordByChangingFormIds(
        string kind, string field)
    {
        await using var d = await HealthTestData.CreateAsync(Ct);
        if (kind == "vaccine")
        {
            var id = await d.AddVaccineAsync(d.SharedPet, d.ClinicA,
                HealthTestData.AdminId, "Original", Ct);
            var input = d.VaccineInput(d.SharedPet);
            if (field == "pet") input.EvcilHayvanId = d.PetA; else input.KlinikId = d.ClinicB;
            Assert.False((await d.Vaccines().KaydetAsync(id, input, Ct)).Basarili);
            d.Db.ChangeTracker.Clear(); var row = await d.Db.AsiKayitlari.SingleAsync(Ct);
            Assert.Equal(d.SharedPet, row.EvcilHayvanId); Assert.Equal(d.ClinicA, row.KlinikId);
        }
        else
        {
            var id = await d.AddExaminationAsync(d.SharedPet, d.ClinicA, d.VetA,
                HealthTestData.AdminId, "Original", Ct);
            var input = d.ExaminationInput(d.SharedPet);
            if (field == "pet") input.EvcilHayvanId = d.PetA;
            else { input.KlinikId = d.ClinicB; input.VeterinerId = d.VetB; }
            Assert.False((await d.Examinations().KaydetAsync(id, input, Ct)).Basarili);
            d.Db.ChangeTracker.Clear(); var row = await d.Db.MuayeneKayitlari.SingleAsync(Ct);
            Assert.Equal(d.SharedPet, row.EvcilHayvanId); Assert.Equal(d.ClinicA, row.KlinikId);
        }
    }

    [Fact]
    public async Task AdminExplicitlyLinksAnUnassignedPatientAndMayRemoveAnEmptyLink()
    {
        await using var d = await HealthTestData.CreateAsync(Ct);
        var patients = d.Patients();
        Assert.False(await d.Db.KlinikHastaKayitlari.AnyAsync(
            x => x.EvcilHayvanId == d.UnassignedPet, Ct));
        Assert.Null(await d.Patients(HealthTestData.VetAId, Roller.Veteriner)
            .HayvanOzetiGetirAsync(d.UnassignedPet, Ct));
        var input = new KlinikHastaInputModel
        { EvcilHayvanId = d.UnassignedPet, KlinikId = d.ClinicA };
        Assert.True((await patients.BaglaAsync(input, Ct)).Basarili);
        Assert.False((await patients.BaglaAsync(input, Ct)).Basarili);
        Assert.False((await patients.BaglaAsync(new()
            { EvcilHayvanId = int.MaxValue, KlinikId = d.ClinicA }, Ct)).Basarili);
        Assert.False((await patients.BaglaAsync(new()
            { EvcilHayvanId = d.UnassignedPet, KlinikId = int.MaxValue }, Ct)).Basarili);
        var row = await d.Db.KlinikHastaKayitlari.AsNoTracking().SingleAsync(
            x => x.EvcilHayvanId == d.UnassignedPet, Ct);
        Assert.Equal(HealthTestData.AdminId, row.OlusturanKullaniciId);
        Assert.Equal(d.Clock.UtcSimdi, row.OlusturulmaZamani);
        Assert.NotNull(await d.Patients(HealthTestData.VetAId, Roller.Veteriner)
            .HayvanOzetiGetirAsync(d.UnassignedPet, Ct));
        Assert.True((await patients.AyirAsync(d.UnassignedPet, d.ClinicA, Ct)).Basarili);
        Assert.False(await d.Db.KlinikHastaKayitlari.AnyAsync(
            x => x.EvcilHayvanId == d.UnassignedPet, Ct));
        Assert.True(await d.Db.EvcilHayvanlar.AnyAsync(x => x.Id == d.UnassignedPet, Ct));
    }

    [Theory]
    [InlineData("vaccine")]
    [InlineData("examination")]
    public async Task AHealthHistoryPreventsUnlinkingOrDeletingItsPatient(string kind)
    {
        await using var d = await HealthTestData.CreateAsync(Ct);
        if (kind == "vaccine")
            await d.AddVaccineAsync(d.PetA, d.ClinicA, HealthTestData.AdminId, "History", Ct);
        else
            await d.AddExaminationAsync(d.PetA, d.ClinicA, d.VetA,
                HealthTestData.AdminId, "History", Ct);
        Assert.False((await d.Patients().AyirAsync(d.PetA, d.ClinicA, Ct)).Basarili);
        Assert.False((await new KlinikKayitService(d.Db).HayvanSilAsync(d.PetA, Ct)).Basarili);
        d.Db.ChangeTracker.Clear();
        Assert.True(await d.Db.EvcilHayvanlar.AnyAsync(x => x.Id == d.PetA, Ct));
        Assert.True(await d.Db.KlinikHastaKayitlari.AnyAsync(
            x => x.EvcilHayvanId == d.PetA && x.KlinikId == d.ClinicA, Ct));
        Assert.Equal(1, kind == "vaccine" ? await d.Db.AsiKayitlari.CountAsync(Ct)
            : await d.Db.MuayeneKayitlari.CountAsync(Ct));
    }

    [Fact]
    public async Task ExaminationHistoryPreventsDeletingItsVeterinarian()
    {
        await using var d = await HealthTestData.CreateAsync(Ct);
        await d.AddExaminationAsync(d.PetA, d.ClinicA, d.VetA,
            HealthTestData.AdminId, "PreservedHistory", Ct);
        Assert.False((await new VeterinerYonetimService(d.Db).SilAsync(d.VetA, Ct)).Basarili);
        d.Db.ChangeTracker.Clear();
        Assert.True(await d.Db.Veterinerler.AnyAsync(x => x.Id == d.VetA, Ct));
        Assert.Equal(1, await d.Db.MuayeneKayitlari.CountAsync(Ct));
    }

    [Fact]
    public async Task PatientSummaryUsesBothOwnershipAndClinicRecordScope()
    {
        await using var d = await HealthTestData.CreateAsync(Ct);
        await d.AddVaccineAsync(d.SharedPet, d.ClinicA, HealthTestData.VetAId, "ClinicARecord", Ct);
        await d.AddVaccineAsync(d.SharedPet, d.ClinicB, HealthTestData.VetBId, "ClinicBRecord", Ct);
        var member = d.Patients(HealthTestData.MemberAId, Roller.Uye);
        Assert.Equal(2, (await member.HayvanOzetiGetirAsync(d.SharedPet, Ct))!.Asilar.Count);
        Assert.Null(await member.HayvanOzetiGetirAsync(d.PetB, Ct));
        var empty = await member.HayvanOzetiGetirAsync(d.UnassignedPet, Ct);
        Assert.NotNull(empty); Assert.Empty(empty.Asilar); Assert.Empty(empty.Muayeneler);
        var vet = d.Patients(HealthTestData.VetAId, Roller.Veteriner);
        var vetSummary = await vet.HayvanOzetiGetirAsync(d.SharedPet, Ct);
        Assert.NotNull(vetSummary); Assert.Single(vetSummary.Asilar);
        Assert.Equal("ClinicARecord", vetSummary.Asilar[0].AsiAdi);
        Assert.All(vetSummary.KlinikBaglari, x => Assert.Equal(d.ClinicA, x.KlinikId));
        Assert.Null(await vet.HayvanOzetiGetirAsync(d.PetB, Ct));
        Assert.Null(await vet.HayvanOzetiGetirAsync(int.MaxValue, Ct));
    }

    [Theory]
    [InlineData("vaccine-no-link")]
    [InlineData("vaccine-no-user")]
    [InlineData("vaccine-invalid-next-date")]
    [InlineData("exam-no-vet")]
    [InlineData("exam-foreign-clinic-vet")]
    [InlineData("exam-no-link")]
    [InlineData("reserved-appointment-source")]
    public async Task RealSqliteForeignKeysAndChecksRejectBypassedInvalidHealthRows(string kind)
    {
        await using var d = await HealthTestData.CreateAsync(Ct);
        if (kind.StartsWith("vaccine", StringComparison.Ordinal))
        {
            var item = new AsiKaydi
            {
                EvcilHayvanId = kind == "vaccine-no-link" ? d.UnassignedPet : d.PetA,
                KlinikId = d.ClinicA, AsiAdi = "Kurgusal", UygulamaTarihi = d.Clock.Bugun,
                SonrakiDozTarihi = kind == "vaccine-invalid-next-date" ? d.Clock.Bugun.AddDays(-1) : null,
                OlusturanKullaniciId = kind == "vaccine-no-user" ? "missing-user" : HealthTestData.AdminId,
                OlusturulmaZamani = d.Clock.UtcSimdi
            };
            d.Db.AsiKayitlari.Add(item);
        }
        else
        {
            d.Db.MuayeneKayitlari.Add(new MuayeneKaydi
            {
                EvcilHayvanId = kind == "exam-no-link" ? d.UnassignedPet : d.PetA,
                KlinikId = d.ClinicA, VeterinerId = kind == "exam-no-vet" ? int.MaxValue
                    : kind == "exam-foreign-clinic-vet" ? d.VetB : d.VetA,
                MuayeneTarihi = d.Clock.Bugun, Sikayet = "Kurgusal",
                Kaynak = kind == "reserved-appointment-source"
                    ? MuayeneKaynakTuru.Randevu : MuayeneKaynakTuru.GecmisKayit,
                OlusturanKullaniciId = HealthTestData.AdminId, OlusturulmaZamani = d.Clock.UtcSimdi
            });
        }
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => d.Db.SaveChangesAsync(Ct));
        Assert.Equal(19, Assert.IsType<SqliteException>(error.InnerException).SqliteErrorCode);
        d.Db.ChangeTracker.Clear();
        Assert.Empty(await d.Db.AsiKayitlari.ToListAsync(Ct));
        Assert.Empty(await d.Db.MuayeneKayitlari.ToListAsync(Ct));
    }

    [Fact]
    public async Task CompositePatientLinkIsUniqueInTheDatabase()
    {
        await using var d = await HealthTestData.CreateAsync(Ct);
        d.Db.KlinikHastaKayitlari.Add(new KlinikHastaKaydi
        {
            EvcilHayvanId = d.PetA, KlinikId = d.ClinicA,
            OlusturanKullaniciId = HealthTestData.AdminId, OlusturulmaZamani = d.Clock.UtcSimdi
        });
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => d.Db.SaveChangesAsync(Ct));
        Assert.Equal(19, Assert.IsType<SqliteException>(error.InnerException).SqliteErrorCode);
        d.Db.ChangeTracker.Clear();
        Assert.Equal(1, await d.Db.KlinikHastaKayitlari.CountAsync(
            x => x.EvcilHayvanId == d.PetA && x.KlinikId == d.ClinicA, Ct));
    }

    [Theory]
    [InlineData("2026-12-09T20:59:59Z", 9)]
    [InlineData("2026-12-09T21:00:00Z", 10)]
    public void ClinicCalendarUsesIstanbulMidnightRatherThanHostOrUtcDay(string instant, int day)
    {
        var clock = new KlinikTakvimi(new FixedTimeProvider(DateTimeOffset.Parse(instant)));
        Assert.Equal(new DateOnly(2026, 12, day), clock.Bugun);
        Assert.Equal(TimeSpan.Zero, clock.UtcSimdi.Offset);
    }

    private sealed class FixedTimeProvider(DateTimeOffset instant) : TimeProvider
    { public override DateTimeOffset GetUtcNow() => instant; }
}

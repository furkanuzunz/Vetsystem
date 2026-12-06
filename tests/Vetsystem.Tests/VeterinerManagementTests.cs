using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Vetsystem.Controllers;
using Vetsystem.Data;
using Microsoft.AspNetCore.Authorization;
using Vetsystem.Security;
using Vetsystem.Models;
using Vetsystem.Models.Entities;
using Vetsystem.Models.InputModels;
using Vetsystem.Services;
using Xunit;

namespace Vetsystem.Tests;

// Her test kendi migration uygulanmış SQLite bellek veritabanını kullanır.
// Uygulamanın yerel vetsystem.db dosyası hiçbir zaman açılmaz.
public class VeterinerManagementTests : IAsyncLifetime
{
    private readonly SqliteConnection _connection =
        new("Data Source=:memory:;Foreign Keys=True");
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private ApplicationDbContext Context() => new(
        new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection).Options);

    public async ValueTask InitializeAsync()
    {
        await _connection.OpenAsync(Ct);
        await using var db = Context();
        await db.Database.MigrateAsync(Ct);
    }

    public async ValueTask DisposeAsync() => await _connection.DisposeAsync();

    private static VeterinerInputModel Vet(int clinicId,
        string name = "Örnek", bool active = true) => new()
    {
        Ad = name, Soyad = "Deneme", Telefon = "05000000000",
        Eposta = "hekim@example.invalid", Aciklama = "Otomatik test kaydı",
        KlinikId = clinicId, Aktif = active
    };

    private static MusaitlikInputModel Range(string start = "10:00",
        string end = "12:00", DayOfWeek day = DayOfWeek.Monday) => new()
    {
        Gun = day, BaslangicSaati = TimeOnly.Parse(start),
        BitisSaati = TimeOnly.Parse(end)
    };

    private static HaftalikCalismaInputModel Week() => new()
    {
        Gunler = HaftaGunleri.Sira.Select(day => new CalismaGunuInputModel
        {
            Gun = day,
            Kapali = day is not (DayOfWeek.Monday or DayOfWeek.Tuesday),
            AcilisSaati = day is DayOfWeek.Monday or DayOfWeek.Tuesday
                ? new TimeOnly(9, 0) : null,
            KapanisSaati = day is DayOfWeek.Monday or DayOfWeek.Tuesday
                ? new TimeOnly(18, 0) : null
        }).ToList()
    };

    private static int Id(KayitSonucu result)
    {
        Assert.True(result.Basarili,
            string.Join("; ", result.Hatalar.Select(e => e.ErrorMessage)));
        Assert.NotNull(result.Id);
        return result.Id.Value;
    }

    private static async Task<int> Clinic(ApplicationDbContext db)
    {
        var service = new KlinikYonetimService(db);
        var id = Id(await service.KlinikKaydetAsync(new KlinikInputModel
        {
            Ad = "Deneme Kliniği", Telefon = "05000000000",
            Adres = "Kurgusal test adresi", Eposta = "klinik@example.invalid"
        }, Ct));
        Id(await service.SaatleriKaydetAsync(id, Week(), Ct));
        return id;
    }

    private static async Task<int> OtherClinic(ApplicationDbContext db)
    {
        // Tek klinik arayüzünü değiştirmeden çapraz FK kuralını sınar.
        var clinic = new Klinik
        {
            Ad = "Diğer Test Kliniği", Telefon = "05000000000",
            Adres = "Diğer kurgusal adres"
        };
        db.Klinikler.Add(clinic);
        await db.SaveChangesAsync(Ct);
        return clinic.Id;
    }

    private static async Task<int> NewVet(ApplicationDbContext db, int clinicId,
        string name = "Örnek", bool active = true) =>
        Id(await new VeterinerYonetimService(db).KaydetAsync(
            null, Vet(clinicId, name, active), Ct));

    private static async Task<int> Specialty(ApplicationDbContext db,
        string name = "Cerrahi") =>
        Id(await new VeterinerYonetimService(db).UzmanlikKaydetAsync(
            null, new UzmanlikInputModel { Ad = name }, Ct));

    private static async Task<int> Service(ApplicationDbContext db, int clinicId,
        bool active = true) =>
        Id(await new KlinikYonetimService(db).HizmetKaydetAsync(
            null, new HizmetInputModel
            {
                Ad = "Örnek Muayene", KlinikId = clinicId,
                SureDakika = 30, Ucret = 750.25m, Aktif = active
            }, Ct));

    [Fact]
    public async Task VeterinerCreateLoadsRealClinicAndTrimmedFields()
    {
        await using var db = Context();
        var clinic = await Clinic(db);
        var input = Vet(clinic, "  Deniz  ");
        input.Soyad = " Deneme ";
        var id = Id(await new VeterinerYonetimService(db)
            .KaydetAsync(null, input, Ct));
        await using var read = Context();
        var saved = await new VeterinerYonetimService(read).GetirAsync(id, Ct);
        Assert.NotNull(saved);
        Assert.Equal("Deniz", saved.Ad); Assert.Equal("Deneme", saved.Soyad);
        Assert.Equal(clinic, saved.KlinikId); Assert.Equal(clinic, saved.Klinik.Id);
        Assert.True(saved.Aktif);
        Assert.Empty(saved.Hizmetler); Assert.Empty(saved.Uzmanliklar);
    }

    [Fact]
    public async Task VeterinerUpdateKeepsIdClinicAndSupportsInactiveState()
    {
        await using var db = Context();
        var clinic = await Clinic(db); var id = await NewVet(db, clinic);
        var input = Vet(clinic, "Güncel", false);
        input.Telefon = "05000000001"; input.Eposta = null;
        input.Aciklama = "  Güncellenmiş açıklama  ";
        Id(await new VeterinerYonetimService(db).KaydetAsync(id, input, Ct));
        await using var read = Context(); var saved = await read.Veterinerler.SingleAsync(Ct);
        Assert.Equal(id, saved.Id); Assert.Equal(clinic, saved.KlinikId);
        Assert.Equal("Güncel", saved.Ad); Assert.False(saved.Aktif);
        Assert.Equal("05000000001", saved.Telefon); Assert.Null(saved.Eposta);
        Assert.Equal("Güncellenmiş açıklama", saved.Aciklama);
    }

    [Theory]
    [InlineData(0)] [InlineData(-1)] [InlineData(999)]
    public async Task InvalidClinicIdCannotCreateVeteriner(int clinicId)
    {
        await using var db = Context();
        var result = await new VeterinerYonetimService(db)
            .KaydetAsync(null, Vet(clinicId), Ct);
        Assert.False(result.Basarili); Assert.NotEmpty(result.Hatalar);
        Assert.Empty(await db.Veterinerler.ToListAsync(Ct));
    }

    [Fact]
    public async Task ExistingVeterinerCannotMoveToAnotherClinic()
    {
        await using var db = Context(); var clinic = await Clinic(db);
        var id = await NewVet(db, clinic); var other = await OtherClinic(db);
        var result = await new VeterinerYonetimService(db)
            .KaydetAsync(id, Vet(other), Ct);
        Assert.False(result.Basarili);
        await using var read = Context();
        Assert.Equal(clinic, (await read.Veterinerler.SingleAsync(Ct)).KlinikId);
    }

    [Theory]
    [InlineData("name")] [InlineData("phone")] [InlineData("email")]
    [InlineData("long-name")]
    public async Task InvalidVeterinerFieldsAreRejectedWithoutWrite(string kind)
    {
        await using var db = Context(); var input = Vet(await Clinic(db));
        if (kind == "name") input.Ad = " ";
        if (kind == "phone") input.Telefon = "telefon-değil";
        if (kind == "email") input.Eposta = "gecersiz-eposta";
        if (kind == "long-name") input.Ad = new string('a', 81);
        Assert.False((await new VeterinerYonetimService(db)
            .KaydetAsync(null, input, Ct)).Basarili);
        Assert.Empty(await db.Veterinerler.ToListAsync(Ct));
    }

    [Fact]
    public async Task VeterinerWithoutRelationsCanBeDeleted()
    {
        await using var db = Context();
        var id = await NewVet(db, await Clinic(db));
        Id(await new VeterinerYonetimService(db).SilAsync(id, Ct));
        await using var read = Context();
        Assert.Empty(await read.Veterinerler.ToListAsync(Ct));
        Assert.Single(await read.Klinikler.ToListAsync(Ct));
    }

    [Fact]
    public async Task SpecialtyCrudAndTurkishNormalizationPreventDuplicateNames()
    {
        await using var db = Context(); var service = new VeterinerYonetimService(db);
        var id = await Specialty(db, "  Diş sağlığı  ");
        var duplicate = await service.UzmanlikKaydetAsync(null,
            new UzmanlikInputModel { Ad = "DİŞ SAĞLIĞI" }, Ct);
        Assert.False(duplicate.Basarili);
        Assert.Single(await service.UzmanliklariListeleAsync(Ct));
        Id(await service.UzmanlikKaydetAsync(id,
            new UzmanlikInputModel { Ad = "Dermatoloji", Aciklama = "  Örnek alan  " }, Ct));
        var saved = await service.UzmanlikGetirAsync(id, Ct);
        Assert.NotNull(saved); Assert.Equal("Dermatoloji", saved.Ad);
        Assert.Equal("DERMATOLOJİ", saved.NormalizeAd);
        Assert.Equal("Örnek alan", saved.Aciklama);
        Id(await service.UzmanlikSilAsync(id, Ct));
        Assert.Empty(await service.UzmanliklariListeleAsync(Ct));
    }

    [Theory]
    [InlineData("")] [InlineData(" ")]
    public async Task EmptySpecialtyNameIsRejected(string name)
    {
        await using var db = Context();
        Assert.False((await new VeterinerYonetimService(db).UzmanlikKaydetAsync(
            null, new UzmanlikInputModel { Ad = name }, Ct)).Basarili);
        Assert.Empty(await db.Uzmanliklar.ToListAsync(Ct));
    }

    [Fact]
    public async Task SpecialtyCannotBeRenamedToAnotherExistingNormalizedName()
    {
        await using var db = Context(); var service = new VeterinerYonetimService(db);
        var first = await Specialty(db, "Cerrahi");
        var second = await Specialty(db, "Dermatoloji");
        var result = await service.UzmanlikKaydetAsync(second,
            new UzmanlikInputModel { Ad = "  CERRAHİ  " }, Ct);
        Assert.False(result.Basarili);
        await using var read = Context();
        Assert.Equal("Cerrahi", (await read.Uzmanliklar.SingleAsync(s => s.Id == first, Ct)).Ad);
        Assert.Equal("Dermatoloji", (await read.Uzmanliklar.SingleAsync(s => s.Id == second, Ct)).Ad);
    }

    [Fact]
    public async Task MultipleSpecialtiesAndServicesAreAssignedAndRemovedExplicitly()
    {
        await using var db = Context(); var clinic = await Clinic(db);
        var vet = await NewVet(db, clinic); var first = await Specialty(db);
        var second = await Specialty(db, "Dermatoloji"); var offered = await Service(db, clinic);
        var service = new VeterinerYonetimService(db);
        Id(await service.AtamalariKaydetAsync(vet, new VeterinerAtamaInputModel
            { UzmanlikIdleri = [first, second], HizmetIdleri = [offered] }, Ct));
        await using (var read = Context())
        {
            var saved = await new VeterinerYonetimService(read).GetirAsync(vet, Ct);
            Assert.NotNull(saved); Assert.Equal(2, saved.Uzmanliklar.Count);
            Assert.Single(saved.Hizmetler);
            Assert.All(saved.Hizmetler, h => Assert.Equal(clinic, h.KlinikId));
        }
        Id(await service.AtamalariKaydetAsync(vet, new VeterinerAtamaInputModel
            { UzmanlikIdleri = [second], HizmetIdleri = [] }, Ct));
        await using var verify = Context();
        Assert.Equal(second, (await verify.VeterinerUzmanliklari.SingleAsync(Ct)).UzmanlikId);
        Assert.Empty(await verify.VeterinerHizmetleri.ToListAsync(Ct));
        Assert.Single(await verify.Hizmetler.ToListAsync(Ct));
        Assert.Equal(2, await verify.Uzmanliklar.CountAsync(Ct));
    }

    [Theory]
    [InlineData("service")] [InlineData("specialty")]
    public async Task DuplicateAssignmentInputIsRejectedWithoutPartialChanges(string kind)
    {
        await using var db = Context(); var clinic = await Clinic(db);
        var vet = await NewVet(db, clinic); var specialty = await Specialty(db);
        var offered = await Service(db, clinic);
        var input = new VeterinerAtamaInputModel
        {
            UzmanlikIdleri = kind == "specialty" ? [specialty, specialty] : [specialty],
            HizmetIdleri = kind == "service" ? [offered, offered] : [offered]
        };
        var result = await new VeterinerYonetimService(db).AtamalariKaydetAsync(vet, input, Ct);
        Assert.False(result.Basarili);
        await using var read = Context();
        Assert.Empty(await read.VeterinerHizmetleri.ToListAsync(Ct));
        Assert.Empty(await read.VeterinerUzmanliklari.ToListAsync(Ct));
    }

    [Theory]
    [InlineData("service")] [InlineData("specialty")]
    public async Task MissingAssignmentIdCannotEraseExistingAssignments(string kind)
    {
        await using var db = Context(); var clinic = await Clinic(db);
        var vet = await NewVet(db, clinic); var specialty = await Specialty(db);
        var offered = await Service(db, clinic); var service = new VeterinerYonetimService(db);
        Id(await service.AtamalariKaydetAsync(vet, new VeterinerAtamaInputModel
            { UzmanlikIdleri = [specialty], HizmetIdleri = [offered] }, Ct));
        var invalid = new VeterinerAtamaInputModel
        {
            UzmanlikIdleri = kind == "specialty" ? [999] : [],
            HizmetIdleri = kind == "service" ? [999] : []
        };
        Assert.False((await service.AtamalariKaydetAsync(vet, invalid, Ct)).Basarili);
        await using var read = Context();
        Assert.Equal(specialty, (await read.VeterinerUzmanliklari.SingleAsync(Ct)).UzmanlikId);
        Assert.Equal(offered, (await read.VeterinerHizmetleri.SingleAsync(Ct)).HizmetId);
    }

    [Fact]
    public async Task ServiceFromAnotherClinicCannotBeAssigned()
    {
        await using var db = Context(); var clinic = await Clinic(db);
        var vet = await NewVet(db, clinic); var other = await OtherClinic(db);
        var offered = await Service(db, other);
        Assert.False((await new VeterinerYonetimService(db).AtamalariKaydetAsync(
            vet, new VeterinerAtamaInputModel { HizmetIdleri = [offered] }, Ct)).Basarili);
        Assert.Empty(await db.VeterinerHizmetleri.ToListAsync(Ct));
    }

    [Fact]
    public async Task UpdatingOneVeterinerDoesNotRemoveAnotherVeterinersAssignments()
    {
        await using var db = Context(); var clinic = await Clinic(db);
        var first = await NewVet(db, clinic, "Birinci");
        var second = await NewVet(db, clinic, "İkinci");
        var specialty = await Specialty(db); var offered = await Service(db, clinic);
        var service = new VeterinerYonetimService(db);
        foreach (var vet in new[] { first, second })
            Id(await service.AtamalariKaydetAsync(vet, new VeterinerAtamaInputModel
                { UzmanlikIdleri = [specialty], HizmetIdleri = [offered] }, Ct));
        Id(await service.AtamalariKaydetAsync(first, new VeterinerAtamaInputModel(), Ct));
        await using var read = Context();
        Assert.Equal(second, (await read.VeterinerUzmanliklari.SingleAsync(Ct)).VeterinerId);
        Assert.Equal(second, (await read.VeterinerHizmetleri.SingleAsync(Ct)).VeterinerId);
    }

    [Fact]
    public async Task SearchFindsVeterinerNameOrAssignedSpecialty()
    {
        await using var db = Context(); var clinic = await Clinic(db);
        var first = await NewVet(db, clinic, "Deniz");
        await NewVet(db, clinic, "Ekin"); var specialty = await Specialty(db, "Cerrahi");
        var service = new VeterinerYonetimService(db);
        Id(await service.AtamalariKaydetAsync(first,
            new VeterinerAtamaInputModel { UzmanlikIdleri = [specialty] }, Ct));
        Assert.Equal(first, Assert.Single(await service.ListeleAsync("Deniz", Ct)).Id);
        Assert.Equal(first, Assert.Single(await service.ListeleAsync("Cerrahi", Ct)).Id);
        Assert.Empty(await service.ListeleAsync("Bulunmayan", Ct));
    }

    [Fact]
    public async Task WeeklyAvailabilityAllowsTwoSeparatedIntervalsOnOneDay()
    {
        await using var db = Context(); var vet = await NewVet(db, await Clinic(db));
        var service = new VeterinerYonetimService(db);
        var first = Id(await service.MusaitlikKaydetAsync(vet, null, Range("09:00", "12:00"), Ct));
        Id(await service.MusaitlikKaydetAsync(vet, null, Range("13:00", "17:00"), Ct));
        await using var read = Context();
        var saved = await new VeterinerYonetimService(read).MusaitlikGetirAsync(first, Ct);
        Assert.NotNull(saved); Assert.Equal(vet, saved.VeterinerId);
        Assert.Equal(DayOfWeek.Monday, saved.Gun);
        Assert.Equal(new TimeOnly(9, 0), saved.BaslangicSaati);
        Assert.Equal(2, await read.VeterinerMusaitlikleri.CountAsync(Ct));
    }

    [Theory]
    [InlineData("09:00", "10:00", true)]
    [InlineData("12:00", "13:00", true)]
    [InlineData("13:00", "15:00", true)]
    [InlineData("10:00", "12:00", false)]
    [InlineData("11:00", "13:00", false)]
    [InlineData("09:00", "11:00", false)]
    [InlineData("10:30", "11:00", false)]
    [InlineData("09:00", "13:00", false)]
    public async Task OverlapUsesHalfOpenIntervals(string start, string end, bool allowed)
    {
        await using var db = Context(); var vet = await NewVet(db, await Clinic(db));
        var service = new VeterinerYonetimService(db);
        Id(await service.MusaitlikKaydetAsync(vet, null, Range(), Ct));
        var result = await service.MusaitlikKaydetAsync(vet, null, Range(start, end), Ct);
        Assert.Equal(allowed, result.Basarili);
        if (!allowed) Assert.NotEmpty(result.Hatalar);
        await using var read = Context();
        Assert.Equal(allowed ? 2 : 1, await read.VeterinerMusaitlikleri.CountAsync(Ct));
    }

    [Theory]
    [InlineData("10:00", "10:00")]
    [InlineData("12:00", "09:00")]
    [InlineData("23:00", "01:00")]
    [InlineData("09:00:01", "10:00")]
    public async Task InvalidAvailabilityTimesAreRejected(string start, string end)
    {
        await using var db = Context(); var vet = await NewVet(db, await Clinic(db));
        Assert.False((await new VeterinerYonetimService(db)
            .MusaitlikKaydetAsync(vet, null, Range(start, end), Ct)).Basarili);
        Assert.Empty(await db.VeterinerMusaitlikleri.ToListAsync(Ct));
    }

    [Theory]
    [InlineData("start")] [InlineData("end")] [InlineData("day")]
    public async Task MissingTimesAndInvalidDayAreRejected(string invalid)
    {
        await using var db = Context(); var vet = await NewVet(db, await Clinic(db));
        var input = Range();
        if (invalid == "start") input.BaslangicSaati = null;
        if (invalid == "end") input.BitisSaati = null;
        if (invalid == "day") input.Gun = (DayOfWeek)7;
        Assert.False((await new VeterinerYonetimService(db)
            .MusaitlikKaydetAsync(vet, null, input, Ct)).Basarili);
        Assert.Empty(await db.VeterinerMusaitlikleri.ToListAsync(Ct));
    }

    [Theory]
    [InlineData("08:59", "10:00")]
    [InlineData("17:00", "18:01")]
    public async Task AvailabilityOutsideClinicHoursIsRejected(string start, string end)
    {
        await using var db = Context(); var vet = await NewVet(db, await Clinic(db));
        Assert.False((await new VeterinerYonetimService(db)
            .MusaitlikKaydetAsync(vet, null, Range(start, end), Ct)).Basarili);
        Assert.Empty(await db.VeterinerMusaitlikleri.ToListAsync(Ct));
    }

    [Fact]
    public async Task AvailabilityOnClosedClinicDayIsRejected()
    {
        await using var db = Context(); var vet = await NewVet(db, await Clinic(db));
        Assert.False((await new VeterinerYonetimService(db).MusaitlikKaydetAsync(
            vet, null, Range(day: DayOfWeek.Sunday), Ct)).Basarili);
        Assert.Empty(await db.VeterinerMusaitlikleri.ToListAsync(Ct));
    }

    [Fact]
    public async Task SameHoursOnOtherDayAndOtherVeterinerAreIndependent()
    {
        await using var db = Context(); var clinic = await Clinic(db);
        var first = await NewVet(db, clinic, "Birinci");
        var second = await NewVet(db, clinic, "İkinci"); var service = new VeterinerYonetimService(db);
        Id(await service.MusaitlikKaydetAsync(first, null, Range(), Ct));
        Id(await service.MusaitlikKaydetAsync(first, null, Range(day: DayOfWeek.Tuesday), Ct));
        Id(await service.MusaitlikKaydetAsync(second, null, Range(), Ct));
        await using var read = Context();
        Assert.Equal(2, await read.VeterinerMusaitlikleri.CountAsync(s => s.VeterinerId == first, Ct));
        Assert.Single(await read.VeterinerMusaitlikleri.Where(s => s.VeterinerId == second).ToListAsync(Ct));
    }

    [Fact]
    public async Task AvailabilityEditExcludesItsOwnIdAndDeleteKeepsVeteriner()
    {
        await using var db = Context(); var vet = await NewVet(db, await Clinic(db));
        var service = new VeterinerYonetimService(db);
        var id = Id(await service.MusaitlikKaydetAsync(vet, null, Range(), Ct));
        Id(await service.MusaitlikKaydetAsync(vet, id, Range(), Ct));
        Id(await service.MusaitlikKaydetAsync(vet, id, Range("13:00", "17:00"), Ct));
        await using (var read = Context())
        {
            var saved = await read.VeterinerMusaitlikleri.SingleAsync(Ct);
            Assert.Equal(id, saved.Id); Assert.Equal(new TimeOnly(13, 0), saved.BaslangicSaati);
        }
        Id(await service.MusaitlikSilAsync(id, Ct));
        await using var verify = Context();
        Assert.Empty(await verify.VeterinerMusaitlikleri.ToListAsync(Ct));
        Assert.Single(await verify.Veterinerler.ToListAsync(Ct));
    }

    [Fact]
    public async Task EditingAvailabilityIntoAnotherIntervalIsRejected()
    {
        await using var db = Context(); var vet = await NewVet(db, await Clinic(db));
        var service = new VeterinerYonetimService(db);
        var first = Id(await service.MusaitlikKaydetAsync(vet, null, Range(), Ct));
        Id(await service.MusaitlikKaydetAsync(vet, null, Range("13:00", "17:00"), Ct));
        Assert.False((await service.MusaitlikKaydetAsync(vet, first, Range("11:00", "14:00"), Ct)).Basarili);
        await using var read = Context();
        Assert.Equal(new TimeOnly(12, 0), (await read.VeterinerMusaitlikleri.SingleAsync(s => s.Id == first, Ct)).BitisSaati);
    }

    [Fact]
    public async Task AvailabilityIdCannotBeMovedToAnotherVeteriner()
    {
        await using var db = Context(); var clinic = await Clinic(db);
        var first = await NewVet(db, clinic, "Birinci"); var second = await NewVet(db, clinic, "İkinci");
        var service = new VeterinerYonetimService(db);
        var id = Id(await service.MusaitlikKaydetAsync(first, null, Range(), Ct));
        var result = await service.MusaitlikKaydetAsync(second, id, Range("14:00", "16:00"), Ct);
        Assert.True(result.Bulunamadi);
        await using var read = Context(); var saved = await read.VeterinerMusaitlikleri.SingleAsync(Ct);
        Assert.Equal(first, saved.VeterinerId); Assert.Equal(new TimeOnly(10, 0), saved.BaslangicSaati);
    }

    [Theory]
    [InlineData("close")] [InlineData("late-open")] [InlineData("early-close")]
    public async Task ClinicHoursCannotInvalidateExistingAvailability(string invalid)
    {
        await using var db = Context(); var clinic = await Clinic(db);
        var vet = await NewVet(db, clinic);
        Id(await new VeterinerYonetimService(db).MusaitlikKaydetAsync(vet, null, Range(), Ct));
        var input = Week(); var monday = input.Gunler.Single(g => g.Gun == DayOfWeek.Monday);
        if (invalid == "close") monday.Kapali = true;
        if (invalid == "late-open") monday.AcilisSaati = new TimeOnly(11, 0);
        if (invalid == "early-close") monday.KapanisSaati = new TimeOnly(11, 0);
        input.Gunler.Single(g => g.Gun == DayOfWeek.Tuesday).AcilisSaati = new TimeOnly(8, 0);
        Assert.False((await new KlinikYonetimService(db).SaatleriKaydetAsync(clinic, input, Ct)).Basarili);
        await using var read = Context();
        var saved = await read.KlinikCalismaSaatleri.SingleAsync(s => s.KlinikId == clinic && s.Gun == DayOfWeek.Monday, Ct);
        Assert.False(saved.Kapali); Assert.Equal(new TimeOnly(9, 0), saved.AcilisSaati);
        Assert.Equal(new TimeOnly(18, 0), saved.KapanisSaati);
        Assert.Equal(new TimeOnly(9, 0), (await read.KlinikCalismaSaatleri.SingleAsync(s => s.Gun == DayOfWeek.Tuesday, Ct)).AcilisSaati);
        Assert.Single(await read.VeterinerMusaitlikleri.ToListAsync(Ct));
    }

    [Fact]
    public async Task ClinicHoursCanExpandAndChangeUnoccupiedDays()
    {
        await using var db = Context(); var clinic = await Clinic(db);
        var vet = await NewVet(db, clinic);
        Id(await new VeterinerYonetimService(db).MusaitlikKaydetAsync(vet, null, Range(), Ct));
        var input = Week(); input.Gunler[0].AcilisSaati = new TimeOnly(8, 0);
        input.Gunler[1].Kapali = true;
        Id(await new KlinikYonetimService(db).SaatleriKaydetAsync(clinic, input, Ct));
        await using var read = Context();
        Assert.Equal(new TimeOnly(8, 0), (await read.KlinikCalismaSaatleri.SingleAsync(s => s.Gun == DayOfWeek.Monday, Ct)).AcilisSaati);
        Assert.True((await read.KlinikCalismaSaatleri.SingleAsync(s => s.Gun == DayOfWeek.Tuesday, Ct)).Kapali);
        Assert.Single(await read.VeterinerMusaitlikleri.ToListAsync(Ct));
    }

    [Theory]
    [InlineData("specialty")] [InlineData("service")] [InlineData("availability")]
    public async Task VeterinerWithAnyRelationCannotBeDeletedAndCanBeDeactivated(string relation)
    {
        await using var db = Context(); var clinic = await Clinic(db);
        var vet = await NewVet(db, clinic); var service = new VeterinerYonetimService(db);
        if (relation == "availability")
            Id(await service.MusaitlikKaydetAsync(vet, null, Range(), Ct));
        else
            Id(await service.AtamalariKaydetAsync(vet, new VeterinerAtamaInputModel
            {
                UzmanlikIdleri = relation == "specialty" ? [await Specialty(db)] : [],
                HizmetIdleri = relation == "service" ? [await Service(db, clinic)] : []
            }, Ct));
        Assert.False((await service.SilAsync(vet, Ct)).Basarili);
        Id(await service.KaydetAsync(vet, Vet(clinic, active: false), Ct));
        await using var read = Context();
        var saved = await new VeterinerYonetimService(read).GetirAsync(vet, Ct);
        Assert.NotNull(saved); Assert.False(saved.Aktif);
        Assert.Equal(1, saved.Uzmanliklar.Count + saved.Hizmetler.Count + saved.Musaitlikler.Count);
    }

    [Fact]
    public async Task AssignedSpecialtyAndServiceCannotBeDeletedUntilUnassigned()
    {
        await using var db = Context(); var clinic = await Clinic(db);
        var vet = await NewVet(db, clinic); var specialty = await Specialty(db);
        var offered = await Service(db, clinic); var service = new VeterinerYonetimService(db);
        Id(await service.AtamalariKaydetAsync(vet, new VeterinerAtamaInputModel
            { UzmanlikIdleri = [specialty], HizmetIdleri = [offered] }, Ct));
        Assert.False((await service.UzmanlikSilAsync(specialty, Ct)).Basarili);
        Assert.False((await new KlinikYonetimService(db).HizmetSilAsync(offered, Ct)).Basarili);
        Id(await service.AtamalariKaydetAsync(vet, new VeterinerAtamaInputModel(), Ct));
        Id(await service.UzmanlikSilAsync(specialty, Ct));
        Id(await new KlinikYonetimService(db).HizmetSilAsync(offered, Ct));
        Id(await service.SilAsync(vet, Ct));
        await using var read = Context();
        Assert.Empty(await read.Veterinerler.ToListAsync(Ct));
        Assert.Empty(await read.Uzmanliklar.ToListAsync(Ct));
        Assert.Empty(await read.Hizmetler.ToListAsync(Ct));
    }

    [Fact]
    public async Task EligibleVeterinerQueryRequiresActiveVeterinerAndActiveService()
    {
        await using var db = Context(); var clinic = await Clinic(db);
        var active = await NewVet(db, clinic, "Aktif");
        var inactive = await NewVet(db, clinic, "Pasif", false);
        var offered = await Service(db, clinic); var passiveService = await Service(db, clinic, false);
        var service = new VeterinerYonetimService(db);
        foreach (var vet in new[] { active, inactive })
            Id(await service.AtamalariKaydetAsync(vet, new VeterinerAtamaInputModel
                { HizmetIdleri = [offered, passiveService] }, Ct));
        Assert.Equal(active, Assert.Single(await service.HizmetiSunanVeterinerleriGetirAsync(offered, Ct)).Id);
        Assert.Empty(await service.HizmetiSunanVeterinerleriGetirAsync(passiveService, Ct));
        Assert.Empty(await service.HizmetiSunanVeterinerleriGetirAsync(999, Ct));
        Assert.Equal(4, await db.VeterinerHizmetleri.CountAsync(Ct));
    }

    [Fact]
    public async Task DailyPlanReturnsWeeklyIntervalsAndSeparateActiveFlags()
    {
        await using var db = Context(); var clinic = await Clinic(db);
        var vet = await NewVet(db, clinic); var offered = await Service(db, clinic);
        var service = new VeterinerYonetimService(db);
        Id(await service.AtamalariKaydetAsync(vet, new VeterinerAtamaInputModel
            { HizmetIdleri = [offered] }, Ct));
        // Ters ekleme sırası, sorgunun plan aralıklarını sıralamasını denetler.
        Id(await service.MusaitlikKaydetAsync(vet, null, Range("13:00", "17:00"), Ct));
        Id(await service.MusaitlikKaydetAsync(vet, null, Range("09:00", "12:00"), Ct));
        var monday = new DateOnly(2026, 12, 7);
        var plan = await service.GunlukPlanGetirAsync(vet, monday, offered, Ct);
        Assert.NotNull(plan); Assert.Equal(vet, plan.VeterinerId); Assert.Equal(monday, plan.Tarih);
        Assert.True(plan.VeterinerAktif); Assert.True(plan.KlinikAcik);
        Assert.True(plan.HizmetAktif); Assert.True(plan.HizmetAtanmis);
        Assert.Equal(new[] { new TimeOnly(9, 0), new TimeOnly(13, 0) }, plan.Araliklar.Select(a => a.BaslangicSaati));
        Id(await service.KaydetAsync(vet, Vet(clinic, active: false), Ct));
        var inactive = await service.GunlukPlanGetirAsync(vet, monday, offered, Ct);
        Assert.NotNull(inactive); Assert.False(inactive.VeterinerAktif);
        Assert.Equal(2, inactive.Araliklar.Count);
        Assert.Single(await db.VeterinerHizmetleri.ToListAsync(Ct));
    }

    [Fact]
    public async Task DailyPlanDistinguishesClosedDayMissingServiceAndNoServiceFilter()
    {
        await using var db = Context(); var clinic = await Clinic(db);
        var vet = await NewVet(db, clinic); var service = new VeterinerYonetimService(db);
        var closed = await service.GunlukPlanGetirAsync(vet, new DateOnly(2026, 12, 6), null, Ct);
        Assert.NotNull(closed); Assert.False(closed.KlinikAcik); Assert.Empty(closed.Araliklar);
        Assert.Null(closed.HizmetAktif);
        var missing = await service.GunlukPlanGetirAsync(vet, new DateOnly(2026, 12, 7), 999, Ct);
        Assert.NotNull(missing); Assert.False(missing.HizmetAktif); Assert.False(missing.HizmetAtanmis);
        Assert.Null(await service.GunlukPlanGetirAsync(999, new DateOnly(2026, 12, 7), null, Ct));
    }

    [Fact]
    public async Task MissingIdsReturnMissingResultsWithoutCreatingRows()
    {
        await using var db = Context(); var service = new VeterinerYonetimService(db);
        Assert.Null(await service.GetirAsync(999, Ct));
        Assert.Null(await service.UzmanlikGetirAsync(999, Ct));
        Assert.Null(await service.MusaitlikGetirAsync(999, Ct));
        Assert.True((await service.KaydetAsync(999, Vet(999), Ct)).Bulunamadi);
        Assert.True((await service.SilAsync(999, Ct)).Bulunamadi);
        Assert.True((await service.AtamalariKaydetAsync(999, new VeterinerAtamaInputModel(), Ct)).Bulunamadi);
        Assert.True((await service.UzmanlikKaydetAsync(999, new UzmanlikInputModel { Ad = "Örnek" }, Ct)).Bulunamadi);
        Assert.True((await service.UzmanlikSilAsync(999, Ct)).Bulunamadi);
        Assert.True((await service.MusaitlikKaydetAsync(999, null, Range(), Ct)).Bulunamadi);
        Assert.True((await service.MusaitlikSilAsync(999, Ct)).Bulunamadi);
        Assert.Empty(await db.Veterinerler.ToListAsync(Ct));
    }

    [Theory]
    [InlineData("vet-clinic")] [InlineData("specialty-link")]
    [InlineData("availability-vet")]
    public async Task SqliteForeignKeysRejectOrphanRows(string kind)
    {
        await using var db = Context();
        if (kind == "vet-clinic")
            db.Veterinerler.Add(new Veteriner { Ad = "Örnek", Soyad = "Deneme", Telefon = "05000000000", KlinikId = 999 });
        if (kind == "specialty-link")
            db.VeterinerUzmanliklari.Add(new VeterinerUzmanlik { VeterinerId = 999, UzmanlikId = 999 });
        if (kind == "availability-vet")
            db.VeterinerMusaitlikleri.Add(new VeterinerMusaitlik
                { VeterinerId = 999, Gun = DayOfWeek.Monday, BaslangicSaati = new(9, 0), BitisSaati = new(10, 0) });
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));
        Assert.Equal(787, Assert.IsType<SqliteException>(error.InnerException).SqliteExtendedErrorCode);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public async Task SqliteCompositeForeignKeysRejectCrossClinicService(bool useOtherClinic)
    {
        int vet, offered, clinic, other;
        await using (var db = Context())
        {
            clinic = await Clinic(db); other = await OtherClinic(db);
            vet = await NewVet(db, clinic); offered = await Service(db, other);
        }
        await using var write = Context();
        write.VeterinerHizmetleri.Add(new VeterinerHizmet
            { VeterinerId = vet, HizmetId = offered, KlinikId = useOtherClinic ? other : clinic });
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => write.SaveChangesAsync(Ct));
        Assert.Equal(787, Assert.IsType<SqliteException>(error.InnerException).SqliteExtendedErrorCode);
    }

    [Theory]
    [InlineData("service")] [InlineData("specialty")]
    [InlineData("availability")]
    public async Task SqliteRejectsDuplicateRelationshipAndAvailabilityRows(string kind)
    {
        int vet, clinic, specialty, offered;
        await using (var db = Context())
        {
            clinic = await Clinic(db); vet = await NewVet(db, clinic);
            specialty = await Specialty(db); offered = await Service(db, clinic);
            Id(await new VeterinerYonetimService(db).AtamalariKaydetAsync(vet,
                new VeterinerAtamaInputModel { UzmanlikIdleri = [specialty], HizmetIdleri = [offered] }, Ct));
            Id(await new VeterinerYonetimService(db).MusaitlikKaydetAsync(vet, null, Range(), Ct));
        }
        // Yeni context, EF tracking tekrarından bağımsız SQLite kısıtını sınar.
        await using var write = Context();
        if (kind == "service") write.VeterinerHizmetleri.Add(new VeterinerHizmet
            { VeterinerId = vet, HizmetId = offered, KlinikId = clinic });
        if (kind == "specialty") write.VeterinerUzmanliklari.Add(new VeterinerUzmanlik
            { VeterinerId = vet, UzmanlikId = specialty });
        if (kind == "availability") write.VeterinerMusaitlikleri.Add(new VeterinerMusaitlik
            { VeterinerId = vet, Gun = DayOfWeek.Monday, BaslangicSaati = new(10, 0), BitisSaati = new(12, 0) });
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => write.SaveChangesAsync(Ct));
        var sqlite = Assert.IsType<SqliteException>(error.InnerException);
        Assert.Contains(sqlite.SqliteExtendedErrorCode, new[] { 1555, 2067 });
    }

    [Fact]
    public async Task SqliteRejectsDuplicateNormalizedSpecialtyNames()
    {
        await using (var db = Context()) await Specialty(db, "Cerrahi");
        await using var write = Context();
        write.Uzmanliklar.Add(new Uzmanlik { Ad = "CERRAHİ", NormalizeAd = "CERRAHİ" });
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => write.SaveChangesAsync(Ct));
        Assert.Equal(2067, Assert.IsType<SqliteException>(error.InnerException).SqliteExtendedErrorCode);
    }

    [Theory]
    [InlineData("same-time")] [InlineData("invalid-day")]
    [InlineData("seconds")]
    public async Task SqliteChecksRejectInvalidAvailabilityBypassingService(string kind)
    {
        int vet;
        await using (var db = Context()) vet = await NewVet(db, await Clinic(db));
        await using var write = Context();
        write.VeterinerMusaitlikleri.Add(new VeterinerMusaitlik
        {
            VeterinerId = vet, Gun = kind == "invalid-day" ? (DayOfWeek)7 : DayOfWeek.Monday,
            BaslangicSaati = kind == "seconds" ? new TimeOnly(9, 0, 1) : new TimeOnly(9, 0),
            BitisSaati = kind == "same-time" ? new TimeOnly(9, 0) : new TimeOnly(10, 0)
        });
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => write.SaveChangesAsync(Ct));
        Assert.Equal(275, Assert.IsType<SqliteException>(error.InnerException).SqliteExtendedErrorCode);
    }

    [Fact]
    public async Task SqliteRestrictPreventsDirectVeterinerDeletionWithAvailability()
    {
        int vet;
        await using (var db = Context())
        {
            vet = await NewVet(db, await Clinic(db));
            Id(await new VeterinerYonetimService(db).MusaitlikKaydetAsync(vet, null, Range(), Ct));
        }
        await using var write = Context();
        var saved = await write.Veterinerler.SingleAsync(Ct);
        write.Veterinerler.Remove(saved);
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => write.SaveChangesAsync(Ct));
        Assert.Contains(Assert.IsType<SqliteException>(error.InnerException).SqliteExtendedErrorCode,
            new[] { 787, 1811 });
        await using var read = Context();
        Assert.Single(await read.Veterinerler.ToListAsync(Ct));
        Assert.Single(await read.VeterinerMusaitlikleri.ToListAsync(Ct));
    }

    [Fact]
    public async Task UpgradeFromClinicMigrationPreservesAllExistingModuleData()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        await connection.OpenAsync(Ct);
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        int ownerId, petId, clinicId, serviceId;
        await using (var before = new ApplicationDbContext(options))
        {
            await before.GetService<IMigrator>().MigrateAsync("20261201200813_AddClinicAndServices", Ct);
            // Güncel entity'nin yeni hesap kolonu eski şemada henüz yoktur.
            // Eski sürümün kolonlarıyla eklenen aynı verilerin korunmasını test ederiz.
            using var seed = connection.CreateCommand();
            seed.CommandText = """
                INSERT INTO HayvanSahipleri (Id, Ad, Soyad, Telefon)
                VALUES (1, 'Örnek', 'Deneme', '05000000000');
                INSERT INTO EvcilHayvanlar (Id, Ad, Tur, Kilo, HayvanSahibiId)
                VALUES (1, 'Deneme Pati', 'Kedi', 4.5, 1);
                INSERT INTO Klinikler (Id, Ad, Telefon, Adres)
                VALUES (1, 'Korunan Klinik', '05000000000', 'Kurgusal adres');
                INSERT INTO KlinikCalismaSaatleri
                    (Id, KlinikId, Gun, Kapali, AcilisSaati, KapanisSaati)
                VALUES (1, 1, 1, 0, '09:00:00', '18:00:00');
                INSERT INTO Hizmetler
                    (Id, Ad, SureDakika, UcretKurus, Aktif, KlinikId)
                VALUES (1, 'Korunan Muayene', 30, 12345, 1, 1);
                """;
            await seed.ExecuteNonQueryAsync(Ct);
            ownerId = 1; petId = 1; clinicId = 1; serviceId = 1;
            await before.Database.MigrateAsync(Ct);
        }
        await using var after = new ApplicationDbContext(options);
        Assert.Equal(ownerId, (await after.HayvanSahipleri.SingleAsync(Ct)).Id);
        Assert.Equal(petId, (await after.EvcilHayvanlar.SingleAsync(Ct)).Id);
        Assert.Equal(clinicId, (await after.Klinikler.SingleAsync(Ct)).Id);
        Assert.Equal(new TimeOnly(9, 0), (await after.KlinikCalismaSaatleri.SingleAsync(Ct)).AcilisSaati);
        var savedService = await after.Hizmetler.SingleAsync(Ct);
        Assert.Equal(serviceId, savedService.Id); Assert.Equal(123.45m, savedService.Ucret);
        Assert.Equal("Korunan Muayene", savedService.Ad);
        Assert.Empty(await after.Veterinerler.ToListAsync(Ct));
        Assert.Empty(await after.Uzmanliklar.ToListAsync(Ct));
        Assert.Empty(await after.VeterinerMusaitlikleri.ToListAsync(Ct));
        using var check = connection.CreateCommand(); check.CommandText = "PRAGMA foreign_key_check";
        await using (var rows = await check.ExecuteReaderAsync(Ct)) Assert.False(await rows.ReadAsync(Ct));
        check.CommandText = "PRAGMA quick_check";
        Assert.Equal("ok", (string)(await check.ExecuteScalarAsync(Ct))!);
        Assert.False(after.Database.HasPendingModelChanges());
    }

    [Theory]
    [InlineData(typeof(VeterinerlerController))]
    [InlineData(typeof(UzmanliklarController))]
    [InlineData(typeof(MusaitliklerController))]
    public void EveryNewControllerUsesRoleAuthorizationAndPostAntiforgery(Type type)
    {
        var authorization = type.GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(authorization);
        if (type == typeof(UzmanliklarController)) Assert.Equal(Roller.Admin, authorization.Roles);
        else Assert.Equal(YetkiPolitikalari.HekimIslemleri, authorization.Policy);
        var posts = type.GetMethods().Where(m => m.GetCustomAttribute<HttpPostAttribute>() is not null).ToList();
        Assert.NotEmpty(posts);
        Assert.All(posts, method =>
        {
            Assert.NotNull(method.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>());
            Assert.DoesNotContain(method.GetParameters(), p =>
                p.ParameterType.Namespace == "Vetsystem.Models.Entities");
            foreach (var parameter in method.GetParameters().Where(p => p.Name == "id"))
                Assert.NotNull(parameter.GetCustomAttribute<FromRouteAttribute>());
        });
    }
}

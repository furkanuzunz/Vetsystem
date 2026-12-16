using System.Data.Common;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Vetsystem.Data;
using Vetsystem.Models.Api;
using Vetsystem.Models.Entities;
using Vetsystem.Security;
using Vetsystem.Services;
using Xunit;

namespace Vetsystem.Tests;

public class ApiQueryServiceTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(null, Roller.Admin, true)]
    [InlineData(HealthTestData.AdminId, Roller.Admin, false)]
    [InlineData(HealthTestData.MemberAId, "BilinmeyenRol", true)]
    public async Task MissingIdentityOrUnsupportedRoleHasNoReadScope(
        string? id, string? role, bool authenticated)
    {
        await using var data = await HealthTestData.CreateAsync(Ct);
        var service = new ApiOkumaService(data.Db, new TestActor(id, role, authenticated));
        var animals = await service.HayvanlariListeleAsync(new(), Ct);
        var vets = await service.VeterinerleriListeleAsync(new(), Ct);
        Assert.Equal(0, animals.ToplamKayit); Assert.Empty(animals.Kayitlar);
        Assert.Equal(0, vets.ToplamKayit); Assert.Empty(vets.Kayitlar);
        Assert.Null(await service.HayvanGetirAsync(data.PetA, Ct));
        Assert.Null(await service.VeterinerGetirAsync(data.VetA, Ct));
        Assert.Null(await service.AsilariListeleAsync(data.PetA, new(), Ct));
        Assert.Null(await service.MuayeneleriListeleAsync(data.PetA, new(), Ct));
        Assert.Null(await service.RandevuRaporuAsync(new(), Ct));
        Assert.Null(await service.HizmetRaporuAsync(new(), Ct));
    }

    [Theory]
    [InlineData(HealthTestData.MemberAId, Roller.Uye)]
    [InlineData(HealthTestData.VetAId, Roller.Veteriner)]
    [InlineData(HealthTestData.UnlinkedVetId, Roller.Veteriner)]
    public async Task ReportsRejectNonAdminBeforeAnySqlIsExecuted(string id, string role)
    {
        await using var data = await HealthTestData.CreateAsync(Ct);
        var capture = new QueryCapture();
        await using var read = ReadContext(data.Db, capture);
        var service = new ApiOkumaService(read, new TestActor(id, role));
        Assert.Null(await service.RandevuRaporuAsync(new(), Ct));
        Assert.Null(await service.HizmetRaporuAsync(new(), Ct));
        Assert.Empty(capture.Commands);
    }

    [Fact]
    public async Task OwnershipAndClinicScopeAreAppliedBeforeCountAndPagination()
    {
        await using var data = await HealthTestData.CreateAsync(Ct);
        var member = new ApiOkumaService(data.Db,
            new TestActor(HealthTestData.MemberAId, Roller.Uye));
        var page = await member.HayvanlariListeleAsync(new() { Page = 2, PageSize = 1 }, Ct);
        Assert.Equal(3, page.ToplamKayit); Assert.Single(page.Kayitlar);
        Assert.Contains(page.Kayitlar[0].Id, new[] { data.PetA, data.SharedPet, data.UnassignedPet });
        Assert.Null(await member.HayvanGetirAsync(data.PetB, Ct));
        Assert.NotNull(await member.HayvanGetirAsync(data.UnassignedPet, Ct));
        var vet = new ApiOkumaService(data.Db,
            new TestActor(HealthTestData.VetAId, Roller.Veteriner));
        var patients = await vet.HayvanlariListeleAsync(new() { PageSize = 1 }, Ct);
        Assert.Equal(3, patients.ToplamKayit); Assert.Single(patients.Kayitlar);
        Assert.Null(await vet.HayvanGetirAsync(data.PetB, Ct));
        Assert.Null(await vet.HayvanGetirAsync(data.UnassignedPet, Ct));
    }

    [Fact]
    public async Task VeterinarianCollectionsDoNotAddAQueryForEachResult()
    {
        await using var data = await AppointmentTestData.CreateAsync(Ct);
        var capture = new QueryCapture();
        await using var read = ReadContext(data.Db, capture);
        var service = new ApiOkumaService(read,
            new TestActor(HealthTestData.AdminId, Roller.Admin));
        var first = await service.VeterinerleriListeleAsync(new() { PageSize = 1 }, Ct);
        var oneCount = capture.Commands.Count;
        Assert.Single(first.Kayitlar); Assert.NotEmpty(first.Kayitlar[0].Hizmetler);
        capture.Commands.Clear();
        var all = await service.VeterinerleriListeleAsync(new() { PageSize = 100 }, Ct);
        Assert.True(all.Kayitlar.Count > 1);
        Assert.Equal(oneCount, capture.Commands.Count);
        Assert.InRange(oneCount, 2, 4);
        Assert.Contains(capture.Commands, sql => sql.Contains("LIMIT", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("1.11", "2.22", "3.33")]
    [InlineData("999999.99", "0.01", "1000000.00")]
    [InlineData("1000000.00", "1000000.00", "2000000.00")]
    public async Task ReportsSumStoredIntegerCentsExactlyInSql(
        string first, string second, string expectedText)
    {
        await using var data = await AppointmentTestData.CreateAsync(Ct);
        decimal Money(string text) => decimal.Parse(text, CultureInfo.InvariantCulture);
        data.Db.Randevular.AddRange(
            Completed(data, 9, Money(first)), Completed(data, 11, Money(second)));
        await data.Db.SaveChangesAsync(Ct);
        // Hizmetin güncel fiyatı rapordaki eski randevu snapshot'ını değiştiremez.
        var currentService = await data.Db.Hizmetler.SingleAsync(h => h.Id == data.ServiceId, Ct);
        currentService.Ucret = 987.65m;
        await data.Db.SaveChangesAsync(Ct);
        data.Db.ChangeTracker.Clear();
        var capture = new QueryCapture();
        await using var read = ReadContext(data.Db, capture);
        var api = new ApiOkumaService(read, new TestActor(HealthTestData.AdminId, Roller.Admin));
        var appointments = await api.RandevuRaporuAsync(new(), Ct);
        var services = await api.HizmetRaporuAsync(new(), Ct);
        Assert.NotNull(appointments); Assert.NotNull(services);
        Assert.Equal(2, appointments.ToplamRandevuSayisi);
        Assert.Equal(2, appointments.TamamlananRandevuSayisi);
        Assert.Equal(Money(expectedText), appointments.TamamlananRandevularinKayitliUcretToplami);
        var service = Assert.Single(services.Hizmetler.Kayitlar);
        Assert.Equal(Money(expectedText), service.TamamlananRandevularinKayitliUcretToplami);
        var sql = string.Join('\n', capture.Commands).ToUpperInvariant();
        Assert.Contains("SUM(", sql);
        Assert.DoesNotContain("EF_SUM", sql);
        Assert.DoesNotContain("REAL", sql);
        Assert.Contains("GROUP BY", sql);
        Assert.Contains("LIMIT", sql);
        var storageTypes = await read.Database.SqlQueryRaw<string>(
            "SELECT typeof(\"HizmetUcreti\") AS \"Value\" FROM \"Randevular\"")
            .ToListAsync(Ct);
        Assert.Equal(2, storageTypes.Count);
        Assert.All(storageTypes, type => Assert.Equal("integer", type));
    }

    private static ApplicationDbContext ReadContext(ApplicationDbContext original,
        QueryCapture capture) => new(new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseSqlite(original.Database.GetDbConnection()).AddInterceptors(capture).Options);

    private static Randevu Completed(AppointmentTestData data, int hour, decimal price) => new()
    {
        EvcilHayvanId = data.Health.PetA, KlinikId = data.Health.ClinicA,
        VeterinerId = data.Health.VetA, HizmetId = data.ServiceId,
        RandevuTarihi = data.Date.AddDays(-1), BaslangicSaati = new TimeOnly(hour, 0),
        BitisSaati = new TimeOnly(hour + 1, 0), HizmetSuresiDakika = 60,
        HizmetUcreti = price, Durum = RandevuDurumu.Tamamlandi,
        OlusturanKullaniciId = HealthTestData.AdminId, OlusturulmaZamani = data.Clock.UtcSimdi,
        OnayRedKullaniciId = HealthTestData.AdminId, OnayRedZamani = data.Clock.UtcSimdi,
        SonIslemKullaniciId = HealthTestData.AdminId, SonIslemZamani = data.Clock.UtcSimdi
    };

    private sealed class QueryCapture : DbCommandInterceptor
    {
        public List<string> Commands { get; } = [];
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData,
            InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            Commands.Add(command.CommandText);
            return ValueTask.FromResult(result);
        }
    }
}

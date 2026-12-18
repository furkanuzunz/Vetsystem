using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Vetsystem.Models.Api;
using Vetsystem.Models.Entities;
using Vetsystem.Services;
using Xunit;

namespace Vetsystem.Tests;

public class McpCalendarAndBookingTests : McpHttpTestBase
{
    private const string Calendar = "asi_takvimi_getir";
    private const string Booking = "randevu_olustur";
    private Dictionary<string, object?> BookingArgs() => new()
    {
        ["evcilHayvanId"] = Data.Health.PetA, ["hizmetId"] = Data.ServiceId,
        ["veterinerId"] = Data.Health.VetA,
        ["randevuTarihi"] = Data.Date.ToString("yyyy-MM-dd"),
        ["baslangicSaati"] = "09:00", ["aciklama"] = "McpCreatedOnly"
    };

    [Theory]
    [InlineData("member")]
    [InlineData("vet")]
    [InlineData("admin")]
    public async Task RealSdkDiscoversFourToolsReadsCalendarAndEnforcesBookingRole(string role)
    {
        var account = role == "admin" ? Data.Health.Admin : role == "vet"
            ? Data.Health.VetAccountA : Data.Health.MemberA;
        await using var connection = await ConnectAsync(await MintBearerAsync(account));
        Assert.Equal(4, (await connection.Client.ListToolsAsync(cancellationToken: Ct)).Count);
        Success(await connection.Client.CallToolAsync(VeterinariansTool, cancellationToken: Ct));
        Success(await connection.Client.CallToolAsync(AvailabilityTool,
            AvailabilityArguments(), cancellationToken: Ct));
        var calendar = Success(await connection.Client.CallToolAsync(Calendar,
            new Dictionary<string, object?> { ["evcilHayvanId"] = Data.Health.PetA }, cancellationToken: Ct));
        Assert.Equal(Data.Health.VaccineA,
            calendar.GetProperty("enYakinGelecekDoz").GetProperty("id").GetInt32());
        var byName = Success(await connection.Client.CallToolAsync(Calendar,
            new Dictionary<string, object?> { ["hayvanAdi"] = "HttpPetAOnly" }, cancellationToken: Ct));
        Assert.True(JsonElement.DeepEquals(calendar, byName));
        var rest = await GetJsonAsync($"/api/v1/hayvanlar/{Data.Health.PetA}/asilar");
        Assert.True(JsonElement.DeepEquals(rest, calendar.GetProperty("asilar")));
        var bookingResult = await connection.Client.CallToolAsync(Booking, BookingArgs(), cancellationToken: Ct);
        if (role == "vet")
        {
            ToolError(bookingResult, 404);
            await AssertOriginalAppointmentsAsync();
            return;
        }
        var result = Success(bookingResult);
        Assert.Equal("OnayBekliyor", result.GetProperty("durum").GetString());
        var id = result.GetProperty("id").GetInt32();
        await using var db = Data.Host.Database();
        var row = await db.Randevular.AsNoTracking().SingleAsync(x => x.Id == id, Ct);
        Assert.Equal(account.Id, row.OlusturanKullaniciId);
        Assert.Equal(RandevuDurumu.OnayBekliyor, row.Durum);
        Assert.Null(row.OnayRedKullaniciId);
        Assert.Equal(60, row.HizmetSuresiDakika);
        Assert.Equal(123.45m, row.HizmetUcreti);
        Assert.Equal(new TimeOnly(9, 0), row.BaslangicSaati);
        Assert.Equal(new TimeOnly(10, 0), row.BitisSaati);
        Assert.Equal(6, await db.Randevular.CountAsync(Ct));
        Assert.True(JsonElement.DeepEquals(result, await GetJsonAsync($"/api/v1/randevular/{id}")));
    }

    [Theory]
    [InlineData("id", false)]
    [InlineData("name", false)]
    [InlineData("id", true)]
    [InlineData("name", true)]
    public async Task MemberAndVetCannotReadForeignVaccineByIdOrName(string mode, bool vet)
    {
        await using var connection = await ConnectAsync(await MintBearerAsync(
            vet ? Data.Health.VetAccountA : Data.Health.MemberA));
        ToolError(await connection.Client.CallToolAsync(Calendar,
            mode == "id" ? new Dictionary<string, object?> { ["evcilHayvanId"] = Data.Health.PetB }
                : new() { ["hayvanAdi"] = "HttpPetBOnly" }, cancellationToken: Ct), 404);
    }

    [Fact]
    public async Task SameNameNeedsExplicitSelectionAndCannotLeakForeignCandidates()
    {
        await using (var db = Data.Host.Database())
        {
            foreach (var id in new[] { Data.Health.PetA, Data.Health.UnassignedPet, Data.Health.PetB })
                (await db.EvcilHayvanlar.SingleAsync(h => h.Id == id, Ct)).Ad = "Pamuk";
            await db.SaveChangesAsync(Ct);
        }
        await using var connection = await ConnectAsync(await MintBearerAsync(Data.Health.MemberA));
        var result = Success(await connection.Client.CallToolAsync(Calendar,
            new Dictionary<string, object?> { ["hayvanAdi"] = "Pamuk" }, cancellationToken: Ct));
        Assert.Equal("SecimGerekli", result.GetProperty("durum").GetString());
        Assert.Equal(2, result.GetProperty("toplamEslesen").GetInt32());
        Assert.Equal(JsonValueKind.Null, result.GetProperty("asilar").ValueKind);
        Assert.Equal(JsonValueKind.Null, result.GetProperty("enYakinGelecekDoz").ValueKind);
        var candidates = result.GetProperty("adaylar").EnumerateArray().ToArray();
        Assert.Equal(2, candidates.Length);
        Assert.DoesNotContain(candidates, x => x.GetProperty("evcilHayvanId").GetInt32() == Data.Health.PetB);
        Assert.All(candidates, x => Assert.Equal(2, x.EnumerateObject().Count()));
    }

    [Fact]
    public async Task NearestDoseUsesAllAuthorizedPagesAndExcludesOtherClinicRecords()
    {
        int nearest;
        await using (var db = Data.Host.Database())
        {
            db.KlinikHastaKayitlari.Add(new KlinikHastaKaydi { EvcilHayvanId = Data.Health.PetA,
                KlinikId = Data.Health.ClinicB, OlusturanKullaniciId = Data.Health.Admin.Id,
                OlusturulmaZamani = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync(Ct);
            var older = new AsiKaydi { EvcilHayvanId = Data.Health.PetA, KlinikId = Data.Health.ClinicA,
                AsiAdi = "OlderButNextDose", UygulamaTarihi = Data.Health.Today.AddDays(-30),
                SonrakiDozTarihi = Data.Health.Today.AddDays(2),
                OlusturanKullaniciId = Data.Health.VetAccountA.Id, OlusturulmaZamani = DateTimeOffset.UtcNow };
            db.AsiKayitlari.Add(older);
            db.AsiKayitlari.Add(new AsiKaydi { EvcilHayvanId = Data.Health.PetA, KlinikId = Data.Health.ClinicB,
                AsiAdi = "OtherClinicPrivateDose", UygulamaTarihi = Data.Health.Today.AddDays(-2),
                SonrakiDozTarihi = Data.Health.Today.AddDays(1),
                OlusturanKullaniciId = Data.Health.VetAccountB.Id, OlusturulmaZamani = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync(Ct); nearest = older.Id;
        }
        await using var connection = await ConnectAsync(await MintBearerAsync(Data.Health.VetAccountA));
        var result = Success(await connection.Client.CallToolAsync(Calendar,
            new Dictionary<string, object?> { ["evcilHayvanId"] = Data.Health.PetA, ["pageSize"] = 1 }, cancellationToken: Ct));
        Assert.Equal(2, result.GetProperty("asilar").GetProperty("toplamKayit").GetInt32());
        Assert.Equal(nearest, result.GetProperty("enYakinGelecekDoz").GetProperty("id").GetInt32());
        Assert.DoesNotContain("OtherClinicPrivateDose", result.GetRawText());
        Assert.NotEqual(nearest, Rows(result.GetProperty("asilar"))[0].GetProperty("id").GetInt32());
    }

    [Fact]
    public async Task MissingRecordedFutureDoseIsNullWithoutAnyPrediction()
    {
        await using (var db = Data.Host.Database())
        {
            (await db.AsiKayitlari.SingleAsync(a => a.Id == Data.Health.VaccineA, Ct))
                .SonrakiDozTarihi = Data.Health.Today.AddDays(-1);
            await db.SaveChangesAsync(Ct);
        }
        await using var connection = await ConnectAsync(await MintBearerAsync(Data.Health.MemberA));
        var result = Success(await connection.Client.CallToolAsync(Calendar,
            new Dictionary<string, object?> { ["evcilHayvanId"] = Data.Health.PetA }, cancellationToken: Ct));
        Assert.Equal(JsonValueKind.Null, result.GetProperty("enYakinGelecekDoz").ValueKind);
        Assert.Single(Rows(result.GetProperty("asilar")));
    }

    [Theory]
    [InlineData("empty")]
    [InlineData("both")]
    [InlineData("zero")]
    [InlineData("long-name")]
    [InlineData("page")]
    [InlineData("page-size")]
    public async Task CalendarRejectsInvalidOrAmbiguousSelectorInputs(string change)
    {
        var args = new Dictionary<string, object?> { ["evcilHayvanId"] = Data.Health.PetA };
        switch (change)
        {
            case "empty": args.Clear(); break;
            case "both": args["hayvanAdi"] = "Pamuk"; break;
            case "zero": args["evcilHayvanId"] = 0; break;
            case "long-name": args.Clear(); args["hayvanAdi"] = new string('x', 101); break;
            case "page": args["page"] = 0; break;
            case "page-size": args["pageSize"] = 101; break;
        }
        await using var connection = await ConnectAsync(await MintBearerAsync(Data.Health.MemberA));
        ToolError(await connection.Client.CallToolAsync(Calendar, args, cancellationToken: Ct), 400);
    }

    [Theory]
    [InlineData("evcilHayvanId")]
    [InlineData("veterinerId")]
    [InlineData("hizmetId")]
    public async Task BookingCannotUseForeignResourcesEvenWithForgedRoleArguments(string field)
    {
        var args = BookingArgs();
        args[field] = field == "evcilHayvanId" ? Data.Health.PeerPet
            : field == "veterinerId" ? Data.Health.VetB : Data.ForeignServiceId;
        args["kullaniciId"] = Data.Health.Admin.Id; args["rol"] = "Admin";
        await using var connection = await ConnectAsync(await MintBearerAsync(Data.Health.MemberA));
        ToolError(await connection.Client.CallToolAsync(Booking, args, cancellationToken: Ct), 404);
        await AssertOriginalAppointmentsAsync();
    }

    [Theory]
    [InlineData("veterinerId", -1)]
    [InlineData("hizmetId", 0)]
    [InlineData("evcilHayvanId", 0)]
    [InlineData("randevuTarihi", "not-a-date")]
    [InlineData("randevuTarihi", "2026-02-30")]
    [InlineData("randevuTarihi", "0001-01-01")]
    [InlineData("baslangicSaati", "09:00:01")]
    [InlineData("baslangicSaati", "25:00")]
    [InlineData("baslangicSaati", "08:30")]
    public async Task BookingRejectsInvalidParametersWithoutWriting(string field, object value)
    {
        var args = BookingArgs(); args[field] = value;
        await using var connection = await ConnectAsync(await MintBearerAsync(Data.Health.MemberA));
        ToolError(await connection.Client.CallToolAsync(Booking, args, cancellationToken: Ct), 400);
        await AssertOriginalAppointmentsAsync();
    }

    [Fact]
    public async Task RepeatRequestReturnsConflictAndServerFieldsCannotBeChosen()
    {
        var args = BookingArgs(); args["kullaniciId"] = Data.Health.Admin.Id;
        args["rol"] = "Admin"; args["ucret"] = 0; args["hizmetSuresiDakika"] = 1;
        args["bitisSaati"] = "09:01"; args["durum"] = "Onaylandi";
        await using var connection = await ConnectAsync(await MintBearerAsync(Data.Health.MemberA));
        var result = Success(await connection.Client.CallToolAsync(Booking, args, cancellationToken: Ct));
        ToolError(await connection.Client.CallToolAsync(Booking, args, cancellationToken: Ct), 409);
        await using var db = Data.Host.Database();
        var row = await db.Randevular.SingleAsync(r => r.Id == result.GetProperty("id").GetInt32(), Ct);
        Assert.Equal(Data.Health.MemberA.Id, row.OlusturanKullaniciId);
        Assert.Equal(RandevuDurumu.OnayBekliyor, row.Durum);
        Assert.Equal(123.45m, row.HizmetUcreti); Assert.Equal(60, row.HizmetSuresiDakika);
        Assert.Equal(6, await db.Randevular.CountAsync(Ct));
    }

    [Fact]
    public async Task TwoRealSdkClientsRaceForOneSlotOnlyOneSqliteWriteCommits()
    {
        var aToken = await MintBearerAsync(Data.Health.MemberA);
        using var secondLogin = Data.Host.NewClient();
        var bToken = await MintBearerAsync(Data.Health.MemberB, secondLogin);
        await using var a = await ConnectAsync(aToken);
        await using var b = await ConnectAsync(bToken);
        var argsA = BookingArgs(); var argsB = BookingArgs();
        argsB["evcilHayvanId"] = Data.Health.PeerPet;
        var responses = await Task.WhenAll(
            a.Client.CallToolAsync(Booking, argsA, cancellationToken: Ct).AsTask(),
            b.Client.CallToolAsync(Booking, argsB, cancellationToken: Ct).AsTask());
        Assert.Single(responses, r => r.IsError != true);
        ToolError(Assert.Single(responses, r => r.IsError == true), 409);
        await using var db = Data.Host.Database();
        Assert.Equal(6, await db.Randevular.CountAsync(Ct));
        Assert.Single(await db.Randevular.Where(r => r.VeterinerId == Data.Health.VetA &&
            r.RandevuTarihi == Data.Date && r.BaslangicSaati == new TimeOnly(9, 0)).ToListAsync(Ct));
    }

    [Fact]
    public async Task UnexpectedServiceFailureReturnsSafeToolErrorWithoutTechnicalDetails()
    {
        var bearer = await MintBearerAsync(Data.Health.MemberA);
        await using var host = Data.Host.WithWebHostBuilder(builder => builder.ConfigureServices(s =>
            s.AddScoped<IApiRandevuService, FailingBookingService>()));
        await using var connection = await ConnectAsync(bearer, host);
        ToolError(await connection.Client.CallToolAsync(Booking, BookingArgs(), cancellationToken: Ct), 500);
        await AssertOriginalAppointmentsAsync();
    }
}

internal sealed class FailingBookingService : IApiRandevuService
{
    public Task<KayitSonucu> OlusturAsync(RandevuOlusturDto input, CancellationToken ct) =>
        throw new InvalidOperationException("SQLite private-connection private-health-note");
    public Task<SayfalanmisSonucDto<RandevuDto>> ListeleAsync(RandevuSorgusu s, CancellationToken ct) => throw new NotSupportedException();
    public Task<RandevuDto?> GetirAsync(int id, CancellationToken ct) => throw new NotSupportedException();
    public Task<(RandevuMusaitlikDto? Veri, KayitSonucu? Hata)> UygunSaatlerAsync(UygunSaatSorgusu s, CancellationToken ct) => throw new NotSupportedException();
}

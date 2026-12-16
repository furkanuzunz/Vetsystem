using System.Net;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Models.Entities;
using Xunit;

namespace Vetsystem.Tests;

public class ApiReportHttpTests : ApiHttpTestBase
{
    [Theory]
    [InlineData("member", "randevular")]
    [InlineData("member", "hizmetler")]
    [InlineData("vet", "randevular")]
    [InlineData("vet", "hizmetler")]
    public async Task ProductionReportsReturn403ForEveryNonAdminRole(string role, string report)
    {
        await LoginAsync(role == "member" ? Data.Health.MemberA : Data.Health.VetAccountA);
        using var response = await Client.GetAsync("/api/v1/raporlar/" + report, Ct);
        await AssertProblemAsync(response, HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData("randevular")]
    [InlineData("raporlar/randevular")]
    [InlineData("raporlar/hizmetler")]
    [InlineData("asilar")]
    [InlineData("muayeneler")]
    public async Task ReversedDateIntervalsReturn400(string kind)
    {
        await LoginAsync(Data.Health.Admin);
        var path = kind is "asilar" or "muayeneler"
            ? $"/api/v1/hayvanlar/{Data.Health.PetA}/{kind}"
            : "/api/v1/" + kind;
        using var response = await Client.GetAsync(path + "?baslangicTarihi=2030-12-31&bitisTarihi=2030-01-01", Ct);
        await AssertProblemAsync(response, HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("hayvan")]
    [InlineData("veteriner")]
    [InlineData("hizmet")]
    [InlineData("durum")]
    [InlineData("tarih")]
    [InlineData("aralik")]
    public async Task AppointmentFiltersReturnOnlyMatchingDatabaseRows(string filter)
    {
        await LoginAsync(Data.Health.Admin);
        var query = filter switch
        {
            "hayvan" => $"hayvanId={Data.Health.PetA}",
            "veteriner" => $"veterinerId={Data.Health.VetA}",
            "hizmet" => $"hizmetId={Data.ForeignServiceId}",
            "durum" => "durum=Onaylandi",
            "tarih" => $"tarih={Data.Date:yyyy-MM-dd}",
            _ => $"baslangicTarihi={Data.Date:yyyy-MM-dd}&bitisTarihi={Data.Date:yyyy-MM-dd}"
        };
        var json = await GetJsonAsync("/api/v1/randevular?" + query);
        Assert.Equal(filter is "hizmet" or "durum" ? 1 : 3,
            json.GetProperty("toplamKayit").GetInt32());
        if (filter == "hizmet") Assert.Equal(Data.Foreign, Assert.Single(Ids(json)));
        if (filter == "durum") Assert.Equal(Data.PastApproved, Assert.Single(Ids(json)));
    }

    [Fact]
    public async Task AppointmentReportCountsEveryStateAndSumsOnlyCompletedSnapshotFeesExactly()
    {
        var date = await SeedReportRowsAsync(); await LoginAsync(Data.Health.Admin);
        var report = await GetJsonAsync(ReportPath("randevular", date));
        Assert.Equal(6, report.GetProperty("toplamRandevuSayisi").GetInt32());
        Assert.Equal(1, report.GetProperty("bekleyenRandevuSayisi").GetInt32());
        Assert.Equal(1, report.GetProperty("onaylananRandevuSayisi").GetInt32());
        Assert.Equal(1, report.GetProperty("reddedilenRandevuSayisi").GetInt32());
        Assert.Equal(1, report.GetProperty("iptalEdilenRandevuSayisi").GetInt32());
        Assert.Equal(2, report.GetProperty("tamamlananRandevuSayisi").GetInt32());
        Assert.Equal(3.33m, report.GetProperty("tamamlananRandevularinKayitliUcretToplami").GetDecimal());
        var groups = report.GetProperty("veterinerler");
        Assert.Equal(2, groups.GetProperty("toplamKayit").GetInt32());
        Assert.Equal(5, Rows(groups).Single(x => x.GetProperty("veterinerId").GetInt32() == Data.Health.VetA)
            .GetProperty("randevuSayisi").GetInt32());
        Assert.Equal(1, Rows(groups).Single(x => x.GetProperty("veterinerId").GetInt32() == Data.Health.VetB)
            .GetProperty("randevuSayisi").GetInt32());
        AssertDtoJson(report);
    }

    [Fact]
    public async Task ServiceReportGroupsRealServicesAndPreservesIntegerKurusArithmetic()
    {
        var date = await SeedReportRowsAsync(); await LoginAsync(Data.Health.Admin);
        var report = await GetJsonAsync(ReportPath("hizmetler", date));
        var groups = Rows(report.GetProperty("hizmetler")); Assert.Equal(2, groups.Length);
        var primary = groups.Single(x => x.GetProperty("hizmetId").GetInt32() == Data.ServiceId);
        var foreign = groups.Single(x => x.GetProperty("hizmetId").GetInt32() == Data.ForeignServiceId);
        Assert.Equal(5, primary.GetProperty("randevuSayisi").GetInt32());
        Assert.Equal(1, primary.GetProperty("tamamlananRandevuSayisi").GetInt32());
        Assert.Equal(1.11m, primary.GetProperty("tamamlananRandevularinKayitliUcretToplami").GetDecimal());
        Assert.Equal(2.22m, foreign.GetProperty("tamamlananRandevularinKayitliUcretToplami").GetDecimal());
        AssertDtoJson(report);
    }

    [Theory]
    [InlineData("randevular", "veterinerler")]
    [InlineData("hizmetler", "hizmetler")]
    public async Task ReportGroupPaginationDoesNotAlterWholeReportTotals(string report, string groupProperty)
    {
        var date = await SeedReportRowsAsync(); await LoginAsync(Data.Health.Admin);
        var first = await GetJsonAsync(ReportPath(report, date) + "&page=1&pageSize=1");
        var second = await GetJsonAsync(ReportPath(report, date) + "&page=2&pageSize=1");
        Assert.Single(Rows(first.GetProperty(groupProperty)));
        Assert.Single(Rows(second.GetProperty(groupProperty)));
        Assert.Equal(2, first.GetProperty(groupProperty).GetProperty("toplamKayit").GetInt32());
        Assert.NotEqual(Rows(first.GetProperty(groupProperty))[0].GetRawText(),
            Rows(second.GetProperty(groupProperty))[0].GetRawText());
        if (report == "randevular")
        {
            Assert.Equal(6, first.GetProperty("toplamRandevuSayisi").GetInt32());
            Assert.Equal(3.33m, first.GetProperty("tamamlananRandevularinKayitliUcretToplami").GetDecimal());
        }
    }

    [Theory]
    [InlineData("veteriner")]
    [InlineData("hizmet")]
    public async Task ReportFiltersApplyBeforeCountsGroupsAndMoneyAggregation(string filter)
    {
        var date = await SeedReportRowsAsync(); await LoginAsync(Data.Health.Admin);
        var query = filter == "veteriner" ? $"veterinerId={Data.Health.VetB}" : $"hizmetId={Data.ForeignServiceId}";
        var report = await GetJsonAsync(ReportPath("randevular", date) + "&" + query);
        Assert.Equal(1, report.GetProperty("toplamRandevuSayisi").GetInt32());
        Assert.Equal(1, report.GetProperty("tamamlananRandevuSayisi").GetInt32());
        Assert.Equal(2.22m, report.GetProperty("tamamlananRandevularinKayitliUcretToplami").GetDecimal());
    }

    [Theory]
    [InlineData("randevular", "veterinerler")]
    [InlineData("hizmetler", "hizmetler")]
    public async Task EmptyReportDateRangeReturnsZeroAndAnEmptyPage(string report, string groups)
    {
        await LoginAsync(Data.Health.Admin);
        var json = await GetJsonAsync(ReportPath(report, Data.Health.Today.AddDays(-100)));
        Assert.Empty(Rows(json.GetProperty(groups)));
        Assert.Equal(0, json.GetProperty(groups).GetProperty("toplamKayit").GetInt32());
        if (report == "randevular")
        {
            Assert.Equal(0, json.GetProperty("toplamRandevuSayisi").GetInt32());
            Assert.Equal(0m, json.GetProperty("tamamlananRandevularinKayitliUcretToplami").GetDecimal());
        }
    }

    private string ReportPath(string name, DateOnly date) =>
        $"/api/v1/raporlar/{name}?baslangicTarihi={date:yyyy-MM-dd}&bitisTarihi={date:yyyy-MM-dd}";

    private async Task<DateOnly> SeedReportRowsAsync()
    {
        var date = Data.Health.Today.AddDays(-10);
        await using var db = Data.Host.Database();
        var states = new[] { RandevuDurumu.OnayBekliyor, RandevuDurumu.Onaylandi,
            RandevuDurumu.Reddedildi, RandevuDurumu.IptalEdildi,
            RandevuDurumu.Tamamlandi, RandevuDurumu.Tamamlandi };
        for (var i = 0; i < states.Length; i++)
        {
            var foreign = i == 5;
            var approved = states[i] is RandevuDurumu.Onaylandi or RandevuDurumu.Reddedildi or RandevuDurumu.Tamamlandi;
            db.Randevular.Add(new Randevu
            {
                EvcilHayvanId = foreign ? Data.Health.PetB : Data.Health.PetA,
                KlinikId = foreign ? Data.Health.ClinicB : Data.Health.ClinicA,
                VeterinerId = foreign ? Data.Health.VetB : Data.Health.VetA,
                HizmetId = foreign ? Data.ForeignServiceId : Data.ServiceId,
                RandevuTarihi = date, BaslangicSaati = new TimeOnly(9 + i, 0),
                BitisSaati = new TimeOnly(10 + i, 0), HizmetSuresiDakika = 60,
                HizmetUcreti = i == 4 ? 1.11m : i == 5 ? 2.22m : 500m,
                Durum = states[i], OlusturanKullaniciId = Data.Health.Admin.Id,
                OlusturulmaZamani = DateTimeOffset.UtcNow,
                OnayRedKullaniciId = approved ? Data.Health.Admin.Id : null,
                OnayRedZamani = approved ? DateTimeOffset.UtcNow : null,
                Aciklama = "ApiReportRowOnly"
            });
        }
        // Rapor kayıt anındaki tutarı toplamalı; güncel hizmet fiyatını okumamalı.
        (await db.Hizmetler.SingleAsync(x => x.Id == Data.ServiceId, Ct)).Ucret = 999.99m;
        await db.SaveChangesAsync(Ct);
        return date;
    }
}

public class ApiProductionDocumentationTests : ApiHttpTestBase
{
    [Fact]
    public async Task ProductionDoesNotMapTheOpenApiDocumentEvenForAdmin()
    {
        await LoginAsync(Data.Health.Admin);
        using var response = await Client.GetAsync("/openapi/v1.json", Ct);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}

public class ApiDevelopmentDocumentationTests : ApiHttpTestBase
{
    protected override string EnvironmentName => "Development";

    [Fact]
    public async Task DevelopmentOpenApiDocumentsRealPathsDtosStatusCodesAndCookieCsrf()
    {
        await LoginAsync(Data.Health.Admin);
        var doc = await GetJsonAsync("/openapi/v1.json");
        var paths = doc.GetProperty("paths");
        foreach (var route in new[] { "/api/v1/veterinerler", "/api/v1/hayvanlar",
            "/api/v1/randevular", "/api/v1/randevular/{id}/onayla",
            "/api/v1/raporlar/randevular", "/api/v1/raporlar/hizmetler",
            "/api/v1/oturum/antiforgery" })
            Assert.True(paths.TryGetProperty(route, out _), $"OpenAPI yolu eksik: {route}");
        Assert.DoesNotContain("/Hesap/Giris", doc.GetRawText());
        var create = paths.GetProperty("/api/v1/randevular").GetProperty("post");
        Assert.True(create.TryGetProperty("requestBody", out _));
        foreach (var status in new[] { "201", "400", "401", "403", "404", "409" })
            Assert.True(create.GetProperty("responses").TryGetProperty(status, out _), $"OpenAPI durum kodu eksik: {status}");
        Assert.Contains(create.GetProperty("parameters").EnumerateArray(), p =>
            p.GetProperty("name").GetString() == "X-CSRF-TOKEN" &&
            p.GetProperty("in").GetString() == "header" && p.GetProperty("required").GetBoolean());
        Assert.NotEmpty(create.GetProperty("security").EnumerateArray());
        var cookie = doc.GetProperty("components").GetProperty("securitySchemes").GetProperty("IdentityCookie");
        Assert.Equal("cookie", cookie.GetProperty("in").GetString());
        Assert.Equal(".Vetsystem.Identity", cookie.GetProperty("name").GetString());
        var schemas = doc.GetProperty("components").GetProperty("schemas").GetRawText();
        Assert.Contains("RandevuOlusturDto", schemas);
        Assert.DoesNotContain("passwordHash", schemas, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task DevelopmentAnonymousApiAlsoReturns401AndNeverRedirects()
    {
        using var response = await Client.GetAsync("/api/v1/hayvanlar", Ct);
        await AssertProblemAsync(response, HttpStatusCode.Unauthorized);
    }
}

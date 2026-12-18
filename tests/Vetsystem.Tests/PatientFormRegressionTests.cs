using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Models.Entities;
using Vetsystem.Security;
using Xunit;

namespace Vetsystem.Tests;

public class PatientFormRegressionTests : IAsyncLifetime
{
    private IdentityTestHost host = null!;
    private HttpClient client = null!;
    private int pet;
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        host = new IdentityTestHost();
        await host.InitializeDatabaseAsync(Ct);
        client = host.NewClient();
        var admin = await host.CreateAccountAsync(Roller.Admin, Ct);
        using var login = await IdentityTestHost.LoginAsync(client, admin, Ct);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        await using var db = host.Database();
        var owner = new HayvanSahibi { Ad = "Kurgusal", Soyad = "Deneme", Telefon = "05000000000" };
        var animal = new EvcilHayvan { Ad = "Dosya testi", Tur = "Kedi", Kilo = 4, HayvanSahibi = owner };
        db.Add(animal); await db.SaveChangesAsync(Ct); pet = animal.Id;
    }
    public async ValueTask DisposeAsync() { client.Dispose(); await host.DisposeAsync(); }
    private async Task<int> AddClinic(bool active = true)
    {
        await using var db = host.Database();
        var clinic = new Klinik { Ad = "Kurgusal test kliniği", Telefon = "05000000000", Adres = "Deneme", Aktif = active };
        db.Add(clinic); await db.SaveChangesAsync(Ct); return clinic.Id;
    }
    private async Task<string> Form() => WebUtility.HtmlDecode(await client.GetStringAsync($"/KlinikHastalar/Create?evcilHayvanId={pet}", Ct));

    [Fact]
    public async Task PatientInputsHaveTurkishRequiredMessages()
    {
        var html = await Form();
        Assert.DoesNotContain("The Klinik field is required.", html);
        Assert.Contains("data-val-required=\"Bir klinik seçiniz.\"", html);
        Assert.Contains("data-val-required=\"Bir hayvan seçiniz.\"", html);
    }

    [Fact]
    public async Task ExistingAnimalWithoutClinicExplainsOnlyMissingClinicAndDisablesSaving()
    {
        var html = await Form();
        Assert.Contains("Henüz klinik kaydı yok", html);
        Assert.Contains("href=\"/KlinikYonetimi/Edit\"", html);
        Assert.DoesNotContain("Önce bir evcil hayvan ve klinik", html);
        Assert.Contains("selected=\"selected\"", Regex.Match(html, $"<option[^>]*value=\"{pet}\"[^>]*>").Value);
        var form = Regex.Match(html, "<form[^>]*action=\"/KlinikHastalar/Create\".*?</form>", RegexOptions.Singleline).Value;
        Assert.Contains("disabled", Regex.Match(form, "<button[^>]*type=\"submit\"[^>]*>").Value);
        await using var db = host.Database(); Assert.Empty(await db.KlinikHastaKayitlari.ToListAsync(Ct));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ExistingClinicIsListedAndAnInvalidPostRetainsAnimalAndOptions(bool active)
    {
        var clinic = await AddClinic(active);
        Assert.Contains("Kurgusal test kliniği", await Form());
        using var response = await IdentityTestHost.FormPostAsync(client, "/KlinikHastalar/Create",
            new Dictionary<string,string> { ["EvcilHayvanId"] = pet.ToString(), ["KlinikId"] = "0" }, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync(Ct));
        var span = Regex.Match(html, "<span[^>]*data-valmsg-for=\"KlinikId\"[^>]*>(.*?)</span>", RegexOptions.Singleline).Value;
        Assert.Contains("Bir klinik seçiniz.", span);
        var summary = Regex.Match(html, "<div[^>]*data-valmsg-summary[^>]*>.*?</div>", RegexOptions.Singleline).Value;
        Assert.DoesNotContain("Bir klinik seçiniz.", summary);
        Assert.Contains("Kurgusal test kliniği", html);
        Assert.Contains("selected=\"selected\"", Regex.Match(html, $"<option[^>]*value=\"{pet}\"[^>]*>").Value);
        await using var db = host.Database(); Assert.Empty(await db.KlinikHastaKayitlari.ToListAsync(Ct));
    }

    [Fact]
    public async Task RealPostCreatesOneFileAndDuplicateErrorRemainsVisibleWithoutASecondRow()
    {
        var clinic = await AddClinic();
        var input = new Dictionary<string,string> { ["EvcilHayvanId"] = pet.ToString(), ["KlinikId"] = clinic.ToString() };
        using var saved = await IdentityTestHost.FormPostAsync(client, "/KlinikHastalar/Create", input, Ct);
        Assert.Equal(HttpStatusCode.Redirect, saved.StatusCode);
        await using (var db = host.Database()) Assert.Single(await db.KlinikHastaKayitlari.ToListAsync(Ct));
        var detail = WebUtility.HtmlDecode(await client.GetStringAsync(saved.Headers.Location!, Ct));
        Assert.Contains("Hayvanın klinik sağlık dosyası açıldı.", detail);
        using var duplicate = await IdentityTestHost.FormPostAsync(client, "/KlinikHastalar/Create", input, Ct);
        Assert.Equal(HttpStatusCode.OK, duplicate.StatusCode);
        var html = WebUtility.HtmlDecode(await duplicate.Content.ReadAsStringAsync(Ct));
        Assert.Contains("zaten bir hasta dosyası var", html);
        await using var read = host.Database(); Assert.Single(await read.KlinikHastaKayitlari.ToListAsync(Ct));
    }

    [Fact]
    public async Task MissingAnimalsHasItsOwnActionWithoutClaimingTheClinicIsMissing()
    {
        await AddClinic();
        await using (var db = host.Database()) { db.Remove(await db.EvcilHayvanlar.SingleAsync(Ct)); await db.SaveChangesAsync(Ct); }
        var html = WebUtility.HtmlDecode(await client.GetStringAsync("/KlinikHastalar/Create", Ct));
        Assert.Contains("Henüz evcil hayvan kaydı yok", html);
        Assert.Contains("href=\"/EvcilHayvanlar/Create\"", html);
        Assert.DoesNotContain("Henüz klinik kaydı yok", html);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-id")]
    public async Task MalformedClinicIdsStayTurkishAndCannotWrite(string value)
    {
        await AddClinic();
        using var response = await IdentityTestHost.FormPostAsync(client, "/KlinikHastalar/Create",
            new Dictionary<string,string> { ["EvcilHayvanId"] = pet.ToString(), ["KlinikId"] = value }, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync(Ct));
        var span = Regex.Match(html, "<span[^>]*data-valmsg-for=\"KlinikId\"[^>]*>(.*?)</span>", RegexOptions.Singleline).Value;
        if (value.Length == 0) Assert.Contains("gereklidir", span);
        else Assert.Contains("geçerli bir değer", span);
        Assert.DoesNotContain("field is required", html);
        await using var db = host.Database(); Assert.Empty(await db.KlinikHastaKayitlari.ToListAsync(Ct));
    }
}

using System.Net;
using Xunit;

namespace Vetsystem.Tests;

// Alanlar boşken bile tarayıcıya ilan edilen validation mesajlarını gerçek Razor'dan denetler.
public class FormLanguageHttpTests : IAsyncLifetime
{
    private HealthHttpData data = null!;
    private HttpClient client = null!;
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    public async ValueTask InitializeAsync()
    {
        data=await HealthHttpData.CreateAsync("Production",Ct);client=data.Host.NewClient();
        using var login=await IdentityTestHost.LoginAsync(client,data.Admin,Ct);
        Assert.Equal(HttpStatusCode.Redirect,login.StatusCode);
    }
    public async ValueTask DisposeAsync() { client.Dispose();await data.DisposeAsync(); }
    [Theory]
    [InlineData("/KlinikHastalar/Create")]
    [InlineData("/AsiKayitlari/Create")]
    [InlineData("/MuayeneKayitlari/Create")]
    [InlineData("/Randevular/Create")]
    [InlineData("/Veterinerler/Create")]
    [InlineData("/Hizmetler/Create")]
    [InlineData("/KlinikYonetimi/Edit")]
    [InlineData("/HayvanSahipleri/Create")]
    [InlineData("/EvcilHayvanlar/Create")]
    [InlineData("/Uzmanliklar/Create")]
    [InlineData("availability")]
    [InlineData("user")]
    public async Task FormsDoNotAdvertiseEnglishRequiredOrNumberErrors(string path)
    {
        path=path=="availability"?$"/Musaitlikler/Create/{data.VetA}":path=="user"?$"/KullaniciYonetimi/Edit/{data.MemberA.Id}":path;
        var html=WebUtility.HtmlDecode(await client.GetStringAsync(path,Ct));
        Assert.DoesNotContain("field is required",html);
        Assert.DoesNotContain("must be a number",html);
        Assert.Contains("__RequestVerificationToken",html);
    }
}

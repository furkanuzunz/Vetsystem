using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Models.Entities;
using Vetsystem.Security;
using Xunit;

namespace Vetsystem.Tests;

public class OwnerProfileHttpTests : IAsyncLifetime
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private IdentityTestHost host = null!;
    private TestAccount admin = null!, first = null!, second = null!, orphan = null!, empty = null!;
    private int ownerA, ownerB, ownerEmpty;
    private int[] petsA = [], petsB = [];

    public async ValueTask InitializeAsync()
    {
        host = new IdentityTestHost();await host.InitializeDatabaseAsync(Ct);
        admin = await host.CreateAccountAsync(Roller.Admin,Ct);
        first = await host.CreateAccountAsync(Roller.Uye,Ct,userName:"member@vetsystem.example");
        second = await host.CreateAccountAsync(Roller.Uye,Ct,userName:"member2@vetsystem.example");
        orphan = await host.CreateAccountAsync(Roller.Uye,Ct);
        empty = await host.CreateAccountAsync(Roller.Uye,Ct);
        await using var db = host.Database();
        var a = new HayvanSahibi {Ad="Deniz",Soyad="Örnek",Eposta=first.Name,Telefon="05000000001",ApplicationUserId=first.Id};
        var b = new HayvanSahibi {Ad="Ece",Soyad="Kurgusal",Eposta=second.Name,Telefon="05000000002",ApplicationUserId=second.Id};
        var e = new HayvanSahibi {Ad="Boş",Soyad="Profil",Telefon="05000000003",ApplicationUserId=empty.Id};
        var aa = new[]{"Misket","Tarçın","Limon"}.Select(n=>new EvcilHayvan {Ad=n,Tur="Kedi",Kilo=4,HayvanSahibi=a}).ToArray();
        var bb = new[]{"Pamuk","Karamel"}.Select(n=>new EvcilHayvan {Ad=n,Tur="Kedi",Kilo=4,HayvanSahibi=b}).ToArray();
        db.AddRange(a,b,e);db.EvcilHayvanlar.AddRange(aa.Concat(bb));await db.SaveChangesAsync(Ct);
        ownerA=a.Id;ownerB=b.Id;ownerEmpty=e.Id;petsA=aa.Select(p=>p.Id).ToArray();petsB=bb.Select(p=>p.Id).ToArray();
    }
    public async ValueTask DisposeAsync()=>await host.DisposeAsync();

    [Theory]
    [InlineData(false,false)]
    [InlineData(true,false)]
    [InlineData(false,true)]
    [InlineData(true,true)]
    public async Task MemberGetsOnlyTheirPersonalProfileEvenWithForgedSearchAndIds(bool useSecond,bool forged)
    {
        using var client=host.NewClient();var account=useSecond?second:first;
        using var login=await IdentityTestHost.LoginAsync(client,account,Ct);
        var own=useSecond?ownerB:ownerA;var foreign=useSecond?ownerA:ownerB;
        var path="/HayvanSahipleri"+(forged?$"?arama=not-the-owner&id={foreign}&hayvanSahibiId={foreign}":"");
        var main=await MainContent(client,path);
        Assert.Contains("Sahip profilim",main);
        Assert.Contains(useSecond?"Ece Kurgusal":"Deniz Örnek",main);
        Assert.Contains(account.Name,main);Assert.Contains(useSecond?"05000000002":"05000000001",main);
        Assert.Contains("Kayıtlı evcil hayvan sayısı",main);
        Assert.Contains($"<dd>{(useSecond?2:3)}</dd>",main);
        foreach(var name in useSecond?new[]{"Pamuk","Karamel"}:new[]{"Misket","Tarçın","Limon"}) Assert.Contains(name,main);
        foreach(var name in useSecond?new[]{"Misket","Tarçın","Limon"}:new[]{"Pamuk","Karamel"}) Assert.DoesNotContain(name,main);
        Assert.Contains($"href=\"/HayvanSahipleri/Edit/{own}\"",main);
        Assert.Contains("Profili düzenle",main);Assert.Contains("Hayvanlarım",main);
        foreach(var id in useSecond?petsB:petsA) Assert.Contains($"href=\"/EvcilHayvanlar/Details/{id}\"",main);
        Assert.DoesNotContain("<table",main);Assert.DoesNotContain("role=\"search\"",main);
        Assert.DoesNotContain("name=\"arama\"",main);Assert.DoesNotContain("sahip listeleniyor",main);
        Assert.DoesNotContain("Sahip profili oluştur",main);Assert.DoesNotContain("Profili sil",main);
        Assert.Contains("container form-container",main);Assert.Contains("d-flex gap-3 flex-wrap",main);
        await using var db=host.Database();Assert.Equal(3,await db.HayvanSahipleri.CountAsync(Ct));Assert.Equal(5,await db.EvcilHayvanlar.CountAsync(Ct));
    }

    [Fact]
    public async Task MemberWithoutAProfileGetsAnHonestCreateAction()
    {
        using var client=host.NewClient();using var login=await IdentityTestHost.LoginAsync(client,orphan,Ct);
        var main=await MainContent(client,"/HayvanSahipleri?arama=Deniz");
        Assert.Contains("Henüz bir sahip profiliniz yok",main);Assert.Contains("Sahip profili oluştur",main);
        Assert.Contains("href=\"/HayvanSahipleri/Create\"",main);Assert.DoesNotContain("<table",main);
        Assert.DoesNotContain("Deniz Örnek",main);Assert.DoesNotContain("Ece Kurgusal",main);
        Assert.DoesNotContain("Profili düzenle",main);
    }

    [Fact]
    public async Task AdminRetainsTheExistingSearchTableAndCrudActions()
    {
        using var client=host.NewClient();using var login=await IdentityTestHost.LoginAsync(client,admin,Ct);
        var main=await MainContent(client,"/HayvanSahipleri");
        Assert.Contains("<h1>Hayvan sahipleri</h1>",main);Assert.Contains("name=\"arama\"",main);
        Assert.Contains("<table",main);Assert.Contains("Yeni sahip ekle",main);
        Assert.Contains("Deniz Örnek",main);Assert.Contains("Ece Kurgusal",main);
        foreach(var action in new[]{"Details","Edit","Delete"}) Assert.Contains($"href=\"/HayvanSahipleri/{action}/{ownerA}\"",main);
        var filtered=await MainContent(client,"/HayvanSahipleri?arama=Deniz");
        Assert.Contains("Deniz Örnek",filtered);Assert.DoesNotContain("Ece Kurgusal",filtered);
    }

    [Theory]
    [InlineData("Details")]
    [InlineData("Edit")]
    [InlineData("Delete")]
    public async Task OtherMembersProfileIdsStayForbidden(string action)
    {
        using var client=host.NewClient();using var login=await IdentityTestHost.LoginAsync(client,first,Ct);
        using var denied=await client.GetAsync($"/HayvanSahipleri/{action}/{ownerB}",Ct);
        Assert.Equal(HttpStatusCode.NotFound,denied.StatusCode);
        Assert.DoesNotContain("Ece",await denied.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task HidingPopulatedProfileDeleteDoesNotReplaceTheServerSideRule()
    {
        using var client=host.NewClient();using var login=await IdentityTestHost.LoginAsync(client,first,Ct);
        using var missing=await client.PostAsync($"/HayvanSahipleri/Delete/{ownerA}",new FormUrlEncodedContent([]),Ct);
        Assert.Equal(HttpStatusCode.BadRequest,missing.StatusCode);
        using var blocked=await IdentityTestHost.FormPostAsync(client,$"/HayvanSahipleri/Delete/{ownerA}",[],Ct);
        Assert.Equal(HttpStatusCode.OK,blocked.StatusCode);
        Assert.Contains("silinemez",WebUtility.HtmlDecode(await blocked.Content.ReadAsStringAsync(Ct)));
        using var foreign=await IdentityTestHost.FormPostAsync(client,$"/HayvanSahipleri/Delete/{ownerB}",[],Ct,$"/HayvanSahipleri/Delete/{ownerA}");
        Assert.Equal(HttpStatusCode.NotFound,foreign.StatusCode);
        await using var db=host.Database();Assert.Equal(3,await db.HayvanSahipleri.CountAsync(Ct));Assert.Equal(5,await db.EvcilHayvanlar.CountAsync(Ct));
    }

    [Fact]
    public async Task PetlessProfileRetainsItsExistingExplicitDeleteConfirmationAndRule()
    {
        using var client=host.NewClient();using var login=await IdentityTestHost.LoginAsync(client,empty,Ct);
        var main=await MainContent(client,"/HayvanSahipleri");
        Assert.Contains("Henüz kayıtlı bir evcil hayvanınız yok",main);
        Assert.Contains("Profili sil",main);Assert.Contains($"href=\"/HayvanSahipleri/Delete/{ownerEmpty}\"",main);
        Assert.DoesNotContain("Sahip profili oluştur",main);
        using var deleted=await IdentityTestHost.FormPostAsync(client,$"/HayvanSahipleri/Delete/{ownerEmpty}",[],Ct);
        Assert.Equal(HttpStatusCode.Redirect,deleted.StatusCode);
        await using var db=host.Database();Assert.Null(await db.HayvanSahipleri.FindAsync([ownerEmpty],Ct));
        Assert.Contains("Sahip profili oluştur",await MainContent(client,"/HayvanSahipleri"));
    }

    private static async Task<string> MainContent(HttpClient client,string path)
    {
        using var response=await client.GetAsync(path,Ct);Assert.Equal(HttpStatusCode.OK,response.StatusCode);
        var html=await response.Content.ReadAsStringAsync(Ct);
        return WebUtility.HtmlDecode(Regex.Match(html,"<main\\b[^>]*>(.*?)</main>",RegexOptions.Singleline).Groups[1].Value);
    }
}

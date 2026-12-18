using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Vetsystem.Security;
using Xunit;

namespace Vetsystem.Tests;

// Gerçek TCP/Kestrel + gerçek Identity cookie/CSRF; her vaka ayrı geçici SQLite kullanır.
public class LiveCrudHttpTests : IAsyncLifetime
{
    private IdentityTestHost host = null!;
    private HttpClient client = null!;
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static Dictionary<string,string> Fields(params (string Key,string Value)[] values) => values.ToDictionary(v=>v.Key,v=>v.Value);
    public async ValueTask InitializeAsync()
    {
        host = new IdentityTestHost("Development");
        host.UseKestrel(0);
        await host.InitializeDatabaseAsync(Ct);
        host.StartServer();
        var server = host.Services.GetRequiredService<IServer>();
        var address = server.Features.Get<IServerAddressesFeature>()!.Addresses.Single();
        Assert.DoesNotContain(":5080", address); Assert.DoesNotContain(":5086", address);
        client = new HttpClient(new HttpClientHandler { AllowAutoRedirect=false, UseProxy=false }) { BaseAddress=new Uri(address) };
        var admin = await host.CreateAccountAsync(Roller.Admin,Ct);
        using var login=await IdentityTestHost.LoginAsync(client,admin,Ct);
        Assert.Equal(HttpStatusCode.Redirect,login.StatusCode);
    }
    public async ValueTask DisposeAsync() { client.Dispose(); await host.DisposeAsync(); }
    private async Task Post(string path, Dictionary<string,string> fields)
    {
        using var response=await IdentityTestHost.FormPostAsync(client,path,fields,Ct);
        Assert.Equal(HttpStatusCode.Redirect,response.StatusCode);
    }
    private async Task<string> Html(string path) => WebUtility.HtmlDecode(await client.GetStringAsync(path,Ct));
    private async Task<long> Scalar(string sql)
    {
        await using var db=host.Database(); await db.Database.OpenConnectionAsync(Ct);
        using var cmd=db.Database.GetDbConnection().CreateCommand();cmd.CommandText=sql;
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(Ct),CultureInfo.InvariantCulture);
    }
    private async Task<int> Clinic()
    {
        await Post("/KlinikYonetimi/Edit",Fields(("Ad","Akış Kliniği"),("Telefon","05000000000"),("Adres","Kurgusal adres"),("Aktif","true")));
        return (int)await Scalar("select Id from Klinikler");
    }
    private async Task<int> Owner()
    {
        await Post("/HayvanSahipleri/Create",Fields(("Ad","Akış sahibi"),("Soyad","Deneme"),("Telefon","05000000000")));
        return (int)await Scalar("select max(Id) from HayvanSahipleri");
    }
    private async Task<int> Pet()
    {
        var owner=await Owner();
        await Post("/EvcilHayvanlar/Create",Fields(("Ad","Akış hayvanı"),("Tur","Kedi"),("Kilo","4"),("HayvanSahibiId",owner.ToString())));
        return (int)await Scalar("select max(Id) from EvcilHayvanlar");
    }
    private static Dictionary<string,string> Input(string kind,int clinic,int owner,string name) => kind switch
    {
        "HayvanSahipleri"=>Fields(("Ad",name),("Soyad","Deneme"),("Telefon","05000000000")),
        "EvcilHayvanlar"=>Fields(("Ad",name),("Tur","Kedi"),("Kilo","4"),("HayvanSahibiId",owner.ToString())),
        "Hizmetler"=>Fields(("Ad",name),("KlinikId",clinic.ToString()),("SureDakika","30"),("Ucret","900"),("Aktif","true")),
        "Veterinerler"=>Fields(("Ad",name),("Soyad","Deneme"),("Telefon","05000000000"),("KlinikId",clinic.ToString()),("Aktif","true")),
        _=>Fields(("Ad",name),("Aciklama","Kurgusal açıklama"))
    };

    [Theory]
    [InlineData("HayvanSahipleri")]
    [InlineData("EvcilHayvanlar")]
    [InlineData("Hizmetler")]
    [InlineData("Veterinerler")]
    [InlineData("Uzmanliklar")]
    public async Task CreateReadEditAndConfirmedDeleteUseRealKestrelAndPersistEachChange(string kind)
    {
        var clinic=await Clinic();var owner=kind=="EvcilHayvanlar"?await Owner():0;
        var input=Input(kind,clinic,owner,"Akış kaydı");
        await Post($"/{kind}/Create",input);
        var id=await Scalar($"select Id from {kind} where Ad='Akış kaydı'");
        Assert.True(id>0);Assert.Contains("Akış kaydı",await Html($"/{kind}/Details/{id}"));
        input["Ad"]="Güncel akış kaydı";await Post($"/{kind}/Edit/{id}",input);
        Assert.Equal(1,await Scalar($"select count(*) from {kind} where Id={id} and Ad='Güncel akış kaydı'"));
        Assert.Contains("Güncel akış kaydı",await Html($"/{kind}/Delete/{id}"));
        Assert.Equal(1,await Scalar($"select count(*) from {kind} where Id={id}"));
        await Post($"/{kind}/Delete/{id}",Fields());
        Assert.Equal(0,await Scalar($"select count(*) from {kind} where Id={id}"));
    }

    [Fact]
    public async Task ClinicFirstSaveEditAndReadRetainOneClinicAndHaveNoPhysicalDeleteEndpoint()
    {
        var id=await Clinic();Assert.Contains("Akış Kliniği",await Html("/KlinikYonetimi"));
        await Post("/KlinikYonetimi/Edit",Fields(("Ad","Güncel klinik"),("Telefon","05000000000"),("Adres","Kurgusal yeni adres"),("Aktif","true")));
        Assert.Equal(1,await Scalar("select count(*) from Klinikler"));
        Assert.Equal(id,await Scalar("select Id from Klinikler where Ad='Güncel klinik'"));
        using var absent=await client.GetAsync($"/KlinikYonetimi/Delete/{id}",Ct);
        Assert.Equal(HttpStatusCode.NotFound,absent.StatusCode);
        Assert.Equal(7,await Scalar("select count(*) from KlinikCalismaSaatleri"));
    }

    private async Task<(int Clinic,int Vet,int Service)> BookingSetup()
    {
        var clinic=await Clinic();var hours=Fields();
        for(var i=0;i<7;i++) {hours[$"Gunler[{i}].Gun"]=i.ToString();hours[$"Gunler[{i}].Kapali"]="false";hours[$"Gunler[{i}].AcilisSaati"]="09:00";hours[$"Gunler[{i}].KapanisSaati"]="18:00";}
        await Post($"/KlinikYonetimi/CalismaSaatleri/{clinic}",hours);
        Assert.Equal(7,await Scalar("select count(*) from KlinikCalismaSaatleri where Kapali=0"));
        await Post("/Hizmetler/Create",Input("Hizmetler",clinic,0,"Muayene"));var service=(int)await Scalar("select Id from Hizmetler");
        await Post("/Veterinerler/Create",Input("Veterinerler",clinic,0,"Hekim"));var vet=(int)await Scalar("select Id from Veterinerler");
        await Post($"/Veterinerler/Atamalar/{vet}",Fields(("HizmetIdleri",service.ToString())));
        Assert.Equal(1,await Scalar("select count(*) from VeterinerHizmetleri"));
        return(clinic,vet,service);
    }

    [Fact]
    public async Task AssignmentsAndAvailabilityCreateEditDeletePersistWithoutDuplicatePlans()
    {
        var ids=await BookingSetup();
        await Post("/Uzmanliklar/Create",Fields(("Ad","Genel hekimlik")));
        var specialty=await Scalar("select Id from Uzmanliklar");
        await Post($"/Veterinerler/Atamalar/{ids.Vet}",Fields(("HizmetIdleri",ids.Service.ToString()),("UzmanlikIdleri",specialty.ToString())));
        Assert.Equal(1,await Scalar("select count(*) from VeterinerUzmanliklari"));
        await Post($"/Musaitlikler/Create/{ids.Vet}",Fields(("Gun","1"),("BaslangicSaati","09:00"),("BitisSaati","11:00")));
        var id=await Scalar("select Id from VeterinerMusaitlikleri");
        await Post($"/Musaitlikler/Edit/{id}",Fields(("Gun","1"),("BaslangicSaati","10:00"),("BitisSaati","12:00")));
        Assert.Equal(1,await Scalar("select count(*) from VeterinerMusaitlikleri where BaslangicSaati='10:00:00'"));
        await Post($"/Musaitlikler/Delete/{id}",Fields());Assert.Equal(0,await Scalar("select count(*) from VeterinerMusaitlikleri"));
        await Post($"/Veterinerler/Atamalar/{ids.Vet}",Fields());
        Assert.Equal(0,await Scalar("select count(*) from VeterinerUzmanliklari"));Assert.Equal(0,await Scalar("select count(*) from VeterinerHizmetleri"));
    }

    [Theory]
    [InlineData("AsiKayitlari")]
    [InlineData("MuayeneKayitlari")]
    public async Task HealthHistoryCrudAndPatientFileUseRealHttpAndTheSamePatient(string kind)
    {
        var ids=await BookingSetup();var pet=await Pet();
        await Post("/KlinikHastalar/Create",Fields(("EvcilHayvanId",pet.ToString()),("KlinikId",ids.Clinic.ToString())));
        Assert.Equal(1,await Scalar("select count(*) from KlinikHastaKayitlari"));
        var input=Fields(("EvcilHayvanId",pet.ToString()),("KlinikId",ids.Clinic.ToString()));
        if(kind=="AsiKayitlari") {input["AsiAdi"]="Kurgusal aşı";input["UygulamaTarihi"]="2026-01-01";}
        else {input["VeterinerId"]=ids.Vet.ToString();input["Sikayet"]="Kurgusal kontrol";input["MuayeneTarihi"]="2026-01-01";}
        await Post($"/{kind}/Create",input);var id=await Scalar($"select Id from {kind}");
        Assert.Contains("Kurgusal",await Html($"/{kind}/Details/{id}"));
        input[kind=="AsiKayitlari"?"AsiAdi":"Sikayet"]="Güncel kurgusal kayıt";
        await Post($"/{kind}/Edit/{id}",input);
        Assert.Equal(1,await Scalar($"select count(*) from {kind} where Id={id} and EvcilHayvanId={pet}"));
        Assert.Contains("Güncel kurgusal kayıt",await Html($"/{kind}/Details/{id}"));
        await Post($"/{kind}/Delete/{id}",Fields());Assert.Equal(0,await Scalar($"select count(*) from {kind}"));
        await Post($"/KlinikHastalar/Delete/{pet}?klinikId={ids.Clinic}",Fields());
        Assert.Equal(0,await Scalar("select count(*) from KlinikHastaKayitlari"));
        Assert.Equal(1,await Scalar($"select count(*) from EvcilHayvanlar where Id={pet}"));
    }

    [Fact]
    public async Task NativeBookingApiConflictEditApproveCancelRejectDeletePersistThroughRealHttp()
    {
        var ids=await BookingSetup();var pet=await Pet();
        await Post("/KlinikHastalar/Create",Fields(("EvcilHayvanId",pet.ToString()),("KlinikId",ids.Clinic.ToString())));
        var today=DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow,TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul")).DateTime);var date=today.AddDays(2);
        await Post($"/Musaitlikler/Create/{ids.Vet}",Fields(("Gun",((int)date.DayOfWeek).ToString()),("BaslangicSaati","09:00"),("BitisSaati","14:00")));
        var get=$"/Randevular/Create?evcilHayvanId={pet}&hizmetId={ids.Service}&veterinerId={ids.Vet}&randevuTarihi={date:yyyy-MM-dd}";
        var html=await Html(get);Assert.Contains("value=\"09:00\"",html);Assert.Contains("randevu-talep-formu",html);
        using var available=JsonDocument.Parse(await client.GetStringAsync($"/api/v1/randevular/uygun-saatler?evcilHayvanId={pet}&hizmetId={ids.Service}&veterinerId={ids.Vet}&tarih={date:yyyy-MM-dd}",Ct));
        Assert.Contains(available.RootElement.GetProperty("baslangicSaatleri").EnumerateArray(),x=>x.GetString()=="09:00:00");
        var input=Fields(("EvcilHayvanId",pet.ToString()),("HizmetId",ids.Service.ToString()),("VeterinerId",ids.Vet.ToString()),("RandevuTarihi",date.ToString("yyyy-MM-dd")),("BaslangicSaati","10:00"));
        await Post("/Randevular/Create",input);var id=await Scalar("select Id from Randevular");
        Assert.Equal(1,await Scalar("select count(*) from Randevular where Durum=0 and BitisSaati='10:30:00'"));
        input["BaslangicSaati"]="10:15";
        using(var conflict=await IdentityTestHost.FormPostAsync(client,"/Randevular/Create",input,Ct)) Assert.Equal(HttpStatusCode.OK,conflict.StatusCode);
        Assert.Equal(1,await Scalar("select count(*) from Randevular"));
        html=await Html($"/Randevular/Edit/{id}");input["KayitSurumu"]=Regex.Match(html,"name=\"KayitSurumu\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        Assert.NotEmpty(input["KayitSurumu"]);input["BaslangicSaati"]="11:00";await Post($"/Randevular/Edit/{id}",input);
        Assert.Equal(1,await Scalar("select count(*) from Randevular where BaslangicSaati='11:00:00' and BitisSaati='11:30:00'"));
        await Post($"/Randevular/Onayla/{id}",Fields());Assert.Equal(1,await Scalar("select count(*) from Randevular where Durum=1"));
        await Post($"/Randevular/IptalEt/{id}",Fields());Assert.Equal(1,await Scalar("select count(*) from Randevular where Durum=3"));
        html=await Html($"/Randevular/Delete/{id}");await Post($"/Randevular/Delete/{id}",Fields(("KayitSurumu",Regex.Match(html,"name=\"KayitSurumu\"[^>]*value=\"([^\"]+)\"").Groups[1].Value)));
        Assert.Equal(0,await Scalar("select count(*) from Randevular"));
        input.Remove("KayitSurumu");input["BaslangicSaati"]="12:00";await Post("/Randevular/Create",input);id=await Scalar("select Id from Randevular");
        await Post($"/Randevular/Reddet/{id}",Fields());Assert.Equal(1,await Scalar("select count(*) from Randevular where Durum=2"));
    }
}

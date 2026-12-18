using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Models.Entities;
using Vetsystem.Security;
using Xunit;

namespace Vetsystem.Tests;

// Gerçek Razor/Identity/SQLite; 2030 Türkiye gece yarısı sabit saatiyle sınır testi.
public class ExpiredPendingAppointmentHttpTests : IAsyncLifetime
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private readonly FrozenClock clock = new();
    private IdentityTestHost host = null!;
    private TestAccount admin = null!, vet = null!, member = null!, outsider = null!;
    private int id;
    private const string StaffMessage = "Randevu saati geçti. Bu talebin planlanan zamanı geçmiş olduğu için artık onaylanamaz.";
    private const string MemberMessage = "Randevu saatiniz geçti ancak talebiniz henüz onaylanmadı. Yeni bir randevu oluşturabilirsiniz.";

    public async ValueTask InitializeAsync()
    {
        host = new IdentityTestHost(timeProvider: clock);
        await host.InitializeDatabaseAsync(Ct);
        admin = await host.CreateAccountAsync(Roller.Admin, Ct);
        vet = await host.CreateAccountAsync(Roller.Veteriner, Ct);
        member = await host.CreateAccountAsync(Roller.Uye, Ct);
        outsider = await host.CreateAccountAsync(Roller.Uye, Ct);
        await using var db = host.Database();
        var clinic = new Klinik { Ad="Zaman sınırı kliniği", Telefon="05000000000", Adres="Kurgusal adres" };
        var owner = new HayvanSahibi { Ad="Sahip", Soyad="Örnek", Telefon="05000000000", ApplicationUserId=member.Id };
        var pet = new EvcilHayvan { Ad="Gece", Tur="Kedi", Kilo=4, HayvanSahibi=owner };
        var doctor = new Veteriner { Ad="Hekim", Soyad="Örnek", Telefon="05000000000", Klinik=clinic, ApplicationUserId=vet.Id, Aktif=true };
        var service = new Hizmet { Ad="Kontrol", Klinik=clinic, Aktif=true, SureDakika=30, Ucret=100m };
        db.AddRange(pet,doctor,service);
        await db.SaveChangesAsync(Ct);
        db.KlinikHastaKayitlari.Add(new KlinikHastaKaydi { EvcilHayvanId=pet.Id, KlinikId=clinic.Id, OlusturanKullaniciId=admin.Id, OlusturulmaZamani=clock.GetUtcNow().AddDays(-1) });
        await db.SaveChangesAsync(Ct);
        var row = new Randevu {
            KlinikId=clinic.Id, EvcilHayvanId=pet.Id, VeterinerId=doctor.Id, HizmetId=service.Id,
            RandevuTarihi=new DateOnly(2030,1,15), BaslangicSaati=new TimeOnly(0,0), BitisSaati=new TimeOnly(0,30),
            HizmetSuresiDakika=30, HizmetUcreti=100m, Durum=RandevuDurumu.OnayBekliyor,
            OlusturanKullaniciId=member.Id, OlusturulmaZamani=clock.GetUtcNow().AddDays(-1), Aciklama="Planlı kontrol"
        };
        db.Randevular.Add(row);await db.SaveChangesAsync(Ct);id=row.Id;
    }

    public async ValueTask DisposeAsync() => await host.DisposeAsync();

    [Theory]
    [InlineData("admin", -1, false)]
    [InlineData("admin", 0, true)]
    [InlineData("admin", 1, true)]
    [InlineData("vet", -1, false)]
    [InlineData("vet", 0, true)]
    [InlineData("vet", 1, true)]
    [InlineData("member", -1, false)]
    [InlineData("member", 0, true)]
    [InlineData("member", 1, true)]
    public async Task PendingMessagesAndActionsMatchIstanbulStartBoundaryWithoutChangingTheRecord(
        string role, int secondsFromStart, bool expired)
    {
        clock.Now = FrozenClock.Start.AddSeconds(secondsFromStart);
        var before = await Snapshot();
        using var client=host.NewClient();
        using var login=await IdentityTestHost.LoginAsync(client,Account(role),Ct);
        Assert.Equal(HttpStatusCode.Redirect,login.StatusCode);
        var details=WebUtility.HtmlDecode(await client.GetStringAsync($"/Randevular/Details/{id}",Ct));
        var list=WebUtility.HtmlDecode(await client.GetStringAsync("/Randevular",Ct));
        Assert.Contains("Onay bekliyor",details);
        Assert.Equal(expired,list.Contains("Zamanı geçti",StringComparison.Ordinal));
        Assert.Equal(expired,list.Contains("henüz sonuçlandırılmadığı",StringComparison.Ordinal));
        Assert.Equal(expired && role!="member",details.Contains(StaffMessage,StringComparison.Ordinal));
        Assert.Equal(expired && role=="member",details.Contains(MemberMessage,StringComparison.Ordinal));
        Assert.Equal(role!="member" && !expired,details.Contains($"href=\"/Randevular/Onayla/{id}\"",StringComparison.Ordinal));
        Assert.Equal(role!="member",details.Contains($"href=\"/Randevular/Reddet/{id}\"",StringComparison.Ordinal));
        if(expired && role=="member") Assert.Contains("Yeni randevu oluştur",details);
        Assert.Equal(before,await Snapshot());
    }

    [Theory]
    [InlineData(RandevuDurumu.Onaylandi)]
    [InlineData(RandevuDurumu.Reddedildi)]
    [InlineData(RandevuDurumu.IptalEdildi)]
    [InlineData(RandevuDurumu.Tamamlandi)]
    public async Task OtherStatesNeverShowAnUnapprovedTimeWarning(RandevuDurumu state)
    {
        clock.Now=FrozenClock.Start.AddDays(1);
        await using(var db=host.Database()) {
            var row=await db.Randevular.SingleAsync(Ct);
            if(state==RandevuDurumu.Tamamlandi) {row.Durum=RandevuDurumu.Onaylandi;await db.SaveChangesAsync(Ct);}
            row.Durum=state;await db.SaveChangesAsync(Ct);
        }
        var before=await Snapshot();using var client=host.NewClient();
        using var login=await IdentityTestHost.LoginAsync(client,admin,Ct);
        var details=WebUtility.HtmlDecode(await client.GetStringAsync($"/Randevular/Details/{id}",Ct));
        var list=WebUtility.HtmlDecode(await client.GetStringAsync("/Randevular",Ct));
        Assert.DoesNotContain(StaffMessage,details);Assert.DoesNotContain(MemberMessage,details);
        Assert.DoesNotContain("Zamanı geçti",list);Assert.Equal(before,await Snapshot());
    }

    [Fact]
    public async Task AnExpiredBookingStillCannotBeReadByAnotherMember()
    {
        clock.Now=FrozenClock.Start.AddDays(1);using var client=host.NewClient();
        using var login=await IdentityTestHost.LoginAsync(client,outsider,Ct);
        using var details=await client.GetAsync($"/Randevular/Details/{id}",Ct);
        Assert.Equal(HttpStatusCode.NotFound,details.StatusCode);
        var list=await client.GetStringAsync("/Randevular",Ct);
        Assert.DoesNotContain($"href=\"/Randevular/Details/{id}\"",list);
        Assert.DoesNotContain("Zamanı geçti",WebUtility.HtmlDecode(list));
    }

    [Theory]
    [InlineData("admin")]
    [InlineData("vet")]
    public async Task ExpiredApprovalStaysForbiddenButAuthorizedRejectionStillWorks(string role)
    {
        clock.Now=FrozenClock.Start.AddSeconds(1);using var client=host.NewClient();
        using var login=await IdentityTestHost.LoginAsync(client,Account(role),Ct);
        var before=await Snapshot();
        using var approve=await IdentityTestHost.FormPostAsync(client,$"/Randevular/Onayla/{id}",[],Ct,"/Hesap/Profil");
        Assert.Equal(HttpStatusCode.Redirect,approve.StatusCode);
        Assert.Contains("/Hesap/ErisimEngellendi",approve.Headers.Location!.OriginalString);
        Assert.Equal(before,await Snapshot());
        using var missingCsrf=await client.PostAsync($"/Randevular/Reddet/{id}",new FormUrlEncodedContent([]),Ct);
        Assert.Equal(HttpStatusCode.BadRequest,missingCsrf.StatusCode);
        Assert.Equal(before,await Snapshot());
        using var reject=await IdentityTestHost.FormPostAsync(client,$"/Randevular/Reddet/{id}",[],Ct);
        Assert.Equal(HttpStatusCode.Redirect,reject.StatusCode);
        await using var db=host.Database();
        Assert.Equal(RandevuDurumu.Reddedildi,(await db.Randevular.SingleAsync(Ct)).Durum);
    }

    private TestAccount Account(string role)=>role=="admin"?admin:role=="vet"?vet:member;
    private async Task<string> Snapshot() {
        await using var db=host.Database();
        return JsonSerializer.Serialize(await db.Randevular.AsNoTracking().SingleAsync(Ct));
    }
    private sealed class FrozenClock : TimeProvider {
        // Türkiye 15 Ocak 00:00 = UTC 14 Ocak 21:00; sunucunun yerel saatinden bağımsız.
        internal static readonly DateTimeOffset Start=new(2030,1,14,21,0,0,TimeSpan.Zero);
        public DateTimeOffset Now { get; set; }=Start;
        public override DateTimeOffset GetUtcNow()=>Now;
    }
}

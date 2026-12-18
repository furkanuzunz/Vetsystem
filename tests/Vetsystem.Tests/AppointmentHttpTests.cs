using System.Net;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Models.Entities;
using Vetsystem.Security;
using Xunit;

namespace Vetsystem.Tests;

// Gerçek Identity cookie ve antiforgery kullanılır; sahte authentication yoktur.
public class AppointmentHttpTests : IAsyncLifetime
{
    private AppointmentHttpData data = null!;
    private HttpClient client = null!;
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    public async ValueTask InitializeAsync()
    { data = await AppointmentHttpData.CreateAsync("Production", Ct); client = data.Host.NewClient(); }
    public async ValueTask DisposeAsync()
    { client.Dispose(); await data.DisposeAsync(); }

    [Theory]
    [InlineData("index")]
    [InlineData("create")]
    [InlineData("details")]
    [InlineData("approve")]
    [InlineData("cancel")]
    [InlineData("examination")]
    public async Task AnonymousUsersMustLoginBeforeAppointmentReadsOrForms(string kind)
    {
        var path = kind switch
        {
            "index" => "/Randevular", "create" => "/Randevular/Create",
            "details" => $"/Randevular/Details/{data.Own}",
            "approve" => $"/Randevular/Onayla/{data.Own}",
            "cancel" => $"/Randevular/IptalEt/{data.Own}",
            _ => $"/MuayeneKayitlari/RandevudanEkle/{data.Completed}"
        };
        using var response = await client.GetAsync(path, Ct);
        IdentityHttpTests.AssertLoginRedirect(response);
    }

    [Theory]
    [InlineData("member")]
    [InlineData("vet")]
    public async Task AppointmentListsRespectOwnerOrAssignedVetRatherThanWholeClinic(string role)
    {
        await Login(role == "member" ? data.Health.MemberA : data.Health.VetAccountA);
        var html = await Html("/Randevular");
        Assert.Contains($"href=\"/Randevular/Details/{data.Own}\"", html);
        Assert.Contains($"href=\"/Randevular/Details/{data.PastApproved}\"", html);
        Assert.Contains($"href=\"/Randevular/Details/{data.Completed}\"", html);
        Assert.DoesNotContain($"href=\"/Randevular/Details/{data.Peer}\"", html);
        Assert.DoesNotContain($"href=\"/Randevular/Details/{data.Foreign}\"", html);
        Assert.DoesNotContain("PasswordHash", html);
        var details = await Html($"/Randevular/Details/{data.Own}");
        Assert.Contains("HttpAppointmentOwnOnly", details);
        if (role == "member")
        { Assert.DoesNotContain($"/Randevular/Onayla/{data.Own}", details); Assert.Contains($"/Randevular/IptalEt/{data.Own}", details); }
    }

    [Theory]
    [InlineData("member", false)]
    [InlineData("member", true)]
    [InlineData("vet", false)]
    [InlineData("vet", true)]
    public async Task ChangingAnAppointmentUrlCannotReadAnotherOwnerOrVetsBooking(string role, bool foreignClinic)
    {
        await Login(role == "member" ? data.Health.MemberA : data.Health.VetAccountA);
        using var response = await client.GetAsync($"/Randevular/Details/{(foreignClinic ? data.Foreign : data.Peer)}", Ct);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain("HttpAppointmentForeignOnly", await response.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task CreateFormUsesEligibleSelectionsAndOnlyActualFreeHours()
    {
        await Login(data.Health.MemberA);
        var html = await Html(data.PreparedCreate);
        Assert.Contains("HttpPetAOnly", html); Assert.DoesNotContain("HttpPetBOnly", html);
        Assert.Contains("HttpAppointmentServiceAOnly", html);
        Assert.DoesNotContain("HttpAppointmentServiceBOnly", html);
        Assert.Contains("value=\"09:00\"", html);
        Assert.Contains("value=\"12:00\"", html);
        Assert.DoesNotContain("value=\"11:00\"", html);
        Assert.DoesNotContain("value=\"10:30\"", html);
        Assert.Contains("name=\"__RequestVerificationToken\"", html);
        Assert.Contains("name=\"BaslangicSaati\"", html);
    }

    [Fact]
    public async Task MemberCreationIgnoresForgedServerFieldsAndSavesTrustedSnapshot()
    {
        await Login(data.Health.MemberA);
        var form = data.Form();
        form["KlinikId"] = data.Health.ClinicB.ToString(); form["Id"] = data.Foreign.ToString();
        form["OlusturanKullaniciId"] = data.Health.MemberB.Id;
        form["OlusturulmaZamani"] = "2000-01-01T00:00:00Z";
        form["HizmetUcreti"] = "0.01"; form["HizmetSuresiDakika"] = "1";
        form["BitisSaati"] = "09:01"; form["Durum"] = "4";
        form["OnayRedKullaniciId"] = data.Health.Admin.Id;
        form["Secenekler.Hayvanlar[0].Id"] = data.Health.PetB.ToString();
        form["Musaitlik.BaslangicSaatleri[0]"] = "23:00";
        using var response = await IdentityTestHost.FormPostAsync(client, "/Randevular/Create", form, Ct, data.PreparedCreate);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var id = IdFrom(response);
        await using var db = data.Host.Database();
        var row = await db.Randevular.SingleAsync(x => x.Id == id, Ct);
        Assert.Equal(data.Health.PetA, row.EvcilHayvanId); Assert.Equal(data.Health.ClinicA, row.KlinikId);
        Assert.Equal(data.Health.VetA, row.VeterinerId); Assert.Equal(data.Health.MemberA.Id, row.OlusturanKullaniciId);
        Assert.Equal(123.45m, row.HizmetUcreti); Assert.Equal(60, row.HizmetSuresiDakika);
        Assert.Equal(new TimeOnly(10, 0), row.BitisSaati); Assert.Equal(RandevuDurumu.OnayBekliyor, row.Durum);
        Assert.True(row.OlusturulmaZamani.Year > 2000); Assert.Null(row.OnayRedKullaniciId);
        Assert.Equal(RandevuDurumu.OnayBekliyor, (await db.Randevular.SingleAsync(x => x.Id == data.Foreign, Ct)).Durum);
        Assert.Contains("HttpAppointmentCreatedOnly", await Html($"/Randevular/Details/{id}"));
    }

    [Theory]
    [InlineData("other-pet")]
    [InlineData("foreign-service")]
    [InlineData("unknown-vet")]
    public async Task MemberForgingBookingSelectionIdsCannotCreateForAnotherClinicOrOwner(string kind)
    {
        await Login(data.Health.MemberA); var form = data.Form();
        if (kind == "other-pet") form["EvcilHayvanId"] = data.Health.PeerPet.ToString();
        else if (kind == "foreign-service") form["HizmetId"] = data.ForeignServiceId.ToString();
        else form["VeterinerId"] = int.MaxValue.ToString();
        using var response = await IdentityTestHost.FormPostAsync(client, "/Randevular/Create", form, Ct, data.PreparedCreate);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode); await AssertOriginal();
    }

    [Fact]
    public async Task VetCannotCreateABookingAssignedToAPeer()
    {
        await Login(data.Health.VetAccountA); var form = data.Form();
        form["VeterinerId"] = data.Health.VetPeer.ToString();
        using var response = await IdentityTestHost.FormPostAsync(client, "/Randevular/Create", form, Ct, "/Hesap/Profil");
        AssertDenied(response); await AssertOriginal();
    }

    [Theory]
    [InlineData("past-date")]
    [InlineData("invalid-time")]
    [InlineData("missing-date")]
    [InlineData("missing-time")]
    [InlineData("description-long")]
    public async Task InvalidBookingFormsShowValidationAndDoNotPersist(string kind)
    {
        await Login(data.Health.MemberA); var form = data.Form();
        if (kind == "past-date") form["RandevuTarihi"] = data.Health.Today.AddDays(-1).ToString("yyyy-MM-dd");
        else if (kind == "invalid-time") form["BaslangicSaati"] = "17:30";
        else if (kind == "missing-date") form["RandevuTarihi"] = "";
        else if (kind == "missing-time") form["BaslangicSaati"] = "";
        else form["Aciklama"] = new string('x', 2001);
        using var response = await IdentityTestHost.FormPostAsync(client, "/Randevular/Create", form, Ct, data.PreparedCreate);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync(Ct));
        Assert.Contains("text-danger", html); Assert.Contains("HttpPetAOnly", html);
        await AssertOriginal();
    }

    [Fact]
    public async Task AStaleChoiceIsRecheckedWhenTheFormIsPosted()
    {
        await Login(data.Health.MemberA);
        Assert.Contains("value=\"09:00\"", await Html(data.PreparedCreate));
        using var first = await IdentityTestHost.FormPostAsync(client, "/Randevular/Create", data.Form(), Ct, data.PreparedCreate);
        Assert.Equal(HttpStatusCode.Redirect, first.StatusCode);
        using var stale = await IdentityTestHost.FormPostAsync(client, "/Randevular/Create", data.Form(), Ct, data.PreparedCreate);
        Assert.Equal(HttpStatusCode.OK, stale.StatusCode);
        await using var db = data.Host.Database();
        Assert.Single(await db.Randevular.Where(x => x.RandevuTarihi == data.Date && x.VeterinerId == data.Health.VetA && x.BaslangicSaati == new TimeOnly(9, 0)).ToListAsync(Ct));
    }

    [Fact]
    public async Task AnUnavailableDayShowsAnExplanationAndNoBookableHours()
    {
        await Login(data.Health.MemberA);
        await using (var db = data.Host.Database())
        {
            db.VeterinerMusaitlikleri.RemoveRange(await db.VeterinerMusaitlikleri.Where(x => x.VeterinerId == data.Health.VetA && x.Gun == data.Date.DayOfWeek).ToListAsync(Ct));
            await db.SaveChangesAsync(Ct);
        }
        var html = await Html(data.PreparedCreate);
        Assert.Contains("role=\"status\"", html); Assert.DoesNotContain("value=\"09:00\"", html);
        // API aynı formu sonradan doldurabilir; boş durumda kayıt formu gizli ve kapalıdır.
        Assert.Matches("id=\"randevu-talep-formu\"[^>]*hidden", html);
        Assert.Matches("<button[^>]*disabled[^>]*>Randevu talebi oluştur</button>", html);
    }

    [Theory]
    [InlineData("Onayla")]
    [InlineData("Reddet")]
    [InlineData("Tamamla")]
    public async Task MemberCannotApproveRejectOrCompleteEvenWithAValidCsrfToken(string action)
    {
        await Login(data.Health.MemberA);
        using var response = await IdentityTestHost.FormPostAsync(client,
            $"/Randevular/{action}/{data.Own}", new Dictionary<string, string>(), Ct, "/Hesap/Profil");
        AssertDenied(response); await AssertOriginal();
    }

    [Theory]
    [InlineData("Onayla", false)]
    [InlineData("Reddet", false)]
    [InlineData("IptalEt", false)]
    [InlineData("Tamamla", false)]
    [InlineData("Onayla", true)]
    [InlineData("Reddet", true)]
    public async Task VetCannotMutateAnotherAssignedVetsOrClinicsBooking(string action, bool foreignClinic)
    {
        await Login(data.Health.VetAccountA);
        using var response = await IdentityTestHost.FormPostAsync(client,
            $"/Randevular/{action}/{(foreignClinic ? data.Foreign : data.Peer)}",
            new Dictionary<string, string>(), Ct, "/Hesap/Profil");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode); await AssertOriginal();
    }

    [Fact]
    public async Task ApprovalUsesTheRouteIdAndFixedTargetRegardlessOfForgedFormIdsAndStatus()
    {
        await Login(data.Health.VetAccountA);
        using (var confirmation = await client.GetAsync($"/Randevular/Onayla/{data.Own}", Ct))
            Assert.Equal(HttpStatusCode.OK, confirmation.StatusCode);
        await AssertOriginal();
        using var response = await IdentityTestHost.FormPostAsync(client,
            $"/Randevular/Onayla/{data.Own}", new Dictionary<string, string>
            {
                ["id"] = data.Foreign.ToString(), ["Durum"] = "4", ["hedef"] = "4",
                ["IslemAction"] = "Tamamla", ["Kayit.Id"] = data.Foreign.ToString(),
                ["OnayRedKullaniciId"] = data.Health.Admin.Id, ["IslemNotu"] = "HttpApprovedOnly"
            }, Ct);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        await using var db = data.Host.Database();
        var own = await db.Randevular.SingleAsync(x => x.Id == data.Own, Ct);
        Assert.Equal(RandevuDurumu.Onaylandi, own.Durum); Assert.Equal(data.Health.VetAccountA.Id, own.OnayRedKullaniciId);
        Assert.Equal(RandevuDurumu.OnayBekliyor, (await db.Randevular.SingleAsync(x => x.Id == data.Foreign, Ct)).Durum);
    }

    [Theory]
    [InlineData("Onayla")]
    [InlineData("Reddet")]
    [InlineData("IptalEt")]
    public async Task AdminCanConfirmEachPendingStatusActionAndRetainsTheRow(string action)
    {
        await Login(data.Health.Admin);
        using var response = await IdentityTestHost.FormPostAsync(client,
            $"/Randevular/{action}/{data.Own}", new Dictionary<string, string> { ["IslemNotu"] = "Kurgusal HTTP işlem notu" }, Ct);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var expected = action == "Onayla" ? RandevuDurumu.Onaylandi : action == "Reddet" ? RandevuDurumu.Reddedildi : RandevuDurumu.IptalEdildi;
        await using var db = data.Host.Database();
        Assert.Equal(expected, (await db.Randevular.SingleAsync(x => x.Id == data.Own, Ct)).Durum);
        Assert.Equal(5, await db.Randevular.CountAsync(Ct));
    }

    [Fact]
    public async Task MemberMayCancelTheirOwnFutureBookingButCannotCancelSomeoneElses()
    {
        await Login(data.Health.MemberA);
        using var foreign = await IdentityTestHost.FormPostAsync(client, $"/Randevular/IptalEt/{data.Foreign}", new Dictionary<string, string>(), Ct, "/Hesap/Profil");
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        using var own = await IdentityTestHost.FormPostAsync(client, $"/Randevular/IptalEt/{data.Own}", new Dictionary<string, string>(), Ct);
        Assert.Equal(HttpStatusCode.Redirect, own.StatusCode);
        await using var db = data.Host.Database();
        Assert.Equal(RandevuDurumu.IptalEdildi, (await db.Randevular.SingleAsync(x => x.Id == data.Own, Ct)).Durum);
        Assert.Equal(RandevuDurumu.OnayBekliyor, (await db.Randevular.SingleAsync(x => x.Id == data.Foreign, Ct)).Durum);
    }

    [Fact]
    public async Task CompletionRequiresARealPastApprovedBookingAndEnablesOneLinkedExamination()
    {
        await Login(data.Health.VetAccountA);
        using var premature = await client.GetAsync($"/Randevular/Tamamla/{data.Own}", Ct); AssertDenied(premature);
        using var completed = await IdentityTestHost.FormPostAsync(client, $"/Randevular/Tamamla/{data.PastApproved}", new Dictionary<string, string>(), Ct);
        Assert.Equal(HttpStatusCode.Redirect, completed.StatusCode);
        var form = NotesForm(); form["RandevuId"] = data.Foreign.ToString();
        form["EvcilHayvanId"] = data.Health.PetB.ToString(); form["KlinikId"] = data.Health.ClinicB.ToString();
        form["VeterinerId"] = data.Health.VetB.ToString(); form["MuayeneTarihi"] = "2001-01-01";
        form["OlusturanKullaniciId"] = data.Health.MemberB.Id; form["Kaynak"] = "0";
        using var notes = await IdentityTestHost.FormPostAsync(client, $"/MuayeneKayitlari/RandevudanEkle/{data.PastApproved}", form, Ct);
        Assert.Equal(HttpStatusCode.Redirect, notes.StatusCode);
        await using var db = data.Host.Database();
        var saved = await db.MuayeneKayitlari.SingleAsync(x => x.RandevuId == data.PastApproved, Ct);
        Assert.Equal(data.Health.PetA, saved.EvcilHayvanId); Assert.Equal(data.Health.ClinicA, saved.KlinikId);
        Assert.Equal(data.Health.VetA, saved.VeterinerId); Assert.Equal(data.Health.Today.AddDays(-1), saved.MuayeneTarihi);
        Assert.Equal(MuayeneKaynakTuru.Randevu, saved.Kaynak); Assert.Equal(data.Health.VetAccountA.Id, saved.OlusturanKullaniciId);
        Assert.Contains("HttpAppointmentLinkedNotesOnly", await Html($"/MuayeneKayitlari/Details/{saved.Id}"));
        using var duplicate = await IdentityTestHost.FormPostAsync(client,
            $"/MuayeneKayitlari/RandevudanEkle/{data.PastApproved}", NotesForm(), Ct, "/Hesap/Profil");
        AssertDenied(duplicate);
        Assert.Single(await db.MuayeneKayitlari.AsNoTracking().Where(x => x.RandevuId == data.PastApproved).ToListAsync(Ct));
    }

    [Theory]
    [InlineData("member")]
    [InlineData("peer-vet")]
    public async Task UnassignedUsersCannotAttachNotesEvenToACompletedBooking(string role)
    {
        await Login(role == "member" ? data.Health.MemberA : data.Health.VetAccountPeer);
        using var response = await IdentityTestHost.FormPostAsync(client,
            $"/MuayeneKayitlari/RandevudanEkle/{data.Completed}", NotesForm(), Ct, "/Hesap/Profil");
        if (role == "member") AssertDenied(response);
        else Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await AssertOriginal();
    }

    [Theory]
    [InlineData("create")]
    [InlineData("approve")]
    [InlineData("reject")]
    [InlineData("cancel")]
    [InlineData("complete")]
    [InlineData("notes")]
    public async Task EveryAppointmentPostRequiresAntiforgery(string action)
    {
        await Login(data.Health.Admin);
        var path = action switch
        {
            "create" => "/Randevular/Create", "approve" => $"/Randevular/Onayla/{data.Own}",
            "reject" => $"/Randevular/Reddet/{data.Own}", "cancel" => $"/Randevular/IptalEt/{data.Own}",
            "complete" => $"/Randevular/Tamamla/{data.PastApproved}",
            _ => $"/MuayeneKayitlari/RandevudanEkle/{data.Completed}"
        };
        using var response = await client.PostAsync(path, new FormUrlEncodedContent(data.Form()), Ct);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode); await AssertOriginal();
    }

    [Theory]
    [InlineData("/Randevular/Details/2147483647")]
    [InlineData("/Randevular/Onayla/2147483647")]
    [InlineData("/Randevular/IptalEt/2147483647")]
    [InlineData("/MuayeneKayitlari/RandevudanEkle/2147483647")]
    public async Task UnknownRouteIdsReturn404(string path)
    {
        await Login(data.Health.Admin);
        using var response = await client.GetAsync(path, Ct); Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DateVetAndStatusFiltersUseDatabaseRows()
    {
        await Login(data.Health.Admin);
        var html = await Html($"/Randevular?tarih={data.Date:yyyy-MM-dd}&veterinerId={data.Health.VetA}&durum=0");
        Assert.Contains($"href=\"/Randevular/Details/{data.Own}\"", html);
        Assert.DoesNotContain($"href=\"/Randevular/Details/{data.Foreign}\"", html);
        Assert.DoesNotContain($"href=\"/Randevular/Details/{data.Peer}\"", html);
        Assert.DoesNotContain($"href=\"/Randevular/Details/{data.PastApproved}\"", html);
        Assert.DoesNotContain($"href=\"/Randevular/Details/{data.Completed}\"", html);
    }

    [Fact]
    public async Task AppointmentDescriptionsRemainHtmlEncoded()
    {
        await Login(data.Health.MemberA); var form = data.Form(); form["Aciklama"] = "<script>alert('appointment-fixture')</script>";
        using var created = await IdentityTestHost.FormPostAsync(client, "/Randevular/Create", form, Ct, data.PreparedCreate);
        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        using var response = await client.GetAsync($"/Randevular/Details/{IdFrom(created)}", Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode); var raw = await response.Content.ReadAsStringAsync(Ct);
        Assert.Contains("&lt;script&gt;", raw); Assert.DoesNotContain("<script>alert('appointment-fixture')</script>", raw);
    }

    private async Task Login(TestAccount account)
    { using var response = await IdentityTestHost.LoginAsync(client, account, Ct); Assert.Equal(HttpStatusCode.Redirect, response.StatusCode); }
    private async Task<string> Html(string path)
    {
        using var response = await client.GetAsync(path, Ct); Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync(Ct));
    }
    private async Task AssertOriginal()
    {
        await using var db = data.Host.Database(); Assert.Equal(5, await db.Randevular.CountAsync(Ct));
        Assert.Equal(RandevuDurumu.OnayBekliyor, (await db.Randevular.SingleAsync(x => x.Id == data.Own, Ct)).Durum);
        Assert.Equal(RandevuDurumu.OnayBekliyor, (await db.Randevular.SingleAsync(x => x.Id == data.Foreign, Ct)).Durum);
        Assert.Equal(RandevuDurumu.OnayBekliyor, (await db.Randevular.SingleAsync(x => x.Id == data.Peer, Ct)).Durum);
        Assert.Equal(3, await db.MuayeneKayitlari.CountAsync(Ct));
    }
    private static Dictionary<string, string> NotesForm() => new()
    { ["Sikayet"] = "HttpAppointmentLinkedNotesOnly", ["KlinikGozlem"] = "Kurgusal gözlem", ["TaniNotu"] = "Kurgusal tanı", ["TedaviOneriNotu"] = "Kurgusal öneri" };
    private static int IdFrom(HttpResponseMessage response) =>
        int.Parse(new Uri(new Uri("https://localhost"), response.Headers.Location!).Segments.Last().Trim('/'));
    private static void AssertDenied(HttpResponseMessage response)
    {
        if (response.StatusCode == HttpStatusCode.Forbidden) return;
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Hesap/ErisimEngellendi", response.Headers.Location!.OriginalString);
    }
}

public class AppointmentEnvironmentHttpTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    [Theory]
    [InlineData("Development", "Admin")]
    [InlineData("Development", "Veteriner")]
    [InlineData("Development", "Üye")]
    [InlineData("Production", "Admin")]
    [InlineData("Production", "Veteriner")]
    [InlineData("Production", "Üye")]
    public async Task RealCookieAppointmentPermissionsAreTheSameInBothEnvironments(string environment, string role)
    {
        await using var d = await AppointmentHttpData.CreateAsync(environment, Ct);
        using var client = d.Host.NewClient();
        var user = role == Roller.Admin ? d.Health.Admin : role == Roller.Veteriner ? d.Health.VetAccountA : d.Health.MemberA;
        using var login = await IdentityTestHost.LoginAsync(client, user, Ct); Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        using var own = await client.GetAsync($"/Randevular/Details/{d.Own}", Ct); Assert.Equal(HttpStatusCode.OK, own.StatusCode);
        using var other = await client.GetAsync($"/Randevular/Details/{d.Peer}", Ct);
        Assert.Equal(role == Roller.Admin ? HttpStatusCode.OK : HttpStatusCode.NotFound, other.StatusCode);
        using var created = await IdentityTestHost.FormPostAsync(client, "/Randevular/Create", d.Form(), Ct, "/Hesap/Profil");
        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        if (role == Roller.Veteriner)
            Assert.Contains("/Hesap/ErisimEngellendi", created.Headers.Location!.OriginalString);
        else
            Assert.Contains("/Randevular/Details/", created.Headers.Location!.OriginalString);
        using var approve = await IdentityTestHost.FormPostAsync(client, $"/Randevular/Onayla/{d.Own}", new Dictionary<string, string>(), Ct, "/Hesap/Profil");
        if (role == Roller.Uye)
        {
            Assert.Equal(HttpStatusCode.Redirect, approve.StatusCode); Assert.Contains("/Hesap/ErisimEngellendi", approve.Headers.Location!.OriginalString);
        }
        else Assert.Equal(HttpStatusCode.Redirect, approve.StatusCode);
        await using var db = d.Host.Database();
        Assert.Equal(role == Roller.Veteriner ? 5 : 6, await db.Randevular.CountAsync(Ct));
        Assert.Equal(role == Roller.Uye ? RandevuDurumu.OnayBekliyor : RandevuDurumu.Onaylandi,
            (await db.Randevular.SingleAsync(x => x.Id == d.Own, Ct)).Durum);
    }
}

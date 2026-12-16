using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Models.Entities;
using Xunit;

namespace Vetsystem.Tests;

public class AppointmentCrudHttpTests : ApiHttpTestBase
{
    private string EditPath => $"/Randevular/Edit/{Data.Own}";
    private string DeletePath => $"/Randevular/Delete/{Data.Own}";

    [Theory]
    [InlineData("admin")]
    [InlineData("member")]
    [InlineData("vet")]
    public async Task AuthorizedRolesEditTheSamePendingRowWithServerOwnedSnapshot(string role)
    {
        await LoginAsync(role == "admin" ? Data.Health.Admin :
            role == "vet" ? Data.Health.VetAccountA : Data.Health.MemberA);
        var form = await EditFormAsync();
        form["Id"] = Data.Foreign.ToString(); form["KlinikId"] = Data.Health.ClinicB.ToString();
        form["Durum"] = "4"; form["HizmetUcreti"] = "0.01";
        form["HizmetSuresiDakika"] = "1"; form["OlusturanKullaniciId"] = Data.Health.Admin.Id;
        using var response = await IdentityTestHost.FormPostAsync(Client, EditPath, form, Ct);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal($"/Randevular/Details/{Data.Own}", response.Headers.Location?.OriginalString);
        await using var db = Data.Host.Database();
        var row = await db.Randevular.SingleAsync(x => x.Id == Data.Own, Ct);
        Assert.Equal(new TimeOnly(14, 0), row.BaslangicSaati);
        Assert.Equal(new TimeOnly(15, 0), row.BitisSaati);
        Assert.Equal(123.45m, row.HizmetUcreti); Assert.Equal(60, row.HizmetSuresiDakika);
        Assert.Equal(Data.Health.ClinicA, row.KlinikId);
        Assert.Equal(Data.Health.MemberA.Id, row.OlusturanKullaniciId);
        Assert.Equal(RandevuDurumu.OnayBekliyor, row.Durum);
        Assert.Equal(5, await db.Randevular.CountAsync(Ct));
    }

    [Theory]
    [InlineData("member")]
    [InlineData("vet")]
    public async Task ChangingTheRouteCannotEditAnotherOwnersOrVetsRow(string role)
    {
        await LoginAsync(role == "member" ? Data.Health.MemberA : Data.Health.VetAccountA);
        var form = await EditFormAsync();
        var id = role == "member" ? Data.Foreign : Data.Peer;
        var path = $"/Randevular/Edit/{id}";
        using var get = await Client.GetAsync(path, Ct);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        using var post = await IdentityTestHost.FormPostAsync(Client, path, form, Ct, EditPath);
        Assert.Equal(HttpStatusCode.NotFound, post.StatusCode);
        await AssertOriginalAppointmentsAsync();
    }

    [Theory]
    [InlineData("EvcilHayvanId", "0")]
    [InlineData("HizmetId", "0")]
    [InlineData("VeterinerId", "0")]
    [InlineData("RandevuTarihi", "")]
    [InlineData("RandevuTarihi", "invalid-date")]
    [InlineData("BaslangicSaati", "")]
    [InlineData("BaslangicSaati", "invalid-time")]
    [InlineData("BaslangicSaati", "17:30")]
    [InlineData("Aciklama", "too-long")]
    [InlineData("KayitSurumu", "")]
    public async Task InvalidEditKeepsValuesOptionsAndTurkishServerValidation(string field, string value)
    {
        await LoginAsync(Data.Health.MemberA);
        var form = await EditFormAsync();
        form[field] = value == "too-long" ? new string('x', 2001) : value;
        using var response = await IdentityTestHost.FormPostAsync(Client, EditPath, form, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync(Ct);
        Assert.Contains("validation-summary-errors", html);
        Assert.Contains("HttpPetAOnly", html);
        Assert.Contains("data-val=\"true\"", html);
        Assert.Contains("jquery.validate.unobtrusive", html);
        Assert.DoesNotContain("HttpPetBOnly", html);
        await AssertOriginalAppointmentsAsync();
    }

    [Fact]
    public async Task ForeignSelectionReturns404AndStaleRevisionReturns409WithoutWriting()
    {
        await LoginAsync(Data.Health.MemberA);
        var form = await EditFormAsync();
        form["EvcilHayvanId"] = Data.Health.PetB.ToString();
        using var foreign = await IdentityTestHost.FormPostAsync(Client, EditPath, form, Ct);
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        form["EvcilHayvanId"] = Data.Health.PetA.ToString();
        using var first = await IdentityTestHost.FormPostAsync(Client, EditPath, form, Ct);
        Assert.Equal(HttpStatusCode.Redirect, first.StatusCode);
        form["BaslangicSaati"] = "15:00";
        using var stale = await IdentityTestHost.FormPostAsync(Client, EditPath, form, Ct);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        await using var db = Data.Host.Database();
        Assert.Equal(new TimeOnly(14, 0), (await db.Randevular.SingleAsync(x => x.Id == Data.Own, Ct)).BaslangicSaati);
    }

    [Fact]
    public async Task NoteTextIsEncodedOnDetailsAndOnTheNextEditForm()
    {
        await LoginAsync(Data.Health.MemberA);
        var form = await EditFormAsync();
        const string note = "<script>alert('fixture')</script>";
        form["Aciklama"] = note;
        using var post = await IdentityTestHost.FormPostAsync(Client, EditPath, form, Ct);
        Assert.Equal(HttpStatusCode.Redirect, post.StatusCode);
        foreach (var path in new[] { EditPath, $"/Randevular/Details/{Data.Own}" })
        {
            var html = await Client.GetStringAsync(path, Ct);
            Assert.DoesNotContain(note, html);
            Assert.Contains("&lt;script&gt;", html);
        }
    }

    [Theory]
    [InlineData("Edit")]
    [InlineData("Delete")]
    public async Task NewWritesRejectMissingCsrfAndAnonymousRequests(string action)
    {
        var path = $"/Randevular/{action}/{Data.Own}";
        using var anonymous = await Client.GetAsync(path, Ct);
        IdentityHttpTests.AssertLoginRedirect(anonymous);
        await LoginAsync(Data.Health.Admin);
        using var missing = await Client.PostAsync(path,
            new FormUrlEncodedContent(Data.Form()), Ct);
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        await AssertOriginalAppointmentsAsync();
    }

    [Theory]
    [InlineData("member")]
    [InlineData("vet")]
    public async Task NonAdminsCannotUseDeleteEvenWithAnAuthenticCsrfToken(string role)
    {
        await LoginAsync(role == "member" ? Data.Health.MemberA : Data.Health.VetAccountA);
        using var get = await Client.GetAsync(DeletePath, Ct);
        Assert.Equal(HttpStatusCode.Redirect, get.StatusCode);
        Assert.Contains("ErisimEngellendi", get.Headers.Location!.OriginalString);
        using var post = await IdentityTestHost.FormPostAsync(Client, DeletePath,
            new Dictionary<string, string>(), Ct, "/Hesap/Profil");
        Assert.Equal(HttpStatusCode.Redirect, post.StatusCode);
        await AssertOriginalAppointmentsAsync();
    }

    [Theory]
    [InlineData("OnayBekliyor")]
    [InlineData("Onaylandi")]
    [InlineData("Tamamlandi")]
    public async Task AdminCannotDeleteAnActiveOrCompletedRow(string state)
    {
        await LoginAsync(Data.Health.Admin);
        var id = state == "Tamamlandi" ? Data.Completed : state == "Onaylandi" ? Data.PastApproved : Data.Own;
        var path = $"/Randevular/Delete/{id}";
        using var get = await Client.GetAsync(path, Ct);
        Assert.Equal(HttpStatusCode.Conflict, get.StatusCode);
        // Geçerli CSRF olsa bile satırın gerçek durumu servis içinde tekrar denetlenir.
        await using var db = Data.Host.Database();
        Assert.Equal(5, await db.Randevular.CountAsync(Ct));
    }

    [Fact]
    public async Task DeleteIsAConfirmationGetThenAnAdminPostAndRetainsPatientHistory()
    {
        await LoginAsync(Data.Health.Admin);
        using var cancel = await IdentityTestHost.FormPostAsync(Client,
            $"/Randevular/IptalEt/{Data.Own}", new Dictionary<string, string>(), Ct);
        Assert.Equal(HttpStatusCode.Redirect, cancel.StatusCode);
        var html = await Client.GetStringAsync(DeletePath, Ct);
        Assert.Contains("kalıcı", WebUtility.HtmlDecode(html));
        await using var db = Data.Host.Database();
        var health = (await db.AsiKayitlari.CountAsync(Ct), await db.MuayeneKayitlari.CountAsync(Ct),
            await db.KlinikHastaKayitlari.CountAsync(Ct));
        Assert.True(await db.Randevular.AnyAsync(x => x.Id == Data.Own, Ct));
        using var post = await IdentityTestHost.FormPostAsync(Client, DeletePath,
            new Dictionary<string, string> { ["KayitSurumu"] = Hidden(html, "KayitSurumu") }, Ct);
        Assert.Equal(HttpStatusCode.Redirect, post.StatusCode);
        Assert.False(await db.Randevular.AnyAsync(x => x.Id == Data.Own, Ct));
        Assert.Equal(health, (await db.AsiKayitlari.CountAsync(Ct), await db.MuayeneKayitlari.CountAsync(Ct),
            await db.KlinikHastaKayitlari.CountAsync(Ct)));
    }

    [Fact]
    public async Task CreatePageUsesRealReadOnlyApiCookieAndRetainsRazorFallback()
    {
        await LoginAsync(Data.Health.MemberA);
        var html = await Client.GetStringAsync(Data.PreparedCreate, Ct);
        Assert.Contains("data-musaitlik-url=\"/api/v1/randevular/uygun-saatler\"", html);
        Assert.Contains("/js/randevu-api.js?v=", html);
        Assert.Contains("aria-live=\"polite\"", html);
        Assert.Matches("id=\"randevu-secim-formu\"[^>]*method=\"get\"", html);
        Assert.Matches("id=\"randevu-talep-formu\"[^>]*method=\"post\"", html);
        Assert.Contains("name=\"__RequestVerificationToken\"", html);
        Assert.Contains("value=\"09:00\"", html);
        var json = await GetJsonAsync(AvailabilityPath);
        Assert.Contains(json.GetProperty("baslangicSaatleri").EnumerateArray(), x => x.GetString() == "09:00:00");
        AssertDtoJson(json);
        await AssertOriginalAppointmentsAsync();
    }

    private async Task<Dictionary<string, string>> EditFormAsync()
    {
        var html = await Client.GetStringAsync(EditPath, Ct);
        var fields = Data.Form(); fields["BaslangicSaati"] = "14:00";
        fields["KayitSurumu"] = Hidden(html, "KayitSurumu");
        return fields;
    }

    private static string Hidden(string html, string name) => WebUtility.HtmlDecode(
        Regex.Match(html, $"name=\"{name}\"[^>]*value=\"([^\"]+)\"").Groups[1].Value);
}

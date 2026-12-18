using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Vetsystem.Tests;

// Gerçek Razor, Identity cookie ve izole SQLite; görsel tarayıcı testi değildir.
public class QuietMotionHttpTests : ApiHttpTestBase
{
    [Fact]
    public async Task AnonymousHomeExplainsWorkingFeaturesAndSendsPrivateActionsToLogin()
    {
        var html = await Client.GetStringAsync("/", Ct);
        var text = WebUtility.HtmlDecode(html);
        Assert.Contains("İlk randevuya giden yol", text);
        Assert.DoesNotContain("Planlanıyor", text);
        Assert.DoesNotContain("Henüz aktif işlem yapılamaz", text);
        Assert.Contains("/Hesap/Giris?returnUrl=", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("href=\"/KullaniciYonetimi\"", html);
        Assert.DoesNotContain("href=\"/Randevular/Create\"", html);
        AssertLandmarks(html);
        using var protectedPage = await Client.GetAsync("/Randevular/Create", Ct);
        IdentityHttpTests.AssertLoginRedirect(protectedPage);
    }

    [Theory]
    [InlineData("admin", "/KullaniciYonetimi", "/KlinikYonetimi")]
    [InlineData("vet", "/Veterinerler", "/KlinikHastalar")]
    [InlineData("member", "/EvcilHayvanlar", "/HayvanSahipleri")]
    public async Task NavigationPreservesRoleLinksAndAnAntiforgeryProtectedLogout(
        string role, string first, string second)
    {
        await LoginAsync(Account(role));
        var html = await Client.GetStringAsync("/", Ct);
        var nav = Regex.Match(html, "<nav\\b.*?</nav>", RegexOptions.Singleline).Value;
        Assert.Contains($"href=\"{first}\"", nav); Assert.Contains($"href=\"{second}\"", nav);
        Assert.Contains("href=\"/Randevular\"", nav);
        Assert.Contains("action=\"/Hesap/Cikis\"", nav);
        Assert.Contains("name=\"__RequestVerificationToken\"", nav);
        Assert.Contains("aria-controls=\"anaMenu\"", nav);
        Assert.Contains("aria-expanded=\"false\"", nav);
        Assert.Contains("data-bs-toggle=\"dropdown\"", nav);
        Assert.Contains("aria-labelledby=\"nav-", nav);
        Assert.Matches("<noscript(?:\\s[^>]*)?>", html);
        if (role != "admin") Assert.DoesNotContain("href=\"/KullaniciYonetimi\"", nav);
        if (role == "vet") Assert.DoesNotContain("href=\"/HayvanSahipleri\"", nav);
        AssertLandmarks(html);
    }

    [Theory]
    [InlineData("/Randevular", "/Randevular")]
    [InlineData("/Hizmetler", "/Hizmetler")]
    [InlineData("/Veterinerler", "/Veterinerler")]
    [InlineData("/KullaniciYonetimi", "/KullaniciYonetimi")]
    [InlineData("/Hesap/Profil", "/Hesap/Profil")]
    public async Task CurrentSectionHasExactlyOneAccessibleCurrentLink(string path, string link)
    {
        await LoginAsync(Data.Health.Admin);
        var html = await Client.GetStringAsync(path, Ct);
        var nav = Regex.Match(html, "<nav\\b.*?</nav>", RegexOptions.Singleline).Value;
        var current = Regex.Matches(nav, "<a\\b[^>]*aria-current=\"page\"[^>]*>");
        var item = Assert.Single(current.Cast<Match>());
        Assert.Contains($"href=\"{link}\"", item.Value);
        AssertLandmarks(html);
    }

    [Theory]
    [InlineData("/Hizmetler")]
    [InlineData("/Veterinerler")]
    [InlineData("/EvcilHayvanlar")]
    [InlineData("/HayvanSahipleri")]
    [InlineData("/Randevular")]
    [InlineData("/AsiKayitlari")]
    [InlineData("/MuayeneKayitlari")]
    [InlineData("/KullaniciYonetimi")]
    public async Task RecordTablesRetainCaptionsColumnScopesAndKeyboardScrollRegions(string path)
    {
        await LoginAsync(Data.Health.Admin);
        var html = await Client.GetStringAsync(path, Ct);
        foreach (Match table in Regex.Matches(html, "<table\\b.*?</table>", RegexOptions.Singleline))
        {
            Assert.Contains("<caption", table.Value);
            var head = Regex.Match(table.Value, "<thead\\b.*?</thead>", RegexOptions.Singleline).Value;
            foreach (Match th in Regex.Matches(head, "<th(?:\\s[^>]*)?>"))
                Assert.Contains("scope=\"col\"", th.Value);
        }
        Assert.Contains("tabindex=\"0\"", html);
        Assert.Contains("role=\"region\"", html);
        AssertLandmarks(html);
    }

    [Theory]
    [InlineData("/Hizmetler/Create")]
    [InlineData("/Veterinerler/Create")]
    [InlineData("/EvcilHayvanlar/Create")]
    [InlineData("/HayvanSahipleri/Create")]
    [InlineData("/AsiKayitlari/Create")]
    [InlineData("/MuayeneKayitlari/Create")]
    [InlineData("/KlinikYonetimi/Edit")]
    public async Task FormsHaveLabelsUniqueIdsAndResolvableFieldErrorDescriptions(string path)
    {
        await LoginAsync(Data.Health.Admin);
        var html = await Client.GetStringAsync(path, Ct);
        AssertFormAccessibility(html);
        Assert.Contains("required-mark", html);
        Assert.Contains("jquery.validate.unobtrusive", html);
        Assert.Contains("name=\"__RequestVerificationToken\"", html);
    }

    [Theory]
    [InlineData("/Hesap/Giris")]
    [InlineData("/Hesap/Kayit")]
    public async Task AuthenticationFormsKeepTheirBindingValidationAndHelpfulErrorLinks(string path)
    {
        var html = await Client.GetStringAsync(path, Ct);
        AssertFormAccessibility(html);
        Assert.Contains("auth-section", html);
        using var invalid = await IdentityTestHost.FormPostAsync(Client, path,
            new Dictionary<string, string>(), Ct);
        Assert.Equal(HttpStatusCode.OK, invalid.StatusCode);
        var failed = await invalid.Content.ReadAsStringAsync(Ct);
        Assert.Contains("aria-invalid=\"true\"", failed);
        Assert.Contains("validation-summary-errors", failed);
        Assert.Contains("role=\"alert\"", failed);
        AssertFormAccessibility(failed);
    }

    [Fact]
    public async Task BookingStepsKeepNativeGetApiUrlMvcPostAndMinuteValues()
    {
        await LoginAsync(Data.Health.MemberA);
        var html = await Client.GetStringAsync(Data.PreparedCreate, Ct);
        var steps = Regex.Match(html, "<ol class=\"booking-steps\".*?</ol>", RegexOptions.Singleline).Value;
        Assert.Equal(6, Regex.Matches(steps, "<li>").Count);
        Assert.Contains("data-musaitlik-url=\"/api/v1/randevular/uygun-saatler\"", html);
        Assert.Contains("data-normal-submit=\"true\"", html);
        var fallback = Regex.Match(html, "<details class=\"booking-fallback\".*?</details>", RegexOptions.Singleline).Value;
        Assert.Contains("data-normal-submit=\"true\"", fallback);
        Assert.DoesNotContain(" open", fallback);
        Assert.Contains("Uygun saatleri göster", WebUtility.HtmlDecode(html));
        Assert.Matches("id=\"randevu-secim-formu\"[^>]*method=\"get\"", html);
        Assert.Matches("id=\"randevu-talep-formu\"[^>]*method=\"post\"", html);
        Assert.Contains("value=\"09:00\"", html);
        Assert.Contains("aria-live=\"polite\"", html);
        AssertFormAccessibility(html);
        var json = await GetJsonAsync(AvailabilityPath);
        Assert.Contains(json.GetProperty("baslangicSaatleri").EnumerateArray(), t => t.GetString()=="09:00:00");
        await AssertOriginalAppointmentsAsync();
    }

    [Fact]
    public async Task AppointmentStateBadgeIsTextualAndFilterOptionsRemainPlainText()
    {
        await LoginAsync(Data.Health.MemberA);
        var html = await Client.GetStringAsync("/Randevular", Ct);
        Assert.Matches("<span class=\"status-tag is-pending\">\\s*Onay bekliyor", WebUtility.HtmlDecode(html));
        foreach (Match option in Regex.Matches(html, "<option\\b.*?</option>", RegexOptions.Singleline))
            Assert.DoesNotContain("<span", option.Value);
        var edit = await Client.GetStringAsync($"/Randevular/Edit/{Data.Own}", Ct);
        Assert.Contains("name=\"KayitSurumu\"", edit); AssertFormAccessibility(edit);
    }

    [Fact]
    public async Task DeleteConfirmationRetainsRevisionCsrfAndSafeGetBehavior()
    {
        await LoginAsync(Data.Health.Admin);
        using var canceled = await IdentityTestHost.FormPostAsync(Client,
            $"/Randevular/IptalEt/{Data.Own}", new Dictionary<string, string>(), Ct);
        Assert.Equal(HttpStatusCode.Redirect, canceled.StatusCode);
        var html = await Client.GetStringAsync($"/Randevular/Delete/{Data.Own}", Ct);
        Assert.Contains("confirmation-panel", html);
        Assert.Contains("name=\"KayitSurumu\"", html);
        Assert.Contains("name=\"__RequestVerificationToken\"", html);
        Assert.Contains("Onayla ve kalıcı olarak sil", WebUtility.HtmlDecode(html));
        await using var db = Data.Host.Database();
        Assert.True(await db.Randevular.AnyAsync(r => r.Id == Data.Own, Ct));
    }

    private TestAccount Account(string role) => role == "admin" ? Data.Health.Admin :
        role == "vet" ? Data.Health.VetAccountA : Data.Health.MemberA;

    [Theory]
    [InlineData("/EvcilHayvanlar")]
    [InlineData("/HayvanSahipleri")]
    public async Task MemberPetAndOwnerPagesDoNotAlsoMarkTheHealthMenuAsCurrent(string path)
    {
        await LoginAsync(Data.Health.MemberA);
        var html = await Client.GetStringAsync(path, Ct);
        var health = Regex.Match(html, "<button id=\"nav-health\"[^>]*>").Value;
        Assert.DoesNotContain("is-current", health);
        var nav = Regex.Match(html, "<nav\\b.*?</nav>", RegexOptions.Singleline).Value;
        var current = Assert.Single(Regex.Matches(nav, "<a\\b[^>]*aria-current=\"page\"[^>]*>").Cast<Match>());
        Assert.Contains($"href=\"{path}\"", current.Value);
    }

    [Theory]
    [InlineData("/Hizmetler")]
    [InlineData("/EvcilHayvanlar")]
    [InlineData("/HayvanSahipleri")]
    public async Task RepeatedRowActionsIdentifyTheirRecordForAssistiveTechnology(string path)
    {
        await LoginAsync(Data.Health.Admin);
        var html = await Client.GetStringAsync(path, Ct);
        var body = Regex.Match(html, "<tbody\\b.*?</tbody>", RegexOptions.Singleline).Value;
        foreach (Match link in Regex.Matches(body, "<a\\b[^>]*>(?:Detay|Düzenle|Sil)</a>"))
        {
            Assert.Contains("aria-label=\"", link.Value);
            Assert.Contains("kayd", WebUtility.HtmlDecode(link.Value));
        }
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 0)]
    [InlineData(false, -5)]
    [InlineData(true, -5)]
    public async Task AppointmentAuditDatesUseIstanbulAcrossMidnightWithoutChangingStoredInstants(
        bool approved, int offsetHours)
    {
        var created = new DateTimeOffset(2026, 1, 15, 23, 30, 0, TimeSpan.Zero)
            .ToOffset(TimeSpan.FromHours(offsetHours));
        DateTimeOffset? decision = approved
            ? new DateTimeOffset(2026, 1, 16, 0, 15, 0, TimeSpan.Zero)
                .ToOffset(TimeSpan.FromHours(offsetHours)) : null;
        int id;
        await using (var db = Data.Host.Database())
        {
            // Denetim zamanları değiştirilemez; test için ayrı bir kayıt eklenir.
            var row = await db.Randevular.AsNoTracking().SingleAsync(r => r.Id == Data.Own, Ct);
            row.Id = 0;
            row.RandevuTarihi = row.RandevuTarihi.AddDays(28);
            row.Durum = approved ? Vetsystem.Models.Entities.RandevuDurumu.Onaylandi
                : Vetsystem.Models.Entities.RandevuDurumu.OnayBekliyor;
            row.OlusturulmaZamani = created;
            row.OnayRedZamani = decision;
            row.OnayRedKullaniciId = approved ? Data.Health.Admin.Id : null;
            db.Randevular.Add(row);
            await db.SaveChangesAsync(Ct);
            id = row.Id;
        }
        await LoginAsync(Data.Health.MemberA);
        var html = WebUtility.HtmlDecode(await Client.GetStringAsync($"/Randevular/Details/{id}", Ct));
        Assert.Contains("Talep oluşturma tarihi", html);
        Assert.Contains("16.01.2026 02:30", html);
        Assert.Contains("Türkiye saatine göre", html);
        Assert.DoesNotContain("zamanı (UTC)", html);
        if (approved)
        {
            Assert.Contains("Onay veya ret tarihi", html);
            Assert.Contains("16.01.2026 03:15", html);
        }
        else Assert.DoesNotContain("Onay veya ret tarihi", html);
        await using var stored = Data.Host.Database();
        var preserved = await stored.Randevular.AsNoTracking().SingleAsync(r => r.Id == id, Ct);
        Assert.Equal(created, preserved.OlusturulmaZamani);
        Assert.Equal(decision, preserved.OnayRedZamani);
    }

    private static void AssertLandmarks(string html)
    {
        Assert.Contains("<html lang=\"tr\">", html);
        Assert.Contains("href=\"#ana-icerik\"", html);
        var main = Regex.Match(html, "<main\\b[^>]*>").Value;
        Assert.Contains("id=\"ana-icerik\"", main);
        Assert.Contains("tabindex=\"-1\"", main);
        Assert.Single(Regex.Matches(html, "<h1\\b").Cast<Match>());
        Assert.Contains("/css/site.css?v=", html);
        Assert.Contains("/js/site.js?v=", html);
    }

    private static void AssertFormAccessibility(string html)
    {
        var ids = Regex.Matches(html, "\\bid=\"([^\"]+)\"").Select(m => m.Groups[1].Value).ToArray();
        Assert.Equal(ids.Length, ids.Distinct().Count());
        foreach (Match tag in Regex.Matches(html, "<(?:input|select|textarea)\\b[^>]*>"))
        {
            if (Regex.IsMatch(tag.Value, "type=\"(?:hidden|submit|button)\"")) continue;
            var id = Regex.Match(tag.Value, "\\bid=\"([^\"]+)\"").Groups[1].Value;
            Assert.False(string.IsNullOrEmpty(id));
            Assert.Contains($"for=\"{id}\"", html);
            var descriptions = Regex.Match(tag.Value, "aria-describedby=\"([^\"]+)\"").Groups[1].Value;
            foreach (var target in descriptions.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                Assert.Contains(target, ids);
        }
    }
}

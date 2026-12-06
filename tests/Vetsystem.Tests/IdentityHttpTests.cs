using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Vetsystem.Models.Entities;
using Vetsystem.Models.Identity;
using Vetsystem.Security;
using Xunit;

namespace Vetsystem.Tests;

public class IdentityHttpTests : IAsyncLifetime
{
    private readonly IdentityTestHost _host = new();
    private HttpClient _client = null!;
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await _host.InitializeDatabaseAsync(Ct);
        _client = _host.NewClient();
    }
    public async ValueTask DisposeAsync()
    {
        _client.Dispose(); await _host.DisposeAsync();
    }

    [Fact]
    public async Task RegistrationCreatesOnlyMemberRoleAndOwnNewProfileWithHashedPassword()
    {
        var input = Registration();
        input["Role"] = Roller.Admin; input["Rol"] = Roller.Admin;
        input["Roles[0]"] = Roller.Veteriner;
        input["ApplicationUserId"] = "forged-user";
        input["GelistirmeDemoHesabi"] = "true";
        using var response = await IdentityTestHost.FormPostAsync(_client, "/Hesap/Kayit", input, Ct);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Hesap/Profil", response.Headers.Location?.OriginalString);
        using var scope = _host.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByEmailAsync(input["Eposta"]);
        Assert.NotNull(user);
        Assert.Equal(new[] { Roller.Uye }, await users.GetRolesAsync(user));
        Assert.False(user.GelistirmeDemoHesabi);
        Assert.False(string.Equals(user.PasswordHash, input["Parola"], StringComparison.Ordinal));
        Assert.True(await users.CheckPasswordAsync(user, input["Parola"]));
        await using var db = _host.Database();
        var owner = await db.HayvanSahipleri.SingleAsync(Ct);
        Assert.Equal(user.Id, owner.ApplicationUserId);
        Assert.NotEqual("forged-user", owner.ApplicationUserId);
        using var profile = await _client.GetAsync("/Hesap/Profil", Ct);
        Assert.Equal(HttpStatusCode.OK, profile.StatusCode);
        Assert.False((await profile.Content.ReadAsStringAsync(Ct))
            .Contains(input["Parola"], StringComparison.Ordinal));
    }

    [Fact]
    public async Task MatchingLegacyEmailDoesNotClaimExistingOwner()
    {
        var input = Registration(); int legacyId;
        await using (var db = _host.Database())
        {
            var owner = new HayvanSahibi
            { Ad = "Eski kayıt", Soyad = "Temsili", Telefon = "05000000000", Eposta = input["Eposta"] };
            db.HayvanSahipleri.Add(owner); await db.SaveChangesAsync(Ct); legacyId = owner.Id;
        }
        using var response = await IdentityTestHost.FormPostAsync(_client, "/Hesap/Kayit", input, Ct);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        await using var read = _host.Database();
        Assert.Equal(2, await read.HayvanSahipleri.CountAsync(Ct));
        Assert.Null((await read.HayvanSahipleri.SingleAsync(s => s.Id == legacyId, Ct)).ApplicationUserId);
        var own = await read.HayvanSahipleri.SingleAsync(s => s.ApplicationUserId != null, Ct);
        Assert.NotEqual(legacyId, own.Id);
        using var denied = await _client.GetAsync($"/HayvanSahipleri/Details/{legacyId}", Ct);
        Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
    }

    [Fact]
    public async Task MatchingLegacyEmailDoesNotClaimExistingVeterinarian()
    {
        var input = Registration(); int legacyId;
        await using (var db = _host.Database())
        {
            var vet = new Veteriner
            {
                Ad = "Eski hekim", Soyad = "Temsili", Telefon = "05000000000",
                Eposta = input["Eposta"], Aktif = true,
                Klinik = new Klinik { Ad = "Test Kliniği", Telefon = "05000000000", Adres = "Kurgusal" }
            };
            db.Veterinerler.Add(vet); await db.SaveChangesAsync(Ct); legacyId = vet.Id;
        }
        using var response = await IdentityTestHost.FormPostAsync(_client, "/Hesap/Kayit", input, Ct);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        await using var read = _host.Database();
        Assert.Null((await read.Veterinerler.SingleAsync(v => v.Id == legacyId, Ct)).ApplicationUserId);
        var user = await read.Users.SingleAsync(Ct);
        Assert.Equal(new[] { Roller.Uye }, await RolesOf(user));

        async Task<IList<string>> RolesOf(ApplicationUser account)
        {
            using var scope = _host.Services.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>()
                .GetRolesAsync(account);
        }
    }

    [Theory]
    [InlineData("short")]
    [InlineData("mismatch")]
    [InlineData("no-uppercase")]
    [InlineData("invalid-email")]
    public async Task InvalidRegistrationDoesNotPersistUserRoleOrOwner(string kind)
    {
        var input = Registration();
        switch (kind)
        {
            case "short": input["Parola"] = new string('x', 3); input["ParolaTekrar"] = input["Parola"]; break;
            case "mismatch": input["ParolaTekrar"] = input["Parola"] + "different"; break;
            case "no-uppercase": input["Parola"] = input["Parola"].ToLowerInvariant(); input["ParolaTekrar"] = input["Parola"]; break;
            default: input["Eposta"] = "not-an-email"; break;
        }
        using var response = await IdentityTestHost.FormPostAsync(_client, "/Hesap/Kayit", input, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var db = _host.Database();
        Assert.Empty(await db.Users.ToListAsync(Ct));
        Assert.Empty(await db.HayvanSahipleri.ToListAsync(Ct));
        Assert.Empty(await db.UserRoles.ToListAsync(Ct));
        var html = await response.Content.ReadAsStringAsync(Ct);
        Assert.False(html.Contains(input["Parola"], StringComparison.Ordinal));
    }

    [Fact]
    public async Task DuplicateIdentityEmailCannotCreateAnotherAccountOrOwner()
    {
        var existing = await _host.CreateAccountAsync(Roller.Uye, Ct);
        var input = Registration(); input["Eposta"] = existing.Name;
        using var response = await IdentityTestHost.FormPostAsync(_client, "/Hesap/Kayit", input, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var db = _host.Database();
        Assert.Single(await db.Users.ToListAsync(Ct));
        Assert.Empty(await db.HayvanSahipleri.ToListAsync(Ct));
    }

    [Fact]
    public async Task SuccessfulProductionLoginIssuesHardenedCookieAndProfileAccess()
    {
        var user = await _host.CreateAccountAsync(Roller.Uye, Ct);
        using var login = await IdentityTestHost.LoginAsync(_client, user, Ct);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        var cookie = Assert.Single(login.Headers.GetValues("Set-Cookie"),
            value => value.StartsWith(".Vetsystem.Identity=", StringComparison.Ordinal));
        var attributes = cookie.ToLowerInvariant();
        Assert.Contains("httponly", attributes); Assert.Contains("secure", attributes);
        Assert.Contains("samesite=lax", attributes);
        Assert.False(cookie.Contains(user.Password, StringComparison.Ordinal));
        using var profile = await _client.GetAsync("/Hesap/Profil", Ct);
        Assert.Equal(HttpStatusCode.OK, profile.StatusCode);
    }

    [Fact]
    public async Task InvalidPasswordDoesNotAuthenticateAndRepeatedFailureLocksAccount()
    {
        var user = await _host.CreateAccountAsync(Roller.Uye, Ct);
        for (var n = 0; n < 5; n++)
        {
            using var failed = await IdentityTestHost.LoginAsync(_client, user, Ct,
                password: user.Password + "wrong");
            Assert.Equal(HttpStatusCode.OK, failed.StatusCode);
        }
        using var scope = _host.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var stored = await users.FindByIdAsync(user.Id); Assert.NotNull(stored);
        Assert.True(await users.IsLockedOutAsync(stored));
        Assert.True(stored.LockoutEnd > DateTimeOffset.UtcNow);
        using var correctButLocked = await IdentityTestHost.LoginAsync(_client, user, Ct);
        Assert.Equal(HttpStatusCode.OK, correctButLocked.StatusCode);
        using var profile = await _client.GetAsync("/Hesap/Profil", Ct);
        AssertLoginRedirect(profile);
    }

    [Theory]
    [InlineData("https://example.invalid/path")]
    [InlineData("//example.invalid/path")]
    [InlineData("/\\example.invalid/path")]
    public async Task ExternalReturnUrlsCannotTurnLoginIntoAnOpenRedirect(string returnUrl)
    {
        var user = await _host.CreateAccountAsync(Roller.Uye, Ct);
        using var response = await IdentityTestHost.LoginAsync(_client, user, Ct, returnUrl: returnUrl);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Hesap/Profil", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task ValidLocalReturnUrlIsHonored()
    {
        var user = await _host.CreateAccountAsync(Roller.Uye, Ct);
        const string destination = "/EvcilHayvanlar?arama=Kedi";
        using var response = await IdentityTestHost.LoginAsync(_client, user, Ct, returnUrl: destination);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(destination, response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task LogoutRequiresPostAndAntiforgeryAndInvalidPostDoesNotLogOut()
    {
        var user = await _host.CreateAccountAsync(Roller.Uye, Ct);
        using var login = await IdentityTestHost.LoginAsync(_client, user, Ct);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        using var get = await _client.GetAsync("/Hesap/Cikis", Ct);
        Assert.Contains(get.StatusCode, new[] { HttpStatusCode.NotFound, HttpStatusCode.MethodNotAllowed });
        using var afterGet = await _client.GetAsync("/Hesap/Profil", Ct);
        Assert.Equal(HttpStatusCode.OK, afterGet.StatusCode);
        using var invalid = await _client.PostAsync("/Hesap/Cikis", new FormUrlEncodedContent([]), Ct);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        using var stillSignedIn = await _client.GetAsync("/Hesap/Profil", Ct);
        Assert.Equal(HttpStatusCode.OK, stillSignedIn.StatusCode);
        using var logout = await IdentityTestHost.FormPostAsync(_client, "/Hesap/Cikis",
            new Dictionary<string, string>(), Ct, "/Hesap/Profil");
        Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);
        using var profile = await _client.GetAsync("/Hesap/Profil", Ct);
        AssertLoginRedirect(profile);
    }

    [Theory]
    [InlineData("/Hesap/Kayit")]
    [InlineData("/Hesap/Giris")]
    public async Task AnonymousAccountPostsAlsoRequireAntiforgery(string path)
    {
        using var response = await _client.PostAsync(path,
            new FormUrlEncodedContent(Registration()), Ct);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("/Hesap/Profil")]
    [InlineData("/HayvanSahipleri")]
    [InlineData("/EvcilHayvanlar")]
    [InlineData("/Veterinerler")]
    [InlineData("/KlinikYonetimi")]
    public async Task AnonymousProtectedGetRedirectsToLogin(string path)
    {
        using var response = await _client.GetAsync(path, Ct);
        AssertLoginRedirect(response);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/Klinik/Ornek")]
    [InlineData("/Hesap/Giris")]
    [InlineData("/Hesap/Kayit")]
    public async Task PublicViewsRemainReachableWithoutLogin(string path)
    {
        using var response = await _client.GetAsync(path, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task AccessDeniedViewReturns403RatherThanPretendingAuthorizationSucceeded()
    {
        using var response = await _client.GetAsync("/Hesap/ErisimEngellendi", Ct);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private Dictionary<string, string> Registration() => new()
    {
        ["Ad"] = "Örnek", ["Soyad"] = "Üye", ["Telefon"] = "05000000000",
        ["Eposta"] = "register-" + Guid.NewGuid().ToString("N") + "@example.invalid",
        ["Parola"] = _host.GeneratedPassword, ["ParolaTekrar"] = _host.GeneratedPassword
    };
    internal static void AssertLoginRedirect(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        AssertLocalRedirect(response, "/Hesap/Giris");
    }
    internal static void AssertLocalRedirect(HttpResponseMessage response, string path)
    {
        var location = response.Headers.Location;
        Assert.NotNull(location);
        var resolved = new Uri(new Uri("https://localhost"), location);
        Assert.Equal("https", resolved.Scheme);
        Assert.Equal("localhost", resolved.Host);
        Assert.Equal(443, resolved.Port);
        Assert.Equal("", resolved.UserInfo);
        Assert.Equal(path, resolved.AbsolutePath);
    }
}

using System.Net;
using Microsoft.AspNetCore.DataProtection;
using Xunit;
using Vetsystem.Security;

namespace Vetsystem.Tests;

public class IdentityDemoHttpTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ProductionRejectsDemoLoginEvenWhenThePasswordIsValid()
    {
        await using var host = new IdentityTestHost();
        await host.InitializeDatabaseAsync(Ct);
        using var client = host.NewClient();
        var demo = await host.CreateAccountAsync(Roller.Admin, Ct, demo: true);

        using var login = await IdentityTestHost.LoginAsync(client, demo, Ct);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.DoesNotContain(login.Headers.TryGetValues("Set-Cookie", out var headers) ? headers : [],
            value => value.StartsWith(".Vetsystem.Identity=", StringComparison.Ordinal));
        using var profile = await client.GetAsync("/Hesap/Profil", Ct);
        IdentityHttpTests.AssertLoginRedirect(profile);
    }

    [Fact]
    public async Task DevelopmentDemoCookieCannotBeReplayedInProductionEvenWithTheSameDatabaseAndKeys()
    {
        var protection = new EphemeralDataProtectionProvider();
        await using var development = new IdentityTestHost("Development", protection: protection);
        await development.InitializeDatabaseAsync(Ct);
        using var local = development.NewClient();
        var normal = await development.CreateAccountAsync(Roller.Admin, Ct);
        var demo = await development.CreateAccountAsync(Roller.Admin, Ct, demo: true);
        using var ordinaryLocal = development.NewClient();
        using var ordinaryLogin = await IdentityTestHost.LoginAsync(ordinaryLocal, normal, Ct);
        Assert.Equal(HttpStatusCode.Redirect, ordinaryLogin.StatusCode);
        var ordinaryCookie = Cookie(ordinaryLogin);
        using var login = await IdentityTestHost.LoginAsync(local, demo, Ct);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        var cookie = Cookie(login);
        Assert.False(string.IsNullOrEmpty(cookie));
        using var localProfile = await local.GetAsync("/Hesap/Profil", Ct);
        Assert.Equal(HttpStatusCode.OK, localProfile.StatusCode);

        await using var production = new IdentityTestHost("Production", development.DatabasePath, protection);
        // Aynı anahtarların gerçekten cookie'yi açabildiğini normal hesapla kanıtlarız.
        using var ordinaryRemote = production.NewClient();
        Assert.True(ordinaryRemote.DefaultRequestHeaders.TryAddWithoutValidation("Cookie", ordinaryCookie));
        using var ordinaryProfile = await ordinaryRemote.GetAsync("/Hesap/Profil", Ct);
        Assert.Equal(HttpStatusCode.OK, ordinaryProfile.StatusCode);
        using var remote = production.NewClient();
        Assert.True(remote.DefaultRequestHeaders.TryAddWithoutValidation("Cookie", cookie));
        using var replay = await remote.GetAsync("/KullaniciYonetimi", Ct);
        IdentityHttpTests.AssertLoginRedirect(replay);
        Assert.Contains(replay.Headers.GetValues("Set-Cookie"),
            value => value.StartsWith(".Vetsystem.Identity=;", StringComparison.Ordinal));
    }

    private static string Cookie(HttpResponseMessage response) =>
        string.Join("; ", response.Headers.GetValues("Set-Cookie")
            .Where(value => value.StartsWith(".Vetsystem.Identity", StringComparison.Ordinal))
            .Select(value => value.Split(';', 2)[0]));
}

using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Vetsystem.Security;
using Xunit;

namespace Vetsystem.Tests;

public class IdentityDemoAliasHttpTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("Development", true, true, "Admin", true)]
    [InlineData("Production", true, true, "Admin", false)]
    [InlineData("Development", false, true, "Admin", false)]
    [InlineData("Development", true, false, "Admin", false)]
    [InlineData("Development", true, true, "Uye", false)]
    public async Task StudentEmailAliasOnlyAuthenticatesAnEnabledLocalDevelopmentDemoAdmin(
        string environment, bool enabled, bool demo, string role, bool succeeds)
    {
        await using var host = new IdentityTestHost(environment);
        await host.InitializeDatabaseAsync(Ct);
        var number = "fixture-" + Guid.NewGuid().ToString("N");
        var account = await host.CreateAccountAsync(role, Ct, demo, number);
        // Yalnız izole test yapılandırması; gerçek User Secrets okunmaz/yazılmaz.
        var config = host.Services.GetRequiredService<IConfiguration>();
        config["DemoAdmin:Enabled"] = enabled.ToString();
        config["DemoAdmin:StudentNumber"] = number;
        using var client = host.NewClient();
        using var login = await IdentityTestHost.LoginAsync(client,
            account with { Name = number + "@sakarya.edu.tr" }, Ct);
        Assert.Equal(succeeds ? HttpStatusCode.Redirect : HttpStatusCode.OK, login.StatusCode);
        using var profile = await client.GetAsync("/Hesap/Profil", Ct);
        if (succeeds) Assert.Equal(HttpStatusCode.OK, profile.StatusCode);
        else IdentityHttpTests.AssertLoginRedirect(profile);
        await using var db = host.Database();
        Assert.Equal(number, (await db.Users.FindAsync([account.Id], Ct))!.UserName);
    }

    [Fact]
    public async Task AliasDoesNotBypassPasswordOrLoopbackHostRestrictions()
    {
        await using var host = new IdentityTestHost("Development");
        await host.InitializeDatabaseAsync(Ct);
        var number = "fixture-" + Guid.NewGuid().ToString("N");
        var account = await host.CreateAccountAsync(Roller.Admin, Ct, true, number);
        var config = host.Services.GetRequiredService<IConfiguration>();
        config["DemoAdmin:Enabled"] = "true"; config["DemoAdmin:StudentNumber"] = number;
        var alias = account with { Name = number + "@sakarya.edu.tr" };
        using var local = host.NewClient();
        using var wrong = await IdentityTestHost.LoginAsync(local, alias, Ct, password: "invalid-fixture");
        Assert.Equal(HttpStatusCode.OK, wrong.StatusCode);
        using var remote = host.NewClient(); remote.BaseAddress = new Uri("https://example.invalid");
        using var external = await IdentityTestHost.LoginAsync(remote, alias, Ct);
        Assert.Equal(HttpStatusCode.OK, external.StatusCode);
        using var profile = await remote.GetAsync("/Hesap/Profil", Ct);
        Assert.Equal(HttpStatusCode.Redirect, profile.StatusCode);
        Assert.StartsWith("https://example.invalid/Hesap/Giris", profile.Headers.Location!.OriginalString);
    }
}

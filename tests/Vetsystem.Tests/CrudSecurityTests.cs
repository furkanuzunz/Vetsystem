using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Vetsystem.Controllers;
using Vetsystem.Security;
using Xunit;

namespace Vetsystem.Tests;

public class CrudSecurityTests
{
    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    [InlineData("Test")]
    [InlineData("")]
    public async Task CrudPolicyRejectsAnonymousInEveryEnvironment(string environment)
    {
        await using var provider = Provider(environment);
        using var scope = provider.CreateScope();
        var authorization = scope.ServiceProvider.GetRequiredService<IAuthorizationService>();
        var anonymous = new ClaimsPrincipal(new ClaimsIdentity());
        Assert.False((await authorization.AuthorizeAsync(anonymous, null,
            YetkiPolitikalari.UyeKayitlari)).Succeeded);
        Assert.True((await authorization.AuthorizeAsync(Admin(), null,
            YetkiPolitikalari.UyeKayitlari)).Succeeded);
    }

    [Fact]
    public async Task DevelopmentCrudStillRequiresLoginAndAcceptsAnAuthorizedAdmin()
    {
        await using var provider = Provider("Development");
        using var scope = provider.CreateScope();
        var authorization = scope.ServiceProvider.GetRequiredService<IAuthorizationService>();
        Assert.False((await authorization.AuthorizeAsync(new ClaimsPrincipal(new ClaimsIdentity()),
            null, YetkiPolitikalari.UyeKayitlari)).Succeeded);
        Assert.True((await authorization.AuthorizeAsync(Admin(), null,
            YetkiPolitikalari.UyeKayitlari)).Succeeded);
    }

    [Theory]
    [InlineData(typeof(HayvanSahipleriController))]
    [InlineData(typeof(EvcilHayvanlarController))]
    public void EveryCrudControllerHasMemberAuthorizationAndPostAntiforgery(Type type)
    {
        Assert.Equal(YetkiPolitikalari.UyeKayitlari,
            type.GetCustomAttribute<AuthorizeAttribute>()?.Policy);
        var posts = type.GetMethods().Where(m =>
            m.GetCustomAttribute<HttpPostAttribute>() is not null).ToList();
        Assert.Equal(3, posts.Count);
        Assert.All(posts, m => Assert.NotNull(
            m.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>()));
    }

    private static ServiceProvider Provider(string environment)
    {
        var host = new EnvironmentStub(environment);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IHostEnvironment>(host);
        services.AddVetsystemIdentity(host);
        return services.BuildServiceProvider();
    }
    private static ClaimsPrincipal Admin() => new(new ClaimsIdentity(new[]
    {
        new Claim(ClaimTypes.NameIdentifier, "test-admin"),
        new Claim(ClaimTypes.Role, Roller.Admin)
    }, "test"));

    private sealed class EnvironmentStub(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "Vetsystem.Tests";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; }
            = new NullFileProvider();
    }
}

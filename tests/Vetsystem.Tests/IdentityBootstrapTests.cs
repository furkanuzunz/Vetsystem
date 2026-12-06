using System.Net;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Vetsystem.Data;
using Vetsystem.Models.Identity;
using Vetsystem.Security;
using Xunit;

namespace Vetsystem.Tests;

public class IdentityBootstrapTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public async Task DefaultConfigurationCreatesOnlyTheThreeRoles(string environment)
    {
        await using var fixture = await BootstrapFixture.CreateAsync(environment);

        await fixture.InitializeAsync();
        await fixture.InitializeAsync();

        using var scope = fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(Roller.TumRoller.OrderBy(name => name, StringComparer.Ordinal),
            await db.Roles.Select(role => role.Name!).OrderBy(name => name).ToArrayAsync(Ct));
        Assert.Empty(await db.Users.ToListAsync(Ct));
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public async Task EnabledDemoWithCredentialsDoesNotCreateAnAccountOutsideDevelopment(string environment)
    {
        await using var fixture = await BootstrapFixture.CreateAsync(environment, DemoConfiguration());

        await fixture.InitializeAsync();

        using var scope = fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(3, await db.Roles.CountAsync(Ct));
        Assert.Equal(0, await db.Users.CountAsync(Ct));
    }

    [Fact]
    public async Task ExplicitDevelopmentDemoHashesItsShortPasswordWithoutWeakeningNormalRegistration()
    {
        var settings = DemoConfiguration();
        await using var fixture = await BootstrapFixture.CreateAsync("Development", settings);

        await fixture.InitializeAsync();

        using var scope = fixture.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var demo = await users.FindByNameAsync(settings["DemoAdmin:StudentNumber"]!);
        Assert.NotNull(demo);
        Assert.True(demo.GelistirmeDemoHesabi);
        Assert.True(demo.LockoutEnabled);
        Assert.True(await users.IsInRoleAsync(demo, Roller.Admin));
        Assert.False(await users.IsInRoleAsync(demo, Roller.Uye));
        Assert.False(string.IsNullOrEmpty(demo.PasswordHash));
        Assert.NotEqual(settings["DemoAdmin:Password"], demo.PasswordHash);
        Assert.NotEqual(PasswordVerificationResult.Failed,
            users.PasswordHasher.VerifyHashedPassword(demo, demo.PasswordHash!, settings["DemoAdmin:Password"]!));

        var normal = new ApplicationUser { UserName = GeneratedUserName(), Email = GeneratedEmail() };
        var rejected = await users.CreateAsync(normal, settings["DemoAdmin:Password"]!);
        Assert.False(rejected.Succeeded);
        Assert.Contains(rejected.Errors, error => error.Code == "PasswordTooShort");
        var policy = scope.ServiceProvider.GetRequiredService<IOptions<IdentityOptions>>().Value.Password;
        Assert.Equal(10, policy.RequiredLength);
        Assert.True(policy.RequireUppercase && policy.RequireLowercase && policy.RequireDigit && policy.RequireNonAlphanumeric);
        Assert.Equal(4, policy.RequiredUniqueChars);
        Assert.Equal(1, await db.Users.CountAsync(Ct));
    }

    [Theory]
    [InlineData("DemoAdmin:StudentNumber", null)]
    [InlineData("DemoAdmin:StudentNumber", " ")]
    [InlineData("DemoAdmin:Password", null)]
    [InlineData("DemoAdmin:Password", "")]
    public async Task MissingDemoSettingsFailClosedWithoutCreatingAUser(string key, string? missingValue)
    {
        var settings = DemoConfiguration();
        settings[key] = missingValue;
        await using var fixture = await BootstrapFixture.CreateAsync("Development", settings);

        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.InitializeAsync());

        using var scope = fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(3, await db.Roles.CountAsync(Ct));
        Assert.Empty(await db.Users.ToListAsync(Ct));
    }

    [Fact]
    public async Task DemoNameCollisionNeverPromotesOrOverwritesANormalAccount()
    {
        var settings = DemoConfiguration();
        await using var fixture = await BootstrapFixture.CreateAsync("Development", settings);
        var password = GeneratedStrongPassword();
        string originalId;
        string? originalHash;
        string? originalStamp;
        using (var scope = fixture.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = new ApplicationUser
            {
                UserName = settings["DemoAdmin:StudentNumber"], Email = GeneratedEmail()
            };
            Assert.True((await users.CreateAsync(user, password)).Succeeded);
            originalId = user.Id;
            originalHash = user.PasswordHash;
            originalStamp = user.SecurityStamp;
        }

        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.InitializeAsync());

        using (var scope = fixture.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var user = await users.FindByIdAsync(originalId);
            Assert.NotNull(user);
            Assert.False(user.GelistirmeDemoHesabi);
            Assert.Equal(originalHash, user.PasswordHash);
            Assert.Equal(originalStamp, user.SecurityStamp);
            Assert.False(await users.IsInRoleAsync(user, Roller.Admin));
            Assert.NotEqual(PasswordVerificationResult.Failed,
                users.PasswordHasher.VerifyHashedPassword(user, user.PasswordHash!, password));
            Assert.Equal(PasswordVerificationResult.Failed,
                users.PasswordHasher.VerifyHashedPassword(user, user.PasswordHash!, settings["DemoAdmin:Password"]!));
            Assert.Equal(1, await db.Users.CountAsync(Ct));
        }
    }

    [Fact]
    public async Task ASecondStartupDoesNotDuplicateOrResetAnExistingDemoAccount()
    {
        var settings = DemoConfiguration();
        var originalPassword = settings["DemoAdmin:Password"]!;
        await using var fixture = await BootstrapFixture.CreateAsync("Development", settings);
        await fixture.InitializeAsync();
        string originalId;
        string? originalHash;
        string? originalStamp;
        using (var scope = fixture.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await users.FindByNameAsync(settings["DemoAdmin:StudentNumber"]!);
            Assert.NotNull(user);
            originalId = user.Id;
            originalHash = user.PasswordHash;
            originalStamp = user.SecurityStamp;
        }
        // Yeni başlangıç ayarı kayıtlı demo hesabının parolasını sıfırlayamaz.
        var replacementPassword = originalPassword + GeneratedShortPassword();
        fixture.Configuration["DemoAdmin:Password"] = replacementPassword;

        await fixture.InitializeAsync();

        using (var scope = fixture.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var user = await users.FindByIdAsync(originalId);
            Assert.NotNull(user);
            Assert.Equal(originalHash, user.PasswordHash);
            Assert.Equal(originalStamp, user.SecurityStamp);
            Assert.True(user.GelistirmeDemoHesabi);
            Assert.True(await users.IsInRoleAsync(user, Roller.Admin));
            Assert.NotEqual(PasswordVerificationResult.Failed,
                users.PasswordHasher.VerifyHashedPassword(user, user.PasswordHash!, originalPassword));
            Assert.Equal(PasswordVerificationResult.Failed,
                users.PasswordHasher.VerifyHashedPassword(user, user.PasswordHash!, replacementPassword));
            Assert.Equal(1, await db.Users.CountAsync(Ct));
            Assert.Equal(3, await db.Roles.CountAsync(Ct));
            Assert.Equal(1, await db.UserRoles.CountAsync(Ct));
        }
    }

    [Theory]
    [InlineData("Development", "127.0.0.1", "localhost", true)]
    [InlineData("Development", "::1", "[::1]", true)]
    [InlineData("Development", "127.0.0.1", "127.0.0.1", true)]
    [InlineData("Production", "127.0.0.1", "localhost", false)]
    [InlineData("Development", "192.0.2.10", "localhost", false)]
    [InlineData("Development", "127.0.0.1", "example.invalid", false)]
    [InlineData("Development", null, "localhost", false)]
    public async Task DemoAccessRequiresDevelopmentAndALoopbackRequestAndHost(
        string environment, string? remoteAddress, string host, bool expected)
    {
        await using var fixture = await BootstrapFixture.CreateAsync(environment);
        using var scope = fixture.Services.CreateScope();
        var accessor = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
        accessor.HttpContext = new DefaultHttpContext();
        accessor.HttpContext.Request.Host = new HostString(host);
        accessor.HttpContext.Connection.RemoteIpAddress = remoteAddress is null ? null : IPAddress.Parse(remoteAddress);
        var access = scope.ServiceProvider.GetRequiredService<LocalDemoAccess>();

        Assert.Equal(expected, access.DemoIcinYerelOrtam);
        Assert.Equal(expected, access.IzinliMi(new ApplicationUser { GelistirmeDemoHesabi = true }));
        Assert.True(access.IzinliMi(new ApplicationUser()));
    }

    private static Dictionary<string, string?> DemoConfiguration() => new()
    {
        ["DemoAdmin:Enabled"] = "true",
        ["DemoAdmin:StudentNumber"] = GeneratedUserName(),
        ["DemoAdmin:Password"] = GeneratedShortPassword()
    };

    private static string GeneratedUserName() => "test-" + Guid.NewGuid().ToString("N");
    private static string GeneratedEmail() => GeneratedUserName() + "@example.invalid";
    private static string GeneratedShortPassword() => Convert.ToHexString(RandomNumberGenerator.GetBytes(2));
    private static string GeneratedStrongPassword() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16)) + "!aA9";

    // Yalnız RAM'deki test ayarları ve SQLite kullanılır; User Secrets okunmaz.
    private sealed class BootstrapFixture : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly IHostEnvironment _environment;
        public ServiceProvider Services { get; }
        public IConfigurationRoot Configuration { get; }

        private BootstrapFixture(SqliteConnection connection, ServiceProvider services,
            IHostEnvironment environment, IConfigurationRoot configuration)
        {
            _connection = connection;
            Services = services;
            _environment = environment;
            Configuration = configuration;
        }

        public static async Task<BootstrapFixture> CreateAsync(string environment,
            Dictionary<string, string?>? settings = null)
        {
            var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True;Pooling=False");
            await connection.OpenAsync(Ct);
            var host = new TestEnvironment { EnvironmentName = environment };
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(settings ?? new Dictionary<string, string?>()).Build();
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<IHostEnvironment>(host);
            services.AddSingleton<IConfiguration>(configuration);
            services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());
            services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection));
            services.AddVetsystemIdentity(host);
            var provider = services.BuildServiceProvider(validateScopes: true);
            var fixture = new BootstrapFixture(connection, provider, host, configuration);
            using var scope = provider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await db.Database.EnsureCreatedAsync(Ct);
            return fixture;
        }

        public Task InitializeAsync() => IdentityBootstrapper.InitializeAsync(
            Services, _environment, Configuration, Ct);

        public async ValueTask DisposeAsync()
        {
            await Services.DisposeAsync();
            (Configuration as IDisposable)?.Dispose();
            await _connection.DisposeAsync();
        }
    }

    private sealed class TestEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = typeof(IdentityBootstrapTests).Assembly.GetName().Name!;
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}

using System.Net;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Vetsystem.Data;
using Vetsystem.Models.Identity;
using Vetsystem.Security;
using Xunit;

namespace Vetsystem.Tests;

// Gerçek Identity/cookie/antiforgery hattı; test auth şeması veya giriş arka kapısı yok.
internal sealed class IdentityTestHost : WebApplicationFactory<Program>
{
    private readonly string _environment;
    private readonly bool _ownsDirectory;
    private readonly string _directory;
    private readonly IDataProtectionProvider _protection;
    private readonly TimeProvider? _timeProvider;
    public string DatabasePath { get; }
    public string ConnectionString => new SqliteConnectionStringBuilder
    {
        DataSource = DatabasePath, ForeignKeys = true, Pooling = false
    }.ToString();
    public string GeneratedPassword { get; } =
        Convert.ToHexString(RandomNumberGenerator.GetBytes(16)) + "!aA9";

    public IdentityTestHost(string environment = "Production",
        string? databasePath = null, IDataProtectionProvider? protection = null,
        TimeProvider? timeProvider = null)
    {
        _environment = environment;
        _timeProvider = timeProvider;
        _ownsDirectory = databasePath is null;
        _directory = databasePath is null
            ? Path.Combine(Path.GetTempPath(), "vetsystem-identity-" + Guid.NewGuid().ToString("N"))
            : Path.GetDirectoryName(databasePath)!;
        Directory.CreateDirectory(_directory);
        DatabasePath = databasePath ?? Path.Combine(_directory, "identity-test.db");
        _protection = protection ?? new EphemeralDataProtectionProvider();
    }

    public ApplicationDbContext Database() => new(
        new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(ConnectionString).Options);

    public async Task InitializeDatabaseAsync(CancellationToken cancellationToken)
    {
        // Program'ın rol başlangıcından ÖNCE yalnız bu geçici şema hazırlanır.
        await using var db = Database();
        await db.Database.MigrateAsync(cancellationToken);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(_environment);
        builder.UseContentRoot(FindProjectRoot());
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = ConnectionString,
                ["DemoAdmin:Enabled"] = "false"
            }));
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
            services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(ConnectionString));
            services.RemoveAll<IDataProtectionProvider>();
            services.AddSingleton(_protection);
            if (_timeProvider is not null)
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton(_timeProvider);
            }
            services.AddSingleton<IStartupFilter, LoopbackRequests>();
        });
    }

    public HttpClient NewClient() => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false,
        HandleCookies = true
    });

    public async Task<TestAccount> CreateAccountAsync(string role,
        CancellationToken cancellationToken, bool demo = false, string? userName = null)
    {
        using var scope = Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        if (!await roles.RoleExistsAsync(role))
            Assert.True((await roles.CreateAsync(new IdentityRole(role))).Succeeded);
        var name = userName ?? "test-" + Guid.NewGuid().ToString("N") + "@example.invalid";
        var user = new ApplicationUser
        {
            UserName = name, Email = name.Contains('@') ? name : name + "@example.invalid",
            PhoneNumber = "05000000000", GelistirmeDemoHesabi = demo
        };
        var result = await users.CreateAsync(user, GeneratedPassword);
        Assert.True(result.Succeeded, "Geçici test kullanıcısı oluşturulamadı.");
        Assert.True((await users.AddToRoleAsync(user, role)).Succeeded);
        cancellationToken.ThrowIfCancellationRequested();
        return new TestAccount(user.Id, name, GeneratedPassword);
    }

    public static async Task<HttpResponseMessage> FormPostAsync(HttpClient client,
        string action, IEnumerable<KeyValuePair<string, string>> values,
        CancellationToken cancellationToken, string? form = null)
    {
        using var get = await client.GetAsync(form ?? action, cancellationToken);
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        var html = await get.Content.ReadAsStringAsync(cancellationToken);
        var token = Regex.Match(html,
            "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        Assert.False(string.IsNullOrEmpty(token), "Form antiforgery alanı üretmedi.");
        var fields = values.Concat(new[]
        {
            new KeyValuePair<string, string>("__RequestVerificationToken", WebUtility.HtmlDecode(token))
        }).ToList();
        foreach (Match m in Regex.Matches(html, "name=\"__Invariant\"[^>]*value=\"([^\"]+)\""))
            fields.Add(new("__Invariant", WebUtility.HtmlDecode(m.Groups[1].Value)));
        return await client.PostAsync(action, new FormUrlEncodedContent(fields), cancellationToken);
    }

    public static Task<HttpResponseMessage> LoginAsync(HttpClient client, TestAccount user,
        CancellationToken cancellationToken, string? password = null, string? returnUrl = null) =>
        FormPostAsync(client, "/Hesap/Giris", new Dictionary<string, string>
        {
            ["KullaniciAdi"] = user.Name,
            ["Parola"] = password ?? user.Password,
            ["BeniHatirla"] = "false",
            ["ReturnUrl"] = returnUrl ?? ""
        }, cancellationToken);

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        if (_ownsDirectory && Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    private static string FindProjectRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory);
             directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "Vetsystem.csproj")))
                return directory.FullName;
        throw new DirectoryNotFoundException("Test için Vetsystem.csproj bulunamadı.");
    }

    private sealed class LoopbackRequests : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, following) =>
            {
                context.Connection.RemoteIpAddress = IPAddress.Loopback;
                return following(context);
            });
            next(app);
        };
    }
}

internal sealed record TestAccount(string Id, string Name, string Password);

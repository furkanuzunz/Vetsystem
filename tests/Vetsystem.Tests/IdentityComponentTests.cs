using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Vetsystem.Data;
using Vetsystem.Models;
using Vetsystem.Models.Entities;
using Vetsystem.Models.Identity;
using Vetsystem.Models.InputModels;
using Vetsystem.Security;
using Vetsystem.Services;
using Xunit;

namespace Vetsystem.Tests;

// Eski Development filtresi kaldırılmadan önce de koşabilen güvenlik bileşenleri.
public class IdentityComponentTests : IAsyncLifetime
{
    private readonly SqliteConnection _connection =
        new("Data Source=:memory:;Foreign Keys=True");
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private ApplicationDbContext Context() => new(
        new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_connection).Options);

    public async ValueTask InitializeAsync()
    {
        await _connection.OpenAsync(Ct);
        await using var context = Context();
        await context.Database.MigrateAsync(Ct);
    }

    public async ValueTask DisposeAsync() => await _connection.DisposeAsync();

    [Fact]
    public void UnauthenticatedOrSubjectlessClaimsCannotImpersonateAnAdmin()
    {
        var context = new DefaultHttpContext();
        context.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "fake-user"),
            new Claim(ClaimTypes.Role, Roller.Admin)
        }));
        var actor = new IstekKullanicisi(new HttpContextAccessor { HttpContext = context });
        Assert.False(actor.KimligiDogrulanmis);
        Assert.Null(actor.KullaniciId);
        Assert.False(actor.RolundeMi(Roller.Admin));
        context.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.Role, Roller.Admin)
        }, "test"));
        Assert.Null(actor.KullaniciId);
        Assert.False(actor.RolundeMi(Roller.Admin));
    }

    [Fact]
    public async Task MemberQueriesAndWritesAreLimitedToTheirOwnerAndPets()
    {
        await using var db = Context();
        var (ownerA, ownerB, petA, petB) = await OwnersAndPets(db);
        var service = Records(db, new Actor("member-a", Roller.Uye));
        Assert.Single(await service.SahipleriListeleAsync(null, Ct));
        Assert.Single(await service.SahipSecenekleriAsync(Ct));
        Assert.Single(await service.HayvanlariListeleAsync(null, Ct));
        Assert.NotNull(await service.SahipGetirAsync(ownerA, Ct));
        Assert.Null(await service.SahipGetirAsync(ownerB, Ct));
        Assert.NotNull(await service.HayvanGetirAsync(petA, Ct));
        Assert.Null(await service.HayvanGetirAsync(petB, Ct));
        Assert.False((await service.HayvanKaydetAsync(null, PetInput(ownerB), Ct)).Basarili);
        Assert.False((await service.HayvanKaydetAsync(petB, PetInput(ownerA), Ct)).Basarili);
        Assert.False((await service.HayvanSilAsync(petB, Ct)).Basarili);
        Assert.False((await service.SahipKaydetAsync(ownerB, OwnerInput(), Ct)).Basarili);
        Assert.False((await service.SahipSilAsync(ownerB, Ct)).Basarili);
        Assert.Equal(2, await db.EvcilHayvanlar.CountAsync(Ct));
        Assert.Equal("Diğer dost", (await db.EvcilHayvanlar.SingleAsync(p => p.Id == petB, Ct)).Ad);
        Assert.Equal("Diğer sahip", (await db.HayvanSahipleri.SingleAsync(p => p.Id == ownerB, Ct)).Ad);
    }

    [Fact]
    public async Task MemberMayEditTheirPetButCannotTransferItToAnotherOwner()
    {
        await using var db = Context();
        var (ownerA, ownerB, petA, _) = await OwnersAndPets(db);
        var service = Records(db, new Actor("member-a", Roller.Uye));
        var denied = await service.HayvanKaydetAsync(petA, PetInput(ownerB), Ct);
        Assert.False(denied.Basarili);
        var input = PetInput(ownerA); input.Ad = "Güncel kendi dostu";
        Assert.True((await service.HayvanKaydetAsync(petA, input, Ct)).Basarili);
        Assert.Equal(ownerA, (await db.EvcilHayvanlar.SingleAsync(p => p.Id == petA, Ct)).HayvanSahibiId);
    }

    [Fact]
    public async Task NewMemberOwnerProfileIsBoundToTrustedCurrentSubjectOnly()
    {
        await using var db = Context();
        db.Users.Add(new ApplicationUser { Id = "fresh-member", UserName = "fresh@example.invalid" });
        await db.SaveChangesAsync(Ct);
        var service = Records(db, new Actor("fresh-member", Roller.Uye));
        var created = await service.SahipKaydetAsync(null, OwnerInput(), Ct);
        Assert.True(created.Basarili);
        Assert.Equal("fresh-member", (await db.HayvanSahipleri.SingleAsync(Ct)).ApplicationUserId);
        Assert.False((await service.SahipKaydetAsync(null, OwnerInput(), Ct)).Basarili);
        Assert.Single(await db.HayvanSahipleri.ToListAsync(Ct));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", "Admin")]
    [InlineData("unknown-subject", "UnknownRole")]
    public async Task MissingIdentityOrKnownRoleFailsClosed(string? id, string? role)
    {
        await using var db = Context();
        var (_, ownerB, _, petB) = await OwnersAndPets(db);
        var service = Records(db, new Actor(id, role));
        Assert.Empty(await service.SahipleriListeleAsync(null, Ct));
        Assert.Empty(await service.HayvanlariListeleAsync(null, Ct));
        Assert.Null(await service.SahipGetirAsync(ownerB, Ct));
        Assert.Null(await service.HayvanGetirAsync(petB, Ct));
        Assert.False((await service.HayvanSilAsync(petB, Ct)).Basarili);
        Assert.False((await service.SahipKaydetAsync(null, OwnerInput(), Ct)).Basarili);
    }

    [Fact]
    public async Task VeterinarianCannotReadUnscopedOwnerOrPetRecords()
    {
        await using var db = Context();
        var (_, ownerB, _, petB) = await OwnersAndPets(db);
        var service = Records(db, new Actor("member-a", Roller.Veteriner));
        Assert.Empty(await service.SahipleriListeleAsync(null, Ct));
        Assert.Empty(await service.HayvanlariListeleAsync(null, Ct));
        Assert.Null(await service.SahipGetirAsync(ownerB, Ct));
        Assert.Null(await service.HayvanGetirAsync(petB, Ct));
    }

    [Fact]
    public async Task AdminRetainsExistingOwnerAndPetManagementCapabilities()
    {
        await using var db = Context();
        var (ownerA, ownerB, petA, petB) = await OwnersAndPets(db);
        var service = Records(db, new Actor("trusted-admin", Roller.Admin));
        Assert.Equal(2, (await service.HayvanlariListeleAsync(null, Ct)).Count);
        Assert.Equal(2, (await service.SahipleriListeleAsync(null, Ct)).Count);
        Assert.NotNull(await service.HayvanGetirAsync(petA, Ct));
        Assert.NotNull(await service.HayvanGetirAsync(petB, Ct));
        Assert.True((await service.HayvanKaydetAsync(petA, PetInput(ownerB), Ct)).Basarili);
        Assert.Equal(ownerB, (await db.EvcilHayvanlar.SingleAsync(p => p.Id == petA, Ct)).HayvanSahibiId);
        Assert.NotEqual(ownerA, ownerB);
    }

    [Fact]
    public async Task VeterinarianProfileAndAvailabilityAreScopedAndAdminFieldsStayUnchanged()
    {
        await using var db = Context();
        var seed = await Vets(db);
        var service = VetsService(db, new Actor("vet-a", Roller.Veteriner));
        Assert.Single(await service.ListeleAsync(null, Ct));
        Assert.NotNull(await service.GetirAsync(seed.VetA, Ct));
        Assert.Null(await service.GetirAsync(seed.VetB, Ct));
        var profile = VetInput(seed.OtherClinic); profile.Aktif = false;
        profile.Ad = "Kendi güncel adı";
        Assert.True((await service.KaydetAsync(seed.VetA, profile, Ct)).Basarili);
        var saved = await db.Veterinerler.SingleAsync(v => v.Id == seed.VetA, Ct);
        Assert.Equal(seed.Clinic, saved.KlinikId); Assert.True(saved.Aktif);
        Assert.False((await service.KaydetAsync(null, VetInput(seed.Clinic), Ct)).Basarili);
        Assert.False((await service.SilAsync(seed.VetA, Ct)).Basarili);
        Assert.False((await service.AtamalariKaydetAsync(seed.VetA, new(), Ct)).Basarili);
        Assert.True((await service.MusaitlikKaydetAsync(seed.VetA, null, Interval(), Ct)).Basarili);
        Assert.False((await service.MusaitlikKaydetAsync(seed.VetB, null, Interval(), Ct)).Basarili);
        Assert.Single(await db.VeterinerMusaitlikleri.ToListAsync(Ct));
    }

    [Fact]
    public async Task VetCannotChangeOrDeleteAnotherVetsExistingInterval()
    {
        await using var db = Context();
        var seed = await Vets(db);
        var raw = new VeterinerYonetimService(db);
        var created = await raw.MusaitlikKaydetAsync(seed.VetB, null, Interval(), Ct);
        Assert.True(created.Basarili);
        var service = VetsService(db, new Actor("vet-a", Roller.Veteriner));
        Assert.Null(await service.MusaitlikGetirAsync(created.Id!.Value, Ct));
        Assert.False((await service.MusaitlikKaydetAsync(seed.VetB, created.Id, Interval(), Ct)).Basarili);
        Assert.False((await service.MusaitlikSilAsync(created.Id.Value, Ct)).Basarili);
        Assert.Equal(seed.VetB, (await db.VeterinerMusaitlikleri.SingleAsync(Ct)).VeterinerId);
    }

    [Fact]
    public async Task ClinicAndServiceQueriesAreReadOnlyAndScopedForVeterinarians()
    {
        await using var db = Context();
        var seed = await Vets(db);
        var service = new YetkiliKlinikYonetimService(db,
            new KlinikYonetimService(db), new Actor("vet-a", Roller.Veteriner));
        Assert.Equal(seed.Clinic, (await service.KlinikGetirAsync(Ct))!.Id);
        Assert.Single(await service.HizmetleriListeleAsync(null, Ct));
        Assert.NotNull(await service.HizmetGetirAsync(seed.Service, Ct));
        Assert.Null(await service.HizmetGetirAsync(seed.OtherService, Ct));
        Assert.False((await service.KlinikKaydetAsync(ClinicInput(), Ct)).Basarili);
        Assert.False((await service.SaatleriKaydetAsync(seed.Clinic, Week(), Ct)).Basarili);
        Assert.False((await service.HizmetSilAsync(seed.Service, Ct)).Basarili);
        Assert.False((await service.HizmetKaydetAsync(null, ServiceInput(seed.Clinic), Ct)).Basarili);
    }

    [Fact]
    public async Task DailyPlanCannotRevealAnotherVetOrForeignClinicService()
    {
        await using var db = Context(); var seed = await Vets(db);
        var service = VetsService(db, new Actor("vet-a", Roller.Veteriner));
        var monday = new DateOnly(2026, 12, 7);
        Assert.NotNull(await service.GunlukPlanGetirAsync(seed.VetA, monday, seed.Service, Ct));
        Assert.Null(await service.GunlukPlanGetirAsync(seed.VetB, monday, null, Ct));
        Assert.Null(await service.GunlukPlanGetirAsync(seed.VetA, monday, seed.OtherService, Ct));
    }

    [Fact]
    public async Task OwnerAndVetAccountLinksAreUniqueAndRestrictUserDeletion()
    {
        await using var db = Context(); await OwnersAndPets(db);
        // İzlenen bire bir ilişki EF tarafından taşınmasın; gerçek UNIQUE kuralını sınarız.
        db.ChangeTracker.Clear();
        db.HayvanSahipleri.Add(new HayvanSahibi
        { Ad = "Tekrar", Soyad = "Profil", Telefon = "05000000000", ApplicationUserId = "member-a" });
        var duplicate = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));
        Assert.Equal(19, Assert.IsType<SqliteException>(duplicate.InnerException).SqliteErrorCode);
        db.ChangeTracker.Clear();
        // ExecuteDelete, istemci ilişki düzeltmesini atlayarak doğrudan FK kısıtına gider.
        var restricted = await Assert.ThrowsAsync<SqliteException>(() =>
            db.Users.Where(u => u.Id == "member-a").ExecuteDeleteAsync(Ct));
        Assert.Equal(19, restricted.SqliteErrorCode);
        Assert.True(await db.Users.AnyAsync(u => u.Id == "member-a", Ct));
        Assert.Equal(1, await db.HayvanSahipleri.CountAsync(o => o.ApplicationUserId == "member-a", Ct));
    }

    [Fact]
    public async Task VetAccountLinkIsUniqueAndCannotBeOrphanedByUserDeletion()
    {
        await using var db = Context(); var seed = await Vets(db);
        db.ChangeTracker.Clear();
        db.Veterinerler.Add(new Veteriner
        {
            Ad = "İkinci", Soyad = "Bağ", Telefon = "05000000000",
            KlinikId = seed.Clinic, ApplicationUserId = "vet-a"
        });
        var duplicate = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));
        Assert.Equal(19, Assert.IsType<SqliteException>(duplicate.InnerException).SqliteErrorCode);
        db.ChangeTracker.Clear();
        var restricted = await Assert.ThrowsAsync<SqliteException>(() =>
            db.Users.Where(u => u.Id == "vet-a").ExecuteDeleteAsync(Ct));
        Assert.Equal(19, restricted.SqliteErrorCode);
        Assert.True(await db.Users.AnyAsync(u => u.Id == "vet-a", Ct));
        Assert.Equal(1, await db.Veterinerler.CountAsync(v => v.ApplicationUserId == "vet-a", Ct));
    }

    [Fact]
    public async Task IdentityOptionsAndPoliciesUseStrongPasswordsAndFailClosedRoles()
    {
        var environment = new EnvironmentStub("Production");
        var services = new ServiceCollection();
        services.AddLogging(); services.AddSingleton<IHostEnvironment>(environment);
        services.AddDbContext<ApplicationDbContext>(o => o.UseSqlite(_connection));
        services.AddVetsystemIdentity(environment);
        await using var provider = services.BuildServiceProvider();
        var settings = provider.GetRequiredService<IOptions<IdentityOptions>>().Value;
        Assert.Equal(10, settings.Password.RequiredLength);
        Assert.True(settings.Password.RequireDigit);
        Assert.True(settings.Password.RequireLowercase);
        Assert.True(settings.Password.RequireUppercase);
        Assert.True(settings.Password.RequireNonAlphanumeric);
        Assert.Equal(5, settings.Lockout.MaxFailedAccessAttempts);
        Assert.Equal(TimeSpan.FromMinutes(15), settings.Lockout.DefaultLockoutTimeSpan);
        Assert.Equal(TimeSpan.Zero, provider.GetRequiredService<IOptions<SecurityStampValidatorOptions>>()
            .Value.ValidationInterval);
        var cookie = provider.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(IdentityConstants.ApplicationScheme);
        Assert.True(cookie.Cookie.HttpOnly);
        Assert.Equal(CookieSecurePolicy.Always, cookie.Cookie.SecurePolicy);
        Assert.Equal(SameSiteMode.Lax, cookie.Cookie.SameSite);
        using var scope = provider.CreateScope();
        var authorization = scope.ServiceProvider.GetRequiredService<IAuthorizationService>();
        var anonymous = new ClaimsPrincipal(new ClaimsIdentity());
        foreach (var policy in new[] { YetkiPolitikalari.UyeKayitlari,
                     YetkiPolitikalari.HekimIslemleri, YetkiPolitikalari.KlinikIslemleri })
        {
            Assert.False((await authorization.AuthorizeAsync(anonymous, null, policy)).Succeeded);
            Assert.True((await authorization.AuthorizeAsync(Principal(Roller.Admin), null, policy)).Succeeded);
        }
        Assert.True((await authorization.AuthorizeAsync(Principal(Roller.Uye), null,
            YetkiPolitikalari.UyeKayitlari)).Succeeded);
        Assert.False((await authorization.AuthorizeAsync(Principal(Roller.Uye), null,
            YetkiPolitikalari.HekimIslemleri)).Succeeded);
        Assert.False((await authorization.AuthorizeAsync(Principal(Roller.Veteriner), null,
            YetkiPolitikalari.UyeKayitlari)).Succeeded);
    }

    [Theory]
    [InlineData("Development", "127.0.0.1", "localhost", true)]
    [InlineData("Development", "::1", "[::1]", true)]
    [InlineData("Production", "127.0.0.1", "localhost", false)]
    [InlineData("Staging", "127.0.0.1", "localhost", false)]
    [InlineData("Development", "192.0.2.10", "localhost", false)]
    [InlineData("Development", "127.0.0.1", "example.invalid", false)]
    public void DevelopmentDemoRequiresBothLocalConnectionAndLocalHost(
        string environment, string remote, string host, bool allowed)
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse(remote);
        context.Request.Host = new HostString(host);
        var access = new LocalDemoAccess(new EnvironmentStub(environment),
            new HttpContextAccessor { HttpContext = context });
        Assert.Equal(allowed, access.IzinliMi(new ApplicationUser { GelistirmeDemoHesabi = true }));
        Assert.True(access.IzinliMi(new ApplicationUser()));
    }

    private static YetkiliKlinikKayitService Records(ApplicationDbContext db, Actor actor) =>
        new(db, new KlinikKayitService(db), actor);
    private static YetkiliVeterinerYonetimService VetsService(ApplicationDbContext db, Actor actor) =>
        new(db, new VeterinerYonetimService(db), actor);
    private static ClaimsPrincipal Principal(string role) => new(new ClaimsIdentity(new[]
    {
        new Claim(ClaimTypes.NameIdentifier, "trusted-component-user"),
        new Claim(ClaimTypes.Role, role)
    }, "component-test"));
    private static HayvanSahibiInputModel OwnerInput() => new()
        { Ad = "Örnek", Soyad = "Profil", Telefon = "05000000000" };
    private static EvcilHayvanInputModel PetInput(int owner) => new()
        { Ad = "Kendi dostu", Tur = "Kedi", Kilo = 4, HayvanSahibiId = owner };
    private static KlinikInputModel ClinicInput() => new()
        { Ad = "Test Kliniği", Adres = "Kurgusal adres", Telefon = "05000000000" };
    private static VeterinerInputModel VetInput(int clinic) => new()
        { Ad = "Örnek", Soyad = "Hekim", Telefon = "05000000000", KlinikId = clinic, Aktif = true };
    private static HizmetInputModel ServiceInput(int clinic) => new()
        { Ad = "Deneme muayenesi", KlinikId = clinic, SureDakika = 30, Ucret = 10m, Aktif = true };
    private static MusaitlikInputModel Interval() => new()
        { Gun = DayOfWeek.Monday, BaslangicSaati = new(9, 0), BitisSaati = new(12, 0) };
    private static HaftalikCalismaInputModel Week() => new()
    {
        Gunler = HaftaGunleri.Sira.Select(g => new CalismaGunuInputModel
        { Gun = g, Kapali = g != DayOfWeek.Monday,
          AcilisSaati = g == DayOfWeek.Monday ? new TimeOnly(9, 0) : null,
          KapanisSaati = g == DayOfWeek.Monday ? new TimeOnly(18, 0) : null }).ToList()
    };

    private static async Task<(int OwnerA, int OwnerB, int PetA, int PetB)> OwnersAndPets(ApplicationDbContext db)
    {
        db.Users.AddRange(new ApplicationUser { Id = "member-a", UserName = "a@example.invalid" },
            new ApplicationUser { Id = "member-b", UserName = "b@example.invalid" });
        var a = new HayvanSahibi { Ad = "Kendi sahip", Soyad = "Örnek", Telefon = "05000000000", ApplicationUserId = "member-a" };
        var b = new HayvanSahibi { Ad = "Diğer sahip", Soyad = "Örnek", Telefon = "05000000000", ApplicationUserId = "member-b" };
        var pa = new EvcilHayvan { Ad = "Kendi dost", Tur = "Kedi", Kilo = 4, HayvanSahibi = a };
        var pb = new EvcilHayvan { Ad = "Diğer dost", Tur = "Köpek", Kilo = 8, HayvanSahibi = b };
        db.EvcilHayvanlar.AddRange(pa, pb); await db.SaveChangesAsync(Ct);
        return (a.Id, b.Id, pa.Id, pb.Id);
    }

    private static async Task<VetSeed> Vets(ApplicationDbContext db)
    {
        db.Users.AddRange(new ApplicationUser { Id = "vet-a", UserName = "va@example.invalid" },
            new ApplicationUser { Id = "vet-b", UserName = "vb@example.invalid" });
        await db.SaveChangesAsync(Ct);
        var raw = new KlinikYonetimService(db);
        var clinic = (await raw.KlinikKaydetAsync(ClinicInput(), Ct)).Id!.Value;
        Assert.True((await raw.SaatleriKaydetAsync(clinic, Week(), Ct)).Basarili);
        var other = new Klinik { Ad = "Başka Klinik", Telefon = "05000000000", Adres = "Kurgusal" };
        db.Klinikler.Add(other); await db.SaveChangesAsync(Ct);
        var vetService = new VeterinerYonetimService(db);
        var va = (await vetService.KaydetAsync(null, VetInput(clinic), Ct)).Id!.Value;
        var vb = (await vetService.KaydetAsync(null, VetInput(clinic), Ct)).Id!.Value;
        (await db.Veterinerler.SingleAsync(v => v.Id == va, Ct)).ApplicationUserId = "vet-a";
        (await db.Veterinerler.SingleAsync(v => v.Id == vb, Ct)).ApplicationUserId = "vet-b";
        await db.SaveChangesAsync(Ct);
        var offered = (await raw.HizmetKaydetAsync(null, ServiceInput(clinic), Ct)).Id!.Value;
        var otherOffered = (await raw.HizmetKaydetAsync(null, ServiceInput(other.Id), Ct)).Id!.Value;
        return new VetSeed(clinic, other.Id, va, vb, offered, otherOffered);
    }

    private sealed record VetSeed(int Clinic, int OtherClinic, int VetA, int VetB,
        int Service, int OtherService);
    private sealed record Actor(string? KullaniciId, string? Role) : IIstekKullanicisi
    {
        public bool KimligiDogrulanmis => !string.IsNullOrEmpty(KullaniciId);
        public bool RolundeMi(string rol) => KimligiDogrulanmis && Role == rol;
    }
    private sealed class EnvironmentStub(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "Vetsystem.Tests";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}

using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Vetsystem.Models;
using Vetsystem.Models.Entities;
using Vetsystem.Models.InputModels;
using Vetsystem.Security;
using Vetsystem.Services;
using Xunit;

namespace Vetsystem.Tests;

public class IdentityAuthorizationHttpTests : IAsyncLifetime
{
    private readonly IdentityTestHost _host = new();
    private HttpClient _client = null!;
    private TestAccount _admin = null!, _memberA = null!, _memberB = null!;
    private TestAccount _vetA = null!, _vetB = null!;
    private int _ownerA, _ownerB, _petA, _petB, _clinic, _hekimA, _hekimB, _intervalB;
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await _host.InitializeDatabaseAsync(Ct); _client = _host.NewClient();
        _admin = await _host.CreateAccountAsync(Roller.Admin, Ct);
        _memberA = await _host.CreateAccountAsync(Roller.Uye, Ct);
        _memberB = await _host.CreateAccountAsync(Roller.Uye, Ct);
        _vetA = await _host.CreateAccountAsync(Roller.Veteriner, Ct);
        _vetB = await _host.CreateAccountAsync(Roller.Veteriner, Ct);
        await using var db = _host.Database();
        var a = new HayvanSahibi
        { Ad = "OwnerOneOnly", Soyad = "Örnek", Telefon = "05000000000", ApplicationUserId = _memberA.Id };
        var b = new HayvanSahibi
        { Ad = "OwnerTwoOnly", Soyad = "Örnek", Telefon = "05000000000", ApplicationUserId = _memberB.Id };
        var pa = new EvcilHayvan { Ad = "PetOneOnly", Tur = "Kedi", Kilo = 4, HayvanSahibi = a };
        var pb = new EvcilHayvan { Ad = "PetTwoOnly", Tur = "Köpek", Kilo = 6, HayvanSahibi = b };
        db.EvcilHayvanlar.AddRange(pa, pb); await db.SaveChangesAsync(Ct);
        _ownerA = a.Id; _ownerB = b.Id; _petA = pa.Id; _petB = pb.Id;
        var clinics = new KlinikYonetimService(db);
        var created = await clinics.KlinikKaydetAsync(new KlinikInputModel
        { Ad = "HTTP Yetki Kliniği", Telefon = "05000000000", Adres = "Kurgusal adres" }, Ct);
        Assert.True(created.Basarili); _clinic = created.Id!.Value;
        Assert.True((await clinics.SaatleriKaydetAsync(_clinic, Week(), Ct)).Basarili);
        var vets = new VeterinerYonetimService(db);
        var va = await vets.KaydetAsync(null, VetInput("VetOneOnly"), Ct);
        var vb = await vets.KaydetAsync(null, VetInput("VetTwoOnly"), Ct);
        Assert.True(va.Basarili); Assert.True(vb.Basarili);
        _hekimA = va.Id!.Value; _hekimB = vb.Id!.Value;
        (await db.Veterinerler.SingleAsync(v => v.Id == _hekimA, Ct)).ApplicationUserId = _vetA.Id;
        (await db.Veterinerler.SingleAsync(v => v.Id == _hekimB, Ct)).ApplicationUserId = _vetB.Id;
        await db.SaveChangesAsync(Ct);
        var interval = await vets.MusaitlikKaydetAsync(_hekimB, null,
            new MusaitlikInputModel { Gun = DayOfWeek.Monday,
                BaslangicSaati = new(13, 0), BitisSaati = new(17, 0) }, Ct);
        Assert.True(interval.Basarili); _intervalB = interval.Id!.Value;
    }

    public async ValueTask DisposeAsync()
    { _client.Dispose(); await _host.DisposeAsync(); }

    [Fact]
    public async Task MemberIndexesContainOnlyTheirOwnOwnerAndPet()
    {
        await Login(_memberA);
        var owners = await Html("/HayvanSahipleri");
        Assert.Contains("OwnerOneOnly", owners); Assert.DoesNotContain("OwnerTwoOnly", owners);
        var pets = await Html("/EvcilHayvanlar");
        Assert.Contains("PetOneOnly", pets); Assert.DoesNotContain("PetTwoOnly", pets);
        var options = await Html("/EvcilHayvanlar/Create");
        Assert.Contains("OwnerOneOnly", options); Assert.DoesNotContain("OwnerTwoOnly", options);
    }

    [Theory]
    [InlineData("Details")]
    [InlineData("Edit")]
    [InlineData("Delete")]
    public async Task ChangingPetOrOwnerIdCannotRevealAnotherMembersRecord(string action)
    {
        await Login(_memberA);
        using var pet = await _client.GetAsync($"/EvcilHayvanlar/{action}/{_petB}", Ct);
        using var owner = await _client.GetAsync($"/HayvanSahipleri/{action}/{_ownerB}", Ct);
        Assert.Equal(HttpStatusCode.NotFound, pet.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, owner.StatusCode);
        Assert.DoesNotContain("PetTwoOnly", await pet.Content.ReadAsStringAsync(Ct));
        Assert.DoesNotContain("OwnerTwoOnly", await owner.Content.ReadAsStringAsync(Ct));
    }

    [Theory]
    [InlineData("/EvcilHayvanlar/Details/2147483647")]
    [InlineData("/HayvanSahipleri/Details/2147483647")]
    public async Task UnknownRecordIdsReturn404WithoutRevealingAccountData(string path)
    {
        await Login(_memberA);
        using var response = await _client.GetAsync(path, Ct);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("Edit")]
    [InlineData("Delete")]
    public async Task ForgedPetPostCannotUpdateOrDeleteAnotherMembersRecord(string action)
    {
        await Login(_memberA);
        using var result = await IdentityTestHost.FormPostAsync(_client,
            $"/EvcilHayvanlar/{action}/{_petB}", PetForm(_ownerA), Ct,
            "/EvcilHayvanlar/Create");
        Assert.Equal(HttpStatusCode.NotFound, result.StatusCode);
        await using var db = _host.Database();
        var foreign = await db.EvcilHayvanlar.SingleAsync(p => p.Id == _petB, Ct);
        Assert.Equal("PetTwoOnly", foreign.Ad); Assert.Equal(_ownerB, foreign.HayvanSahibiId);
    }

    [Fact]
    public async Task MemberCannotCreatePetForSomeoneElseEvenWithValidAntiforgery()
    {
        await Login(_memberA);
        using var result = await IdentityTestHost.FormPostAsync(_client,
            "/EvcilHayvanlar/Create", PetForm(_ownerB), Ct);
        Assert.Equal(HttpStatusCode.NotFound, result.StatusCode);
        await using var db = _host.Database();
        Assert.Equal(2, await db.EvcilHayvanlar.CountAsync(Ct));
    }

    [Fact]
    public async Task OwnProfileEditIgnoresForgedAccountLinkAndOwnPetEditWorks()
    {
        await Login(_memberA);
        var owner = new Dictionary<string, string>
        {
            ["Ad"] = "OwnUpdated", ["Soyad"] = "Örnek", ["Telefon"] = "05000000000",
            ["ApplicationUserId"] = _memberB.Id, ["Id"] = _ownerB.ToString()
        };
        using var savedOwner = await IdentityTestHost.FormPostAsync(_client,
            $"/HayvanSahipleri/Edit/{_ownerA}", owner, Ct);
        Assert.Equal(HttpStatusCode.Redirect, savedOwner.StatusCode);
        var pet = PetForm(_ownerA); pet["Id"] = _petB.ToString();
        using var savedPet = await IdentityTestHost.FormPostAsync(_client,
            $"/EvcilHayvanlar/Edit/{_petA}", pet, Ct);
        Assert.Equal(HttpStatusCode.Redirect, savedPet.StatusCode);
        await using var db = _host.Database();
        Assert.Equal(_memberA.Id, (await db.HayvanSahipleri.SingleAsync(s => s.Id == _ownerA, Ct)).ApplicationUserId);
        Assert.Equal("OwnerTwoOnly", (await db.HayvanSahipleri.SingleAsync(s => s.Id == _ownerB, Ct)).Ad);
        Assert.Equal("UpdatedOwnPet", (await db.EvcilHayvanlar.SingleAsync(p => p.Id == _petA, Ct)).Ad);
        Assert.Equal("PetTwoOnly", (await db.EvcilHayvanlar.SingleAsync(p => p.Id == _petB, Ct)).Ad);
    }

    [Theory]
    [InlineData("/KlinikYonetimi")]
    [InlineData("/Hizmetler")]
    [InlineData("/Veterinerler")]
    [InlineData("/Uzmanliklar")]
    [InlineData("/KullaniciYonetimi")]
    public async Task MemberCannotUseAdminOrVeterinarianManagement(string path)
    {
        await Login(_memberA);
        using var response = await _client.GetAsync(path, Ct);
        AssertDenied(response);
    }

    [Theory]
    [InlineData("/KlinikYonetimi")]
    [InlineData("/Hizmetler")]
    [InlineData("/Veterinerler")]
    [InlineData("/Uzmanliklar")]
    [InlineData("/HayvanSahipleri")]
    [InlineData("/EvcilHayvanlar")]
    [InlineData("/KullaniciYonetimi")]
    public async Task AdminCanUseManagementInProduction(string path)
    {
        await Login(_admin);
        using var response = await _client.GetAsync(path, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task VeterinarianCanUseOwnProfileClinicAndWeeklyPlanOnly()
    {
        await Login(_vetA);
        var list = await Html("/Veterinerler");
        Assert.Contains("VetOneOnly", list); Assert.DoesNotContain("VetTwoOnly", list);
        using var own = await _client.GetAsync($"/Veterinerler/Details/{_hekimA}", Ct);
        Assert.Equal(HttpStatusCode.OK, own.StatusCode);
        using var foreign = await _client.GetAsync($"/Veterinerler/Details/{_hekimB}", Ct);
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        using var ownPlan = await _client.GetAsync($"/Musaitlikler/Index/{_hekimA}", Ct);
        Assert.Equal(HttpStatusCode.OK, ownPlan.StatusCode);
        using var foreignPlan = await _client.GetAsync($"/Musaitlikler/Index/{_hekimB}", Ct);
        Assert.Equal(HttpStatusCode.NotFound, foreignPlan.StatusCode);
        using var clinic = await _client.GetAsync("/KlinikYonetimi", Ct);
        Assert.Equal(HttpStatusCode.OK, clinic.StatusCode);
        using var hours = await _client.GetAsync($"/KlinikYonetimi/CalismaSaatleri/{_clinic}", Ct);
        AssertDenied(hours);
        using var owners = await _client.GetAsync("/HayvanSahipleri", Ct);
        AssertDenied(owners);
    }

    [Theory]
    [InlineData("Create")]
    [InlineData("Edit")]
    [InlineData("Delete")]
    public async Task VeterinarianCannotPostAnotherVetsAvailability(string action)
    {
        await Login(_vetA);
        var routeId = action == "Create" ? _hekimB : _intervalB;
        var values = new Dictionary<string, string>
        {
            ["Gun"] = "1", ["BaslangicSaati"] = "10:00", ["BitisSaati"] = "12:00",
            ["VeterinerId"] = _hekimA.ToString()
        };
        using var response = await IdentityTestHost.FormPostAsync(_client,
            $"/Musaitlikler/{action}/{routeId}", values, Ct,
            $"/Musaitlikler/Create/{_hekimA}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await using var db = _host.Database();
        var range = Assert.Single(await db.VeterinerMusaitlikleri.ToListAsync(Ct));
        Assert.Equal(_hekimB, range.VeterinerId); Assert.Equal(new TimeOnly(13, 0), range.BaslangicSaati);
    }

    [Fact]
    public async Task VeterinarianCannotChangeActiveFlagClinicOrAccountBindingThroughProfileForm()
    {
        await Login(_vetA);
        var values = new Dictionary<string, string>
        {
            ["Ad"] = "OwnVetUpdated", ["Soyad"] = "Örnek", ["Telefon"] = "05000000000",
            ["Aktif"] = "false", ["KlinikId"] = "999999", ["ApplicationUserId"] = _vetB.Id
        };
        using var response = await IdentityTestHost.FormPostAsync(_client,
            $"/Veterinerler/Edit/{_hekimA}", values, Ct);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        await using var db = _host.Database();
        var vet = await db.Veterinerler.SingleAsync(v => v.Id == _hekimA, Ct);
        Assert.True(vet.Aktif); Assert.Equal(_clinic, vet.KlinikId);
        Assert.Equal(_vetA.Id, vet.ApplicationUserId);
        Assert.Equal("OwnVetUpdated", vet.Ad);
    }

    [Fact]
    public async Task MemberCannotPostAdminRoleOrAccountLinks()
    {
        await Login(_memberA);
        using var response = await IdentityTestHost.FormPostAsync(_client,
            $"/KullaniciYonetimi/Edit/{_memberA.Id}", new Dictionary<string, string>
            {
                ["Rol"] = Roller.Admin, ["HayvanSahibiId"] = _ownerB.ToString(),
                ["VeterinerId"] = _hekimA.ToString()
            }, Ct, "/Hesap/Profil");
        AssertDenied(response);
        using var scope = _host.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<Vetsystem.Models.Identity.ApplicationUser>>();
        var user = await users.FindByIdAsync(_memberA.Id); Assert.NotNull(user);
        Assert.Equal(new[] { Roller.Uye }, await users.GetRolesAsync(user));
        await using var db = _host.Database();
        Assert.Equal(_memberA.Id, (await db.HayvanSahipleri.SingleAsync(s => s.Id == _ownerA, Ct)).ApplicationUserId);
    }

    [Fact]
    public async Task MemberCannotUseTheAdminServiceDirectlyToListLinkOrPromoteAccounts()
    {
        using var scope = _host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Vetsystem.Data.ApplicationDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<Vetsystem.Models.Identity.ApplicationUser>>();
        var service = new KullaniciYonetimService(db, users, new MemberActor(_memberA.Id));
        Assert.Empty(await service.ListeleAsync(Ct));
        Assert.Null(await service.GetirAsync(_memberB.Id, Ct));
        Assert.True((await service.KaydetAsync(_memberA.Id,
            new KullaniciYetkiInputModel { Rol = Roller.Admin, HayvanSahibiId = _ownerB }, Ct)).Bulunamadi);
        Assert.Equal(new[] { Roller.Uye }, await users.GetRolesAsync((await users.FindByIdAsync(_memberA.Id))!));
        Assert.Equal(_memberA.Id, (await db.HayvanSahipleri.SingleAsync(s => s.Id == _ownerA, Ct)).ApplicationUserId);
        Assert.Equal(_memberB.Id, (await db.HayvanSahipleri.SingleAsync(s => s.Id == _ownerB, Ct)).ApplicationUserId);
    }

    [Fact]
    public async Task AdminCannotTakeAProfileAlreadyLinkedToAnotherAccount()
    {
        await Login(_admin);
        using var response = await IdentityTestHost.FormPostAsync(_client,
            $"/KullaniciYonetimi/Edit/{_memberA.Id}", new Dictionary<string, string>
            {
                ["Rol"] = Roller.Uye, ["HayvanSahibiId"] = _ownerB.ToString()
            }, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var db = _host.Database();
        Assert.Equal(_memberA.Id, (await db.HayvanSahipleri.SingleAsync(s => s.Id == _ownerA, Ct)).ApplicationUserId);
        Assert.Equal(_memberB.Id, (await db.HayvanSahipleri.SingleAsync(s => s.Id == _ownerB, Ct)).ApplicationUserId);
    }

    [Fact]
    public async Task AdminMayExplicitlyRelinkWithoutDeletingOldClinicRecords()
    {
        int target;
        await using (var db = _host.Database())
        {
            var owner = new HayvanSahibi { Ad = "ExplicitLink", Soyad = "Örnek", Telefon = "05000000000" };
            db.HayvanSahipleri.Add(owner); await db.SaveChangesAsync(Ct); target = owner.Id;
        }
        await Login(_admin);
        using var response = await IdentityTestHost.FormPostAsync(_client,
            $"/KullaniciYonetimi/Edit/{_memberA.Id}", new Dictionary<string, string>
            { ["Rol"] = Roller.Uye, ["HayvanSahibiId"] = target.ToString() }, Ct);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        await using var read = _host.Database();
        Assert.Null((await read.HayvanSahipleri.SingleAsync(s => s.Id == _ownerA, Ct)).ApplicationUserId);
        Assert.Equal(_memberA.Id, (await read.HayvanSahipleri.SingleAsync(s => s.Id == target, Ct)).ApplicationUserId);
        Assert.Equal(_ownerA, (await read.EvcilHayvanlar.SingleAsync(p => p.Id == _petA, Ct)).HayvanSahibiId);
    }

    [Fact]
    public async Task RoleChangeInvalidatesPreviouslyIssuedUserCookie()
    {
        await Login(_memberA);
        int unlinkedVet;
        await using (var db = _host.Database())
            unlinkedVet = (await new VeterinerYonetimService(db)
                .KaydetAsync(null, VetInput("NewRoleVet"), Ct)).Id!.Value;
        using var adminClient = _host.NewClient();
        using var login = await IdentityTestHost.LoginAsync(adminClient, _admin, Ct);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        using var changed = await IdentityTestHost.FormPostAsync(adminClient,
            $"/KullaniciYonetimi/Edit/{_memberA.Id}", new Dictionary<string, string>
            {
                ["Rol"] = Roller.Veteriner, ["HayvanSahibiId"] = _ownerA.ToString(),
                ["VeterinerId"] = unlinkedVet.ToString()
            }, Ct);
        Assert.Equal(HttpStatusCode.Redirect, changed.StatusCode);
        using var stale = await _client.GetAsync("/Hesap/Profil", Ct);
        IdentityHttpTests.AssertLoginRedirect(stale);
        await using var read = _host.Database();
        Assert.Equal(_memberA.Id, (await read.Veterinerler.SingleAsync(v => v.Id == unlinkedVet, Ct)).ApplicationUserId);
    }

    [Fact]
    public async Task FailedFinalSecurityStampWriteRollsBackRolesAndBothOldAndNewProfileLinks()
    {
        int oldOwner, newOwner, newVet;
        string? originalStamp;
        await using (var db = _host.Database())
        {
            var oldProfile = new HayvanSahibi
            { Ad = "OriginalVetOwner", Soyad = "Örnek", Telefon = "05000000000", ApplicationUserId = _vetA.Id };
            var newProfile = new HayvanSahibi
            { Ad = "RollbackTarget", Soyad = "Örnek", Telefon = "05000000000" };
            db.HayvanSahipleri.AddRange(oldProfile, newProfile); await db.SaveChangesAsync(Ct);
            oldOwner = oldProfile.Id; newOwner = newProfile.Id;
            newVet = (await new VeterinerYonetimService(db)
                .KaydetAsync(null, VetInput("RollbackVetTarget"), Ct)).Id!.Value;
            originalStamp = (await db.Users.SingleAsync(u => u.Id == _vetA.Id, Ct)).SecurityStamp;
        }
        await Login(_admin);
        await using (var db = _host.Database())
            await db.Database.ExecuteSqlRawAsync("""
                CREATE TRIGGER TestRejectFinalStamp BEFORE UPDATE OF SecurityStamp ON AspNetUsers
                WHEN OLD.SecurityStamp <> NEW.SecurityStamp
                BEGIN SELECT RAISE(ABORT, 'Synthetic final-write failure'); END;
                """, Ct);
        using var failed = await IdentityTestHost.FormPostAsync(_client,
            $"/KullaniciYonetimi/Edit/{_vetA.Id}", new Dictionary<string, string>
            {
                ["Rol"] = Roller.Uye, ["HayvanSahibiId"] = newOwner.ToString(),
                ["VeterinerId"] = newVet.ToString()
            }, Ct);
        Assert.Equal(HttpStatusCode.OK, failed.StatusCode);
        await using var read = _host.Database();
        Assert.Equal(_vetA.Id, (await read.HayvanSahipleri.SingleAsync(s => s.Id == oldOwner, Ct)).ApplicationUserId);
        Assert.Null((await read.HayvanSahipleri.SingleAsync(s => s.Id == newOwner, Ct)).ApplicationUserId);
        Assert.Equal(_vetA.Id, (await read.Veterinerler.SingleAsync(v => v.Id == _hekimA, Ct)).ApplicationUserId);
        Assert.Null((await read.Veterinerler.SingleAsync(v => v.Id == newVet, Ct)).ApplicationUserId);
        Assert.Equal(originalStamp, (await read.Users.SingleAsync(u => u.Id == _vetA.Id, Ct)).SecurityStamp);
        using var scope = _host.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<Vetsystem.Models.Identity.ApplicationUser>>();
        Assert.Equal(new[] { Roller.Veteriner }, await users.GetRolesAsync((await users.FindByIdAsync(_vetA.Id))!));
    }

    [Fact]
    public async Task AdminCannotRemoveTheirOwnAdminRoleOrCreateUnknownRole()
    {
        await Login(_admin);
        using var self = await IdentityTestHost.FormPostAsync(_client,
            $"/KullaniciYonetimi/Edit/{_admin.Id}", new Dictionary<string, string>
            { ["Rol"] = Roller.Uye }, Ct);
        Assert.Equal(HttpStatusCode.OK, self.StatusCode);
        using var unknown = await IdentityTestHost.FormPostAsync(_client,
            $"/KullaniciYonetimi/Edit/{_memberA.Id}", new Dictionary<string, string>
            { ["Rol"] = "UnrecognizedRole", ["HayvanSahibiId"] = _ownerA.ToString() }, Ct);
        Assert.Equal(HttpStatusCode.OK, unknown.StatusCode);
        using var scope = _host.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<Vetsystem.Models.Identity.ApplicationUser>>();
        Assert.True(await users.IsInRoleAsync((await users.FindByIdAsync(_admin.Id))!, Roller.Admin));
        Assert.Equal(new[] { Roller.Uye }, await users.GetRolesAsync((await users.FindByIdAsync(_memberA.Id))!));
    }

    private async Task Login(TestAccount account)
    {
        using var login = await IdentityTestHost.LoginAsync(_client, account, Ct);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
    }
    private async Task<string> Html(string path)
    {
        using var response = await _client.GetAsync(path, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync(Ct));
    }
    private static void AssertDenied(HttpResponseMessage response)
    {
        Assert.Contains(response.StatusCode, new[] { HttpStatusCode.Forbidden, HttpStatusCode.Redirect });
        if (response.StatusCode == HttpStatusCode.Redirect)
            IdentityHttpTests.AssertLocalRedirect(response, "/Hesap/ErisimEngellendi");
    }
    private static Dictionary<string, string> PetForm(int owner) => new()
    {
        ["Ad"] = "UpdatedOwnPet", ["Tur"] = "Kedi", ["Kilo"] = "4.5",
        ["HayvanSahibiId"] = owner.ToString(), ["ApplicationUserId"] = "forged"
    };
    private VeterinerInputModel VetInput(string name) => new()
    { Ad = name, Soyad = "Örnek", Telefon = "05000000000", KlinikId = _clinic, Aktif = true };
    private static HaftalikCalismaInputModel Week() => new()
    {
        Gunler = HaftaGunleri.Sira.Select(g => new CalismaGunuInputModel
        { Gun = g, Kapali = g != DayOfWeek.Monday,
          AcilisSaati = g == DayOfWeek.Monday ? new TimeOnly(9, 0) : null,
          KapanisSaati = g == DayOfWeek.Monday ? new TimeOnly(18, 0) : null }).ToList()
    };
    private sealed record MemberActor(string KullaniciId) : IIstekKullanicisi
    {
        public bool KimligiDogrulanmis => true;
        public bool RolundeMi(string rol) => rol == Roller.Uye;
    }
}

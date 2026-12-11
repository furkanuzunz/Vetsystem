using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Data;
using Vetsystem.Models.Entities;
using Vetsystem.Models.Identity;
using Vetsystem.Models.InputModels;
using Vetsystem.Security;
using Vetsystem.Services;

namespace Vetsystem.Tests;

internal sealed class HealthTestData : IAsyncDisposable
{
    private readonly SqliteConnection _connection;
    public ApplicationDbContext Db { get; }
    public TestClinicClock Clock { get; } = new();
    public int ClinicA { get; private set; }
    public int ClinicB { get; private set; }
    public int PetA { get; private set; }
    public int PetB { get; private set; }
    public int SharedPet { get; private set; }
    public int UnassignedPet { get; private set; }
    public int OtherOwnerPetInA { get; private set; }
    public int VetA { get; private set; }
    public int VetPeer { get; private set; }
    public int VetB { get; private set; }
    public int InactiveVet { get; private set; }
    public const string AdminId = "health-admin";
    public const string MemberAId = "health-member-a";
    public const string MemberBId = "health-member-b";
    public const string VetAId = "health-vet-a";
    public const string VetPeerId = "health-vet-peer";
    public const string VetBId = "health-vet-b";
    public const string InactiveVetId = "health-inactive-vet";
    public const string UnlinkedVetId = "health-unlinked-vet";

    private HealthTestData(SqliteConnection connection, ApplicationDbContext db)
    { _connection = connection; Db = db; }

    public static async Task<HealthTestData> CreateAsync(CancellationToken ct)
    {
        var connection = new SqliteConnection(
            "Data Source=:memory:;Foreign Keys=True;Pooling=False");
        await connection.OpenAsync(ct);
        var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection).Options);
        await db.Database.MigrateAsync(ct);
        var fixture = new HealthTestData(connection, db);
        await fixture.SeedAsync(ct);
        return fixture;
    }

    private async Task SeedAsync(CancellationToken ct)
    {
        foreach (var id in new[] { AdminId, MemberAId, MemberBId, VetAId,
                     VetPeerId, VetBId, InactiveVetId, UnlinkedVetId })
            Db.Users.Add(new ApplicationUser
            { Id = id, UserName = id + "@example.invalid" });
        var a = new Klinik { Ad = "ClinicAOnly", Telefon = "05000000000", Adres = "Kurgusal A" };
        var b = new Klinik { Ad = "ClinicBOnly", Telefon = "05000000000", Adres = "Kurgusal B" };
        var ownerA = new HayvanSahibi
        { Ad = "OwnerAOnly", Soyad = "Kurgusal", Telefon = "05000000000", ApplicationUserId = MemberAId };
        var ownerB = new HayvanSahibi
        { Ad = "OwnerBOnly", Soyad = "Kurgusal", Telefon = "05000000000", ApplicationUserId = MemberBId };
        var pa = Pet("PetAOnly", ownerA);
        var pb = Pet("PetBOnly", ownerB);
        var shared = Pet("SharedPetOnly", ownerA);
        var unassigned = Pet("UnassignedPetOnly", ownerA);
        var otherInA = Pet("OtherOwnerPetInAOnly", ownerB);
        var va = Vet("VetAOnly", a, VetAId);
        var vp = Vet("VetPeerOnly", a, VetPeerId);
        var vb = Vet("VetBOnly", b, VetBId);
        var inactive = Vet("InactiveVetOnly", a, InactiveVetId); inactive.Aktif = false;
        Db.Klinikler.AddRange(a, b);
        Db.EvcilHayvanlar.AddRange(pa, pb, shared, unassigned, otherInA);
        Db.Veterinerler.AddRange(va, vp, vb, inactive);
        await Db.SaveChangesAsync(ct);
        ClinicA = a.Id; ClinicB = b.Id; PetA = pa.Id; PetB = pb.Id;
        SharedPet = shared.Id; UnassignedPet = unassigned.Id;
        OtherOwnerPetInA = otherInA.Id;
        VetA = va.Id; VetPeer = vp.Id; VetB = vb.Id; InactiveVet = inactive.Id;
        foreach (var pair in new[] { (PetA, ClinicA), (PetB, ClinicB),
                     (SharedPet, ClinicA), (SharedPet, ClinicB), (OtherOwnerPetInA, ClinicA) })
            Db.KlinikHastaKayitlari.Add(new KlinikHastaKaydi
            {
                EvcilHayvanId = pair.Item1, KlinikId = pair.Item2,
                OlusturanKullaniciId = AdminId, OlusturulmaZamani = Clock.UtcSimdi
            });
        await Db.SaveChangesAsync(ct);
        Db.ChangeTracker.Clear();
    }

    public IAsiKaydiService Vaccines(string userId = AdminId, string role = Roller.Admin) =>
        new AsiKaydiService(Db, new TestActor(userId, role), Clock);
    public IMuayeneKaydiService Examinations(string userId = AdminId, string role = Roller.Admin) =>
        new MuayeneKaydiService(Db, new TestActor(userId, role), Clock);
    public IKlinikHastaService Patients(string userId = AdminId, string role = Roller.Admin)
    {
        var actor = new TestActor(userId, role);
        return new KlinikHastaService(Db, actor, Clock,
            new AsiKaydiService(Db, actor, Clock), new MuayeneKaydiService(Db, actor, Clock));
    }

    public AsiKaydiInputModel VaccineInput(int? pet = null, int? clinic = null) => new()
    {
        EvcilHayvanId = pet ?? PetA, KlinikId = clinic ?? ClinicA,
        AsiAdi = "Kurgusal aşı", UygulamaTarihi = Clock.Bugun.AddDays(-2),
        SonrakiDozTarihi = Clock.Bugun.AddDays(15), Aciklama = "Kurgusal açıklama"
    };
    public MuayeneKaydiInputModel ExaminationInput(int? pet = null,
        int? clinic = null, int? vet = null) => new()
    {
        EvcilHayvanId = pet ?? PetA, KlinikId = clinic ?? ClinicA,
        VeterinerId = vet ?? VetA, MuayeneTarihi = Clock.Bugun.AddDays(-3),
        Sikayet = "Kurgusal başvuru", KlinikGozlem = "Kurgusal gözlem",
        TaniNotu = "Kurgusal tanı notu", TedaviOneriNotu = "Kurgusal öneri"
    };

    public async Task<int> AddVaccineAsync(int pet, int clinic,
        string creator, string name, CancellationToken ct,
        DateOnly? applied = null, DateOnly? next = null)
    {
        var item = new AsiKaydi
        {
            EvcilHayvanId = pet, KlinikId = clinic, AsiAdi = name,
            UygulamaTarihi = applied ?? Clock.Bugun.AddDays(-2), SonrakiDozTarihi = next,
            Aciklama = "Kurgusal kayıt", OlusturanKullaniciId = creator,
            OlusturulmaZamani = Clock.UtcSimdi
        };
        Db.AsiKayitlari.Add(item); await Db.SaveChangesAsync(ct);
        Db.ChangeTracker.Clear(); return item.Id;
    }

    public async Task<int> AddExaminationAsync(int pet, int clinic, int vet,
        string creator, string complaint, CancellationToken ct, DateOnly? date = null)
    {
        var item = new MuayeneKaydi
        {
            EvcilHayvanId = pet, KlinikId = clinic, VeterinerId = vet,
            MuayeneTarihi = date ?? Clock.Bugun.AddDays(-2), Sikayet = complaint,
            KlinikGozlem = "Kurgusal gözlem", TaniNotu = "Kurgusal tanı",
            TedaviOneriNotu = "Kurgusal öneri", Kaynak = MuayeneKaynakTuru.GecmisKayit,
            OlusturanKullaniciId = creator, OlusturulmaZamani = Clock.UtcSimdi
        };
        Db.MuayeneKayitlari.Add(item); await Db.SaveChangesAsync(ct);
        Db.ChangeTracker.Clear(); return item.Id;
    }

    public async ValueTask DisposeAsync()
    { await Db.DisposeAsync(); await _connection.DisposeAsync(); }

    private static EvcilHayvan Pet(string name, HayvanSahibi owner) => new()
    { Ad = name, Tur = "Kedi", Kilo = 4, HayvanSahibi = owner };
    private static Veteriner Vet(string name, Klinik clinic, string userId) => new()
    {
        Ad = name, Soyad = "Kurgusal", Telefon = "05000000000", Klinik = clinic,
        ApplicationUserId = userId, Aktif = true
    };
}

internal sealed class TestActor(string? id, string? role, bool authenticated = true)
    : IIstekKullanicisi
{
    public bool KimligiDogrulanmis => authenticated;
    public string? KullaniciId => authenticated ? id : null;
    public bool RolundeMi(string value) => authenticated && role == value;
}

internal sealed class TestClinicClock : IKlinikTakvimi
{
    public DateOnly Bugun { get; set; } = new(2026, 12, 9);
    public DateTimeOffset UtcSimdi { get; set; } =
        new(2026, 12, 9, 9, 30, 0, TimeSpan.Zero);
}

internal sealed class HealthHttpData : IAsyncDisposable
{
    public IdentityTestHost Host { get; }
    public TestAccount Admin { get; private set; } = null!;
    public TestAccount MemberA { get; private set; } = null!;
    public TestAccount MemberB { get; private set; } = null!;
    public TestAccount VetAccountA { get; private set; } = null!;
    public TestAccount VetAccountPeer { get; private set; } = null!;
    public TestAccount VetAccountB { get; private set; } = null!;
    public int ClinicA { get; private set; }
    public int ClinicB { get; private set; }
    public int PetA { get; private set; }
    public int PetB { get; private set; }
    public int PeerPet { get; private set; }
    public int UnassignedPet { get; private set; }
    public int VetA { get; private set; }
    public int VetPeer { get; private set; }
    public int VetB { get; private set; }
    public int VaccineA { get; private set; }
    public int VaccineB { get; private set; }
    public int PeerVaccine { get; private set; }
    public int ExaminationA { get; private set; }
    public int ExaminationB { get; private set; }
    public int PeerExamination { get; private set; }
    public DateOnly Today { get; } = new KlinikTakvimi(TimeProvider.System).Bugun;

    private HealthHttpData(string environment) => Host = new IdentityTestHost(environment);

    public static async Task<HealthHttpData> CreateAsync(string environment, CancellationToken ct)
    {
        var data = new HealthHttpData(environment);
        await data.Host.InitializeDatabaseAsync(ct);
        data.Admin = await data.Host.CreateAccountAsync(Roller.Admin, ct);
        data.MemberA = await data.Host.CreateAccountAsync(Roller.Uye, ct);
        data.MemberB = await data.Host.CreateAccountAsync(Roller.Uye, ct);
        data.VetAccountA = await data.Host.CreateAccountAsync(Roller.Veteriner, ct);
        data.VetAccountPeer = await data.Host.CreateAccountAsync(Roller.Veteriner, ct);
        data.VetAccountB = await data.Host.CreateAccountAsync(Roller.Veteriner, ct);
        await data.SeedAsync(ct);
        return data;
    }

    private async Task SeedAsync(CancellationToken ct)
    {
        await using var db = Host.Database();
        var ca = new Klinik { Ad = "HttpClinicAOnly", Telefon = "05000000000", Adres = "Kurgusal A" };
        var cb = new Klinik { Ad = "HttpClinicBOnly", Telefon = "05000000000", Adres = "Kurgusal B" };
        var oa = new HayvanSahibi
        { Ad = "HttpOwnerAOnly", Soyad = "Kurgusal", Telefon = "05000000000", ApplicationUserId = MemberA.Id };
        var ob = new HayvanSahibi
        { Ad = "HttpOwnerBOnly", Soyad = "Kurgusal", Telefon = "05000000000", ApplicationUserId = MemberB.Id };
        var pa = new EvcilHayvan { Ad = "HttpPetAOnly", Tur = "Kedi", Kilo = 4, HayvanSahibi = oa };
        var pb = new EvcilHayvan { Ad = "HttpPetBOnly", Tur = "Köpek", Kilo = 6, HayvanSahibi = ob };
        var pc = new EvcilHayvan { Ad = "HttpPeerPetOnly", Tur = "Kedi", Kilo = 5, HayvanSahibi = ob };
        var pu = new EvcilHayvan { Ad = "HttpUnassignedPetOnly", Tur = "Kedi", Kilo = 3, HayvanSahibi = oa };
        var va = new Veteriner { Ad = "HttpVetAOnly", Soyad = "Kurgusal", Telefon = "05000000000",
            Klinik = ca, ApplicationUserId = VetAccountA.Id, Aktif = true };
        var vp = new Veteriner { Ad = "HttpVetPeerOnly", Soyad = "Kurgusal", Telefon = "05000000000",
            Klinik = ca, ApplicationUserId = VetAccountPeer.Id, Aktif = true };
        var vb = new Veteriner { Ad = "HttpVetBOnly", Soyad = "Kurgusal", Telefon = "05000000000",
            Klinik = cb, ApplicationUserId = VetAccountB.Id, Aktif = true };
        db.Klinikler.AddRange(ca, cb); db.EvcilHayvanlar.AddRange(pa, pb, pc, pu);
        db.Veterinerler.AddRange(va, vp, vb); await db.SaveChangesAsync(ct);
        ClinicA = ca.Id; ClinicB = cb.Id; PetA = pa.Id; PetB = pb.Id;
        PeerPet = pc.Id; UnassignedPet = pu.Id; VetA = va.Id; VetPeer = vp.Id; VetB = vb.Id;
        foreach (var pair in new[] { (PetA, ClinicA), (PetB, ClinicB), (PeerPet, ClinicA) })
            db.KlinikHastaKayitlari.Add(new KlinikHastaKaydi
            {
                EvcilHayvanId = pair.Item1, KlinikId = pair.Item2,
                OlusturanKullaniciId = Admin.Id, OlusturulmaZamani = DateTimeOffset.UtcNow
            });
        await db.SaveChangesAsync(ct);
        var a = Vaccine(PetA, ClinicA, VetAccountA.Id, "HttpVaccineAOnly");
        var b = Vaccine(PetB, ClinicB, VetAccountB.Id, "HttpVaccineBOnly");
        var peer = Vaccine(PeerPet, ClinicA, VetAccountPeer.Id, "HttpPeerVaccineOnly");
        var ma = Examination(PetA, ClinicA, VetA, VetAccountA.Id, "HttpExamAOnly");
        var mb = Examination(PetB, ClinicB, VetB, VetAccountB.Id, "HttpExamBOnly");
        var mp = Examination(PeerPet, ClinicA, VetPeer, VetAccountPeer.Id, "HttpPeerExamOnly");
        db.AsiKayitlari.AddRange(a, b, peer); db.MuayeneKayitlari.AddRange(ma, mb, mp);
        await db.SaveChangesAsync(ct);
        VaccineA = a.Id; VaccineB = b.Id; PeerVaccine = peer.Id;
        ExaminationA = ma.Id; ExaminationB = mb.Id; PeerExamination = mp.Id;
    }

    public Dictionary<string, string> VaccineForm(int? pet = null, int? clinic = null) => new()
    {
        ["EvcilHayvanId"] = (pet ?? PetA).ToString(), ["KlinikId"] = (clinic ?? ClinicA).ToString(),
        ["AsiAdi"] = "HttpCreatedVaccine", ["UygulamaTarihi"] = Today.AddDays(-2).ToString("yyyy-MM-dd"),
        ["SonrakiDozTarihi"] = Today.AddDays(15).ToString("yyyy-MM-dd"), ["Aciklama"] = "Kurgusal HTTP açıklaması"
    };
    public Dictionary<string, string> ExaminationForm(int? pet = null, int? clinic = null, int? vet = null) => new()
    {
        ["EvcilHayvanId"] = (pet ?? PetA).ToString(), ["KlinikId"] = (clinic ?? ClinicA).ToString(),
        ["VeterinerId"] = (vet ?? VetA).ToString(),
        ["MuayeneTarihi"] = Today.AddDays(-3).ToString("yyyy-MM-dd"), ["Sikayet"] = "HttpCreatedExam",
        ["KlinikGozlem"] = "Kurgusal gözlem", ["TaniNotu"] = "Kurgusal tanı", ["TedaviOneriNotu"] = "Kurgusal öneri"
    };

    public ValueTask DisposeAsync() => Host.DisposeAsync();

    private AsiKaydi Vaccine(int pet, int clinic, string creator, string name) => new()
    {
        EvcilHayvanId = pet, KlinikId = clinic, AsiAdi = name,
        UygulamaTarihi = Today.AddDays(-5), SonrakiDozTarihi = Today.AddDays(15),
        Aciklama = "Kurgusal HTTP açıklaması", OlusturanKullaniciId = creator,
        OlusturulmaZamani = DateTimeOffset.UtcNow
    };
    private MuayeneKaydi Examination(int pet, int clinic, int vet, string creator, string complaint) => new()
    {
        EvcilHayvanId = pet, KlinikId = clinic, VeterinerId = vet,
        MuayeneTarihi = Today.AddDays(-6), Sikayet = complaint,
        KlinikGozlem = "Kurgusal gözlem", TaniNotu = "Kurgusal tanı", TedaviOneriNotu = "Kurgusal öneri",
        Kaynak = MuayeneKaynakTuru.GecmisKayit, OlusturanKullaniciId = creator,
        OlusturulmaZamani = DateTimeOffset.UtcNow
    };
}

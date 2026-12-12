using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Data;
using Vetsystem.Models.Entities;
using Vetsystem.Models.InputModels;
using Vetsystem.Security;
using Vetsystem.Services;

namespace Vetsystem.Tests;

// Bütün hastalar ve hesaplar yalnız geçici SQLite test verileridir.
internal sealed class AppointmentTestData : IAsyncDisposable
{
    public HealthTestData Health { get; }
    public ApplicationDbContext Db => Health.Db;
    public TestClinicClock Clock => Health.Clock;
    public DateOnly Date => new(2030, 6, 3); // Pazartesi.
    public int ServiceId { get; private set; }
    public int ShortServiceId { get; private set; }
    public int ForeignServiceId { get; private set; }
    public int UnsupportedServiceId { get; private set; }
    private AppointmentTestData(HealthTestData health) => Health = health;

    public static async Task<AppointmentTestData> CreateAsync(CancellationToken ct)
    {
        var health = await HealthTestData.CreateAsync(ct);
        health.Clock.Bugun = new DateOnly(2030, 6, 3);
        health.Clock.UtcSimdi = new DateTimeOffset(2030, 6, 3, 5, 0, 0, TimeSpan.Zero);
        var d = new AppointmentTestData(health);
        await d.SeedScheduleAsync(ct);
        return d;
    }

    private async Task SeedScheduleAsync(CancellationToken ct)
    {
        foreach (var clinic in new[] { Health.ClinicA, Health.ClinicB })
            foreach (var day in Enum.GetValues<DayOfWeek>())
                Db.KlinikCalismaSaatleri.Add(new KlinikCalismaSaati
                {
                    KlinikId = clinic, Gun = day, Kapali = false,
                    AcilisSaati = new TimeOnly(9, 0), KapanisSaati = new TimeOnly(18, 0)
                });
        var primary = Service("AppointmentPrimaryOnly", Health.ClinicA, 60, 123.45m);
        var shortService = Service("AppointmentShortOnly", Health.ClinicA, 30, 44.10m);
        var foreign = Service("AppointmentForeignOnly", Health.ClinicB, 60, 88.20m);
        var unsupported = Service("AppointmentUnsupportedOnly", Health.ClinicA, 90, 99m);
        Db.Hizmetler.AddRange(primary, shortService, foreign, unsupported);
        await Db.SaveChangesAsync(ct);
        ServiceId = primary.Id; ShortServiceId = shortService.Id;
        ForeignServiceId = foreign.Id; UnsupportedServiceId = unsupported.Id;
        foreach (var vet in new[] { Health.VetA, Health.VetPeer, Health.InactiveVet })
        {
            Db.VeterinerHizmetleri.Add(new VeterinerHizmet
                { VeterinerId = vet, HizmetId = ServiceId, KlinikId = Health.ClinicA });
            Db.VeterinerHizmetleri.Add(new VeterinerHizmet
                { VeterinerId = vet, HizmetId = ShortServiceId, KlinikId = Health.ClinicA });
        }
        Db.VeterinerHizmetleri.Add(new VeterinerHizmet
            { VeterinerId = Health.VetB, HizmetId = ForeignServiceId, KlinikId = Health.ClinicB });
        foreach (var vet in new[] { Health.VetA, Health.VetPeer, Health.VetB, Health.InactiveVet })
            foreach (var day in Enum.GetValues<DayOfWeek>())
            {
                Db.VeterinerMusaitlikleri.Add(new VeterinerMusaitlik
                {
                    VeterinerId = vet, Gun = day,
                    BaslangicSaati = new TimeOnly(9, 0), BitisSaati = new TimeOnly(12, 0)
                });
                Db.VeterinerMusaitlikleri.Add(new VeterinerMusaitlik
                {
                    VeterinerId = vet, Gun = day,
                    BaslangicSaati = new TimeOnly(13, 0), BitisSaati = new TimeOnly(18, 0)
                });
            }
        await Db.SaveChangesAsync(ct); Db.ChangeTracker.Clear();
    }

    public RandevuInputModel Input(int hour = 10, int minute = 0) => new()
    {
        EvcilHayvanId = Health.PetA, HizmetId = ServiceId, VeterinerId = Health.VetA,
        RandevuTarihi = Date, BaslangicSaati = new TimeOnly(hour, minute),
        Aciklama = "Kurgusal randevu açıklaması"
    };
    public IRandevuService Service(string user = HealthTestData.AdminId,
        string role = Roller.Admin) => new RandevuService(Db, new TestActor(user, role), Clock);
    public IMuayeneKaydiService Examinations(string user = HealthTestData.AdminId,
        string role = Roller.Admin) => new MuayeneKaydiService(Db, new TestActor(user, role), Clock);

    public async Task<int> AddAsync(RandevuDurumu state = RandevuDurumu.OnayBekliyor,
        int hour = 10, int minute = 0, int? pet = null, int? clinic = null,
        int? vet = null, int? service = null, string? creator = null,
        DateOnly? date = null, int duration = 60, CancellationToken ct = default)
    {
        var item = new Randevu
        {
            EvcilHayvanId = pet ?? Health.PetA, KlinikId = clinic ?? Health.ClinicA,
            VeterinerId = vet ?? Health.VetA, HizmetId = service ?? ServiceId,
            RandevuTarihi = date ?? Date, BaslangicSaati = new TimeOnly(hour, minute),
            BitisSaati = new TimeOnly(hour, minute).AddMinutes(duration),
            HizmetSuresiDakika = duration, HizmetUcreti = 123.45m, Durum = state,
            OlusturanKullaniciId = creator ?? HealthTestData.AdminId,
            OlusturulmaZamani = Clock.UtcSimdi,
            OnayRedKullaniciId = state is RandevuDurumu.Onaylandi or RandevuDurumu.Reddedildi
                or RandevuDurumu.Tamamlandi ? HealthTestData.AdminId : null,
            OnayRedZamani = state is RandevuDurumu.Onaylandi or RandevuDurumu.Reddedildi
                or RandevuDurumu.Tamamlandi ? Clock.UtcSimdi : null,
            Aciklama = "Kurgusal randevu " + state
        };
        Db.Randevular.Add(item); await Db.SaveChangesAsync(ct);
        Db.ChangeTracker.Clear(); return item.Id;
    }

    public async Task SetNowAsync(int hour, int minute = 0)
    {
        Clock.UtcSimdi = new DateTimeOffset(Date.Year, Date.Month, Date.Day,
            hour, minute, 0, TimeSpan.FromHours(3)).ToUniversalTime();
        await Task.CompletedTask;
    }
    public ValueTask DisposeAsync() => Health.DisposeAsync();
    private static Hizmet Service(string name, int clinic, int duration, decimal price) => new()
    { Ad = name, KlinikId = clinic, SureDakika = duration, Ucret = price, Aktif = true };
}

internal sealed class AppointmentHttpData : IAsyncDisposable
{
    public HealthHttpData Health { get; }
    public IdentityTestHost Host => Health.Host;
    public DateOnly Date => Health.Today.AddDays(2);
    public int ServiceId { get; private set; }
    public int ForeignServiceId { get; private set; }
    public int Own { get; private set; }
    public int Foreign { get; private set; }
    public int Peer { get; private set; }
    public int PastApproved { get; private set; }
    public int Completed { get; private set; }
    private AppointmentHttpData(HealthHttpData health) => Health = health;

    public static async Task<AppointmentHttpData> CreateAsync(string environment,
        CancellationToken ct)
    {
        var d = new AppointmentHttpData(await HealthHttpData.CreateAsync(environment, ct));
        await d.SeedAsync(ct); return d;
    }
    private async Task SeedAsync(CancellationToken ct)
    {
        await using var db = Host.Database();
        foreach (var clinic in new[] { Health.ClinicA, Health.ClinicB })
            foreach (var day in Enum.GetValues<DayOfWeek>())
                db.KlinikCalismaSaatleri.Add(new KlinikCalismaSaati
                {
                    KlinikId = clinic, Gun = day, Kapali = false,
                    AcilisSaati = new TimeOnly(9, 0), KapanisSaati = new TimeOnly(18, 0)
                });
        var a = new Hizmet { Ad = "HttpAppointmentServiceAOnly", KlinikId = Health.ClinicA,
            Aktif = true, SureDakika = 60, Ucret = 123.45m };
        var b = new Hizmet { Ad = "HttpAppointmentServiceBOnly", KlinikId = Health.ClinicB,
            Aktif = true, SureDakika = 60, Ucret = 88.20m };
        db.Hizmetler.AddRange(a, b); await db.SaveChangesAsync(ct);
        ServiceId = a.Id; ForeignServiceId = b.Id;
        foreach (var vet in new[] { Health.VetA, Health.VetPeer, Health.VetB })
        {
            var clinic = vet == Health.VetB ? Health.ClinicB : Health.ClinicA;
            db.VeterinerHizmetleri.Add(new VeterinerHizmet
                { VeterinerId = vet, KlinikId = clinic,
                    HizmetId = vet == Health.VetB ? ForeignServiceId : ServiceId });
            foreach (var day in Enum.GetValues<DayOfWeek>())
                db.VeterinerMusaitlikleri.Add(new VeterinerMusaitlik
                {
                    VeterinerId = vet, Gun = day,
                    BaslangicSaati = new TimeOnly(9, 0), BitisSaati = new TimeOnly(18, 0)
                });
        }
        await db.SaveChangesAsync(ct);
        var own = Row(Health.PetA, Health.ClinicA, Health.VetA, ServiceId,
            Health.MemberA.Id, Date, 11, "HttpAppointmentOwnOnly");
        var foreign = Row(Health.PetB, Health.ClinicB, Health.VetB, ForeignServiceId,
            Health.MemberB.Id, Date, 11, "HttpAppointmentForeignOnly");
        var peer = Row(Health.PeerPet, Health.ClinicA, Health.VetPeer, ServiceId,
            Health.MemberB.Id, Date, 11, "HttpAppointmentPeerOnly");
        var past = Row(Health.PetA, Health.ClinicA, Health.VetA, ServiceId,
            Health.MemberA.Id, Health.Today.AddDays(-1), 14, "HttpAppointmentPastApprovedOnly");
        past.Durum = RandevuDurumu.Onaylandi;
        past.OnayRedKullaniciId = Health.VetAccountA.Id;
        past.OnayRedZamani = DateTimeOffset.UtcNow.AddDays(-2);
        var completed = Row(Health.PetA, Health.ClinicA, Health.VetA, ServiceId,
            Health.MemberA.Id, Health.Today.AddDays(-1), 16, "HttpAppointmentCompletedOnly");
        completed.Durum = RandevuDurumu.Tamamlandi;
        completed.OnayRedKullaniciId = Health.VetAccountA.Id;
        completed.OnayRedZamani = DateTimeOffset.UtcNow.AddDays(-2);
        completed.SonIslemKullaniciId = Health.VetAccountA.Id;
        completed.SonIslemZamani = DateTimeOffset.UtcNow.AddDays(-1);
        db.Randevular.AddRange(own, foreign, peer, past, completed);
        await db.SaveChangesAsync(ct);
        Own = own.Id; Foreign = foreign.Id; Peer = peer.Id;
        PastApproved = past.Id; Completed = completed.Id;
    }
    public Dictionary<string, string> Form() => new()
    {
        ["EvcilHayvanId"] = Health.PetA.ToString(), ["HizmetId"] = ServiceId.ToString(),
        ["VeterinerId"] = Health.VetA.ToString(), ["RandevuTarihi"] = Date.ToString("yyyy-MM-dd"),
        ["BaslangicSaati"] = "09:00", ["Aciklama"] = "HttpAppointmentCreatedOnly"
    };
    public string PreparedCreate => $"/Randevular/Create?evcilHayvanId={Health.PetA}&hizmetId={ServiceId}" +
        $"&veterinerId={Health.VetA}&randevuTarihi={Date:yyyy-MM-dd}";
    public ValueTask DisposeAsync() => Health.DisposeAsync();
    private static Randevu Row(int pet, int clinic, int vet, int service,
        string creator, DateOnly date, int hour, string description) => new()
    {
        EvcilHayvanId = pet, KlinikId = clinic, VeterinerId = vet, HizmetId = service,
        RandevuTarihi = date, BaslangicSaati = new TimeOnly(hour, 0),
        BitisSaati = new TimeOnly(hour + 1, 0), HizmetSuresiDakika = 60,
        HizmetUcreti = 123.45m, Durum = RandevuDurumu.OnayBekliyor,
        OlusturanKullaniciId = creator, OlusturulmaZamani = DateTimeOffset.UtcNow,
        Aciklama = description
    };
}

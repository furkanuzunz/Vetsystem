using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Vetsystem.Controllers;
using Vetsystem.Data;
using Microsoft.AspNetCore.Authorization;
using Vetsystem.Security;
using Vetsystem.Models;
using Vetsystem.Models.Entities;
using Vetsystem.Models.InputModels;
using Vetsystem.Services;
using Xunit;

namespace Vetsystem.Tests;

public class ClinicManagementTests : IAsyncLifetime
{
    private readonly SqliteConnection _connection =
        new("Data Source=:memory:;Foreign Keys=True");
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private ApplicationDbContext Context() => new(
        new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection).Options);
    public async ValueTask InitializeAsync()
    {
        await _connection.OpenAsync(Ct);
        await using var db = Context();
        await db.Database.MigrateAsync(Ct);
    }
    public async ValueTask DisposeAsync() => await _connection.DisposeAsync();

    private static KlinikInputModel Clinic(string name = "Deneme Kliniği") => new()
        { Ad = name, Telefon = "05000000000", Eposta = "test@example.invalid",
          Adres = "Kurgusal deneme adresi", Aciklama = "Yalnızca otomatik test" };
    private static HizmetInputModel Service(int id) => new()
        { Ad = "Örnek muayene", KlinikId = id, SureDakika = 30,
          Ucret = 1250.75m, Aktif = true };
    private static HaftalikCalismaInputModel Week() => new()
        { Gunler = HaftaGunleri.Sira.Select(g => new CalismaGunuInputModel
            { Gun = g, Kapali = true }).ToList() };
    private static async Task<int> Create(KlinikYonetimService service)
    {
        var result = await service.KlinikKaydetAsync(Clinic(), Ct);
        Assert.True(result.Basarili);
        return result.Id!.Value;
    }

    [Fact]
    public async Task ClinicCreatePersistsSevenClosedDaysWithoutSampleServices()
    {
        await using var db = Context();
        Assert.Empty(await db.Klinikler.ToListAsync(Ct));
        var id = await Create(new KlinikYonetimService(db));
        await using var read = Context();
        var clinic = await new KlinikYonetimService(read).KlinikGetirAsync(Ct);
        Assert.NotNull(clinic);
        Assert.Equal(id, clinic.Id);
        Assert.Equal(7, clinic.CalismaSaatleri.Count);
        Assert.All(clinic.CalismaSaatleri, day =>
        { Assert.True(day.Kapali); Assert.Null(day.AcilisSaati); });
        Assert.Empty(await read.Hizmetler.ToListAsync(Ct));
    }

    [Fact]
    public async Task ClinicEditKeepsSameIdAndDoesNotDuplicateClinicOrWeek()
    {
        await using var db = Context();
        var s = new KlinikYonetimService(db);
        var id = await Create(s);
        Assert.True((await s.KlinikKaydetAsync(Clinic("Güncel Klinik"), Ct)).Basarili);
        await using var read = Context();
        var clinic = await read.Klinikler.SingleAsync(Ct);
        Assert.Equal(id, clinic.Id);
        Assert.Equal("Güncel Klinik", clinic.Ad);
        Assert.Equal(7, await read.KlinikCalismaSaatleri.CountAsync(Ct));
    }

    [Fact]
    public async Task InvalidClinicDoesNotCreateAnyRows()
    {
        await using var db = Context();
        var input = Clinic(); input.Ad = " "; input.Telefon = "yanlış";
        Assert.False((await new KlinikYonetimService(db)
            .KlinikKaydetAsync(input, Ct)).Basarili);
        Assert.Empty(await db.Klinikler.ToListAsync(Ct));
    }

    [Fact]
    public async Task WeekSavesOpenDayAndNormalizesClosedDayTimes()
    {
        await using var db = Context();
        var s = new KlinikYonetimService(db); var id = await Create(s);
        var week = Week(); week.Gunler[0].Kapali = false;
        week.Gunler[0].AcilisSaati = new(9, 0);
        week.Gunler[0].KapanisSaati = new(18, 0);
        week.Gunler[6].AcilisSaati = new(10, 0);
        Assert.True((await s.SaatleriKaydetAsync(id, week, Ct)).Basarili);
        await using var read = Context();
        var hours = await read.KlinikCalismaSaatleri.ToListAsync(Ct);
        Assert.Equal(new TimeOnly(9, 0), hours.Single(h => h.Gun == DayOfWeek.Monday).AcilisSaati);
        Assert.Null(hours.Single(h => h.Gun == DayOfWeek.Sunday).AcilisSaati);
    }

    [Theory]
    [InlineData("09:00", "09:00")]
    [InlineData("18:00", "09:00")]
    [InlineData("23:00", "01:00")]
    [InlineData(null, "18:00")]
    [InlineData("09:00", null)]
    [InlineData("09:00:30", "18:00")]
    public async Task InvalidHoursRejectWholeWeekWithoutPartialSave(string? open, string? close)
    {
        await using var db = Context();
        var s = new KlinikYonetimService(db); var id = await Create(s);
        var w = Week(); w.Gunler[0].Kapali = false;
        w.Gunler[0].AcilisSaati = open is null ? null : TimeOnly.Parse(open);
        w.Gunler[0].KapanisSaati = close is null ? null : TimeOnly.Parse(close);
        var result = await s.SaatleriKaydetAsync(id, w, Ct);
        Assert.False(result.Basarili); Assert.NotEmpty(result.Hatalar);
        await using var read = Context();
        Assert.False(await read.KlinikCalismaSaatleri.AnyAsync(h => !h.Kapali, Ct));
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("duplicate")]
    [InlineData("invalid")]
    public async Task WeekMustContainEveryValidDayOnce(string error)
    {
        await using var db = Context(); var s = new KlinikYonetimService(db);
        var id = await Create(s); var w = Week();
        if (error == "missing") w.Gunler.RemoveAt(0);
        else w.Gunler[0].Gun = error == "invalid" ? (DayOfWeek)9 : w.Gunler[1].Gun;
        Assert.False((await s.SaatleriKaydetAsync(id, w, Ct)).Basarili);
    }

    [Fact]
    public async Task ServiceCreateReadsRealClinicAndPrice()
    {
        await using var db = Context(); var s = new KlinikYonetimService(db);
        var id = await Create(s); var result = await s.HizmetKaydetAsync(null, Service(id), Ct);
        Assert.True(result.Basarili);
        await using var read = Context();
        var h = await new KlinikYonetimService(read).HizmetGetirAsync(result.Id!.Value, Ct);
        Assert.NotNull(h); Assert.Equal(id, h.Klinik.Id);
        Assert.Equal(1250.75m, h.Ucret); Assert.Equal(30, h.SureDakika);
    }

    [Fact]
    public async Task ServiceEditChangesPriceDurationAndActiveState()
    {
        await using var db = Context(); var s = new KlinikYonetimService(db);
        var id = await Create(s); var created = await s.HizmetKaydetAsync(null, Service(id), Ct);
        var input = Service(id); input.Ad = "Örnek aşı"; input.SureDakika = 15;
        input.Ucret = 450.10m; input.Aktif = false;
        Assert.True((await s.HizmetKaydetAsync(created.Id, input, Ct)).Basarili);
        await using var read = Context(); var saved = await read.Hizmetler.SingleAsync(Ct);
        Assert.Equal(created.Id, saved.Id); Assert.Equal(450.10m, saved.Ucret);
        Assert.Equal(15, saved.SureDakika); Assert.False(saved.Aktif);
    }

    [Fact]
    public async Task ServiceDeleteKeepsClinicAndWeek()
    {
        await using var db = Context(); var s = new KlinikYonetimService(db);
        var id = await Create(s); var h = await s.HizmetKaydetAsync(null, Service(id), Ct);
        Assert.True((await s.HizmetSilAsync(h.Id!.Value, Ct)).Basarili);
        await using var read = Context(); Assert.Empty(await read.Hizmetler.ToListAsync(Ct));
        Assert.Single(await read.Klinikler.ToListAsync(Ct));
        Assert.Equal(7, await read.KlinikCalismaSaatleri.CountAsync(Ct));
    }

    [Theory]
    [InlineData(null)] [InlineData(0)] [InlineData(-1)] [InlineData(1441)]
    public async Task InvalidDurationIsRejected(int? minutes)
    {
        await using var db = Context(); var s = new KlinikYonetimService(db);
        var input = Service(await Create(s)); input.SureDakika = minutes;
        Assert.False((await s.HizmetKaydetAsync(null, input, Ct)).Basarili);
        Assert.Empty(await db.Hizmetler.ToListAsync(Ct));
    }

    [Theory]
    [InlineData(null)] [InlineData("-0.01")] [InlineData("1.005")] [InlineData("1000000.01")]
    public async Task InvalidPriceIsRejected(string? price)
    {
        await using var db = Context(); var s = new KlinikYonetimService(db);
        var input = Service(await Create(s));
        input.Ucret = price is null ? null : decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture);
        Assert.False((await s.HizmetKaydetAsync(null, input, Ct)).Basarili);
        Assert.Empty(await db.Hizmetler.ToListAsync(Ct));
    }

    [Theory]
    [InlineData("0")] [InlineData("0.01")] [InlineData("19.99")] [InlineData("1000000")]
    public async Task DecimalRoundTripsExactlyAsIntegerCents(string price)
    {
        var amount = decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture);
        await using var db = Context(); var s = new KlinikYonetimService(db);
        var input = Service(await Create(s)); input.Ucret = amount;
        var result = await s.HizmetKaydetAsync(null, input, Ct); Assert.True(result.Basarili);
        await using var read = Context(); Assert.Equal(amount, (await read.Hizmetler.SingleAsync(Ct)).Ucret);
        using var command = _connection.CreateCommand();
        command.CommandText = "SELECT UcretKurus FROM Hizmetler";
        Assert.Equal((long)(amount * 100), (long)(await command.ExecuteScalarAsync(Ct))!);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public async Task InvalidClinicIdIsRejectedOnCreateAndEdit(bool edit)
    {
        await using var db = Context(); var s = new KlinikYonetimService(db);
        var id = await Create(s); int? h = edit ? (await s.HizmetKaydetAsync(null, Service(id), Ct)).Id : null;
        var result = await s.HizmetKaydetAsync(h, Service(999), Ct);
        Assert.False(result.Basarili);
        Assert.Contains(result.Hatalar, e => e.MemberNames.Contains("KlinikId"));
    }

    [Fact]
    public async Task SqliteEnforcesForeignKeyAndUniqueWeekday()
    {
        await using var db = Context();
        db.Hizmetler.Add(new Hizmet { Ad = "Örnek", KlinikId = 999, SureDakika = 30, Ucret = 1 });
        var fk = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));
        Assert.Equal(787, Assert.IsType<SqliteException>(fk.InnerException).SqliteExtendedErrorCode);
        db.ChangeTracker.Clear(); var id = await Create(new KlinikYonetimService(db));
        db.KlinikCalismaSaatleri.Add(new KlinikCalismaSaati { KlinikId = id, Gun = DayOfWeek.Monday, Kapali = true });
        var unique = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));
        Assert.Equal(2067, Assert.IsType<SqliteException>(unique.InnerException).SqliteExtendedErrorCode);
    }

    [Theory]
    [InlineData("UPDATE Hizmetler SET UcretKurus = -1")]
    [InlineData("UPDATE Hizmetler SET SureDakika = 0")]
    [InlineData("UPDATE KlinikCalismaSaatleri SET Kapali=0, AcilisSaati='18:00:00', KapanisSaati='09:00:00'")]
    public async Task DatabaseChecksRejectWritesBypassingService(string sql)
    {
        await using var db = Context(); var s = new KlinikYonetimService(db);
        await s.HizmetKaydetAsync(null, Service(await Create(s)), Ct);
        using var cmd = _connection.CreateCommand(); cmd.CommandText = sql;
        var error = await Assert.ThrowsAsync<SqliteException>(() => cmd.ExecuteNonQueryAsync(Ct));
        Assert.Equal(275, error.SqliteExtendedErrorCode);
    }

    [Fact]
    public async Task MissingIdsAndSearchWork()
    {
        await using var db = Context(); var s = new KlinikYonetimService(db);
        Assert.Null(await s.HizmetGetirAsync(999, Ct));
        Assert.True((await s.HizmetSilAsync(999, Ct)).Bulunamadi);
        Assert.True((await s.HizmetKaydetAsync(999, Service(999), Ct)).Bulunamadi);
        Assert.True((await s.SaatleriKaydetAsync(999, Week(), Ct)).Bulunamadi);
        await s.HizmetKaydetAsync(null, Service(await Create(s)), Ct);
        Assert.Single(await s.HizmetleriListeleAsync("muayene", Ct));
        Assert.Empty(await s.HizmetleriListeleAsync("bulunamaz", Ct));
    }

    [Fact]
    public async Task UpgradeFromInitialMigrationPreservesOwnerAndPet()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        await connection.OpenAsync(Ct);
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        await using (var before = new ApplicationDbContext(options))
        {
            await before.GetService<IMigrator>().MigrateAsync("20261128073605_InitialCreate", Ct);
            // Eski şemaya eski kolonlarla veri koyarız; güncel entity artık
            // o tarihte bulunmayan ApplicationUserId alanını da içeriyor.
            using var seed = connection.CreateCommand();
            seed.CommandText = """
                INSERT INTO HayvanSahipleri (Id, Ad, Soyad, Telefon)
                VALUES (1, 'Örnek', 'Kurgusal', '05000000000');
                INSERT INTO EvcilHayvanlar (Id, Ad, Tur, Kilo, HayvanSahibiId)
                VALUES (1, 'Deneme Pati', 'Kedi', 4, 1);
                """;
            await seed.ExecuteNonQueryAsync(Ct);
            await before.Database.MigrateAsync(Ct);
        }
        await using var after = new ApplicationDbContext(options);
        var saved = await after.HayvanSahipleri.Include(o => o.EvcilHayvanlar).SingleAsync(Ct);
        Assert.Equal("Örnek", saved.Ad); Assert.Single(saved.EvcilHayvanlar);
        Assert.Empty(await after.Klinikler.ToListAsync(Ct));
    }

    [Theory]
    [InlineData(typeof(KlinikYonetimiController), 2)]
    [InlineData(typeof(HizmetlerController), 3)]
    public void NewControllersUseClinicAuthorizationAndPostAntiforgery(Type type, int count)
    {
        Assert.Equal(YetkiPolitikalari.KlinikIslemleri,
            type.GetCustomAttribute<AuthorizeAttribute>()?.Policy);
        var posts = type.GetMethods().Where(m => m.GetCustomAttribute<HttpPostAttribute>() is not null).ToList();
        Assert.Equal(count, posts.Count);
        Assert.All(posts, m => Assert.NotNull(m.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>()));
    }
}

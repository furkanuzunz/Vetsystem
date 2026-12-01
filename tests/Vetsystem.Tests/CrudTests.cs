using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Data;
using Vetsystem.Models.InputModels;
using Vetsystem.Services;
using Xunit;

namespace Vetsystem.Tests;

// Her testin kendine ait, migration uygulanmış gerçek SQLite bağlantısı var.
public class CrudTests : IAsyncLifetime
{
    private readonly SqliteConnection _connection =
        new("Data Source=:memory:;Foreign Keys=True");
    private static CancellationToken Cancellation =>
        TestContext.Current.CancellationToken;

    private ApplicationDbContext Context() => new(
        new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection).Options);

    public async ValueTask InitializeAsync()
    {
        await _connection.OpenAsync(Cancellation);
        await using var context = Context();
        await context.Database.MigrateAsync(Cancellation);
    }

    public async ValueTask DisposeAsync() => await _connection.DisposeAsync();

    private static HayvanSahibiInputModel Sahip(string ad = "Deneme") => new()
    {
        Ad = ad, Soyad = "Kurgusal", Telefon = "05000000000",
        Eposta = "deneme@example.invalid"
    };

    private static EvcilHayvanInputModel Hayvan(int sahipId) => new()
    {
        Ad = "Mavi", Tur = "Kedi", Irk = "Tekir", Kilo = 4.5,
        HayvanSahibiId = sahipId,
        DogumTarihi = DateOnly.FromDateTime(DateTime.Today.AddYears(-2))
    };

    private static async Task<int> SahipEkle(
        KlinikKayitService service, string ad = "Deneme")
    {
        var sonuc = await service.SahipKaydetAsync(null, Sahip(ad), Cancellation);
        Assert.True(sonuc.Basarili);
        return sonuc.Id!.Value;
    }

    [Fact]
    public async Task OwnerCreatePersistsAllowedFieldsAndTrimsWhitespace()
    {
        int id;
        await using (var context = Context())
        {
            var service = new KlinikKayitService(context);
            id = await SahipEkle(service, "  Deneme  ");
        }
        await using var read = Context();
        var sahip = await read.HayvanSahipleri.SingleAsync(Cancellation);
        Assert.Equal(id, sahip.Id);
        Assert.Equal("Deneme", sahip.Ad);
        Assert.Equal("deneme@example.invalid", sahip.Eposta);
        Assert.Empty(await read.EvcilHayvanlar.ToListAsync(Cancellation));
    }

    [Fact]
    public async Task OwnerUpdateChangesExistingRow()
    {
        await using var context = Context();
        var service = new KlinikKayitService(context);
        var id = await SahipEkle(service);
        var input = Sahip("Güncel");
        input.Eposta = null;
        var result = await service.SahipKaydetAsync(id, input, Cancellation);
        Assert.True(result.Basarili);
        await using var read = Context();
        var owner = await read.HayvanSahipleri.SingleAsync(Cancellation);
        Assert.Equal(id, owner.Id);
        Assert.Equal("Güncel", owner.Ad);
        Assert.Null(owner.Eposta);
    }

    [Fact]
    public async Task OwnerWithoutPetsCanBeDeleted()
    {
        await using var context = Context();
        var service = new KlinikKayitService(context);
        var id = await SahipEkle(service);
        Assert.True((await service.SahipSilAsync(id, Cancellation)).Basarili);
        await using var read = Context();
        Assert.Empty(await read.HayvanSahipleri.ToListAsync(Cancellation));
    }

    [Fact]
    public async Task OwnerWithPetsIsNotDeletedAndReturnsFriendlyError()
    {
        await using var context = Context();
        var service = new KlinikKayitService(context);
        var id = await SahipEkle(service);
        Assert.True((await service.HayvanKaydetAsync(
            null, Hayvan(id), Cancellation)).Basarili);
        var result = await service.SahipSilAsync(id, Cancellation);
        Assert.False(result.Basarili);
        Assert.Contains(result.Hatalar,
            h => h.ErrorMessage!.Contains("hayvanları var"));
        await using var read = Context();
        Assert.Equal(1, await read.HayvanSahipleri.CountAsync(Cancellation));
        Assert.Equal(1, await read.EvcilHayvanlar.CountAsync(Cancellation));
    }

    [Fact]
    public async Task InvalidOwnerFieldsAreRejectedByServiceWithoutMvc()
    {
        await using var context = Context();
        var input = Sahip(" ");
        input.Telefon = "telefon-değil";
        input.Eposta = "adres-değil";
        var result = await new KlinikKayitService(context)
            .SahipKaydetAsync(null, input, Cancellation);
        Assert.False(result.Basarili);
        Assert.Equal(3, result.Hatalar.Count);
        Assert.Equal(0, await context.HayvanSahipleri.CountAsync(Cancellation));
    }

    [Fact]
    public async Task PetCreatePersistsRealOwnerRelationship()
    {
        await using var context = Context();
        var service = new KlinikKayitService(context);
        var id = await SahipEkle(service);
        var result = await service.HayvanKaydetAsync(
            null, Hayvan(id), Cancellation);
        Assert.True(result.Basarili);
        await using var read = Context();
        var saved = await new KlinikKayitService(read)
            .HayvanGetirAsync(result.Id!.Value, Cancellation);
        Assert.NotNull(saved);
        Assert.Equal("Mavi", saved.Ad);
        Assert.Equal(id, saved.HayvanSahibi.Id);
    }

    [Fact]
    public async Task PetUpdateCanTransferOwnerAndReleaseOldOwnerForDeletion()
    {
        await using var context = Context();
        var service = new KlinikKayitService(context);
        var oldId = await SahipEkle(service, "Eski");
        var newId = await SahipEkle(service, "Yeni");
        var pet = await service.HayvanKaydetAsync(
            null, Hayvan(oldId), Cancellation);
        var input = Hayvan(newId);
        input.Ad = "Güncel Pati";
        input.Kilo = 5.25;
        Assert.True((await service.HayvanKaydetAsync(
            pet.Id, input, Cancellation)).Basarili);
        Assert.True((await service.SahipSilAsync(oldId, Cancellation)).Basarili);
        await using var read = Context();
        var saved = await read.EvcilHayvanlar.SingleAsync(Cancellation);
        Assert.Equal("Güncel Pati", saved.Ad);
        Assert.Equal(newId, saved.HayvanSahibiId);
        Assert.Equal(5.25, saved.Kilo);
    }

    [Fact]
    public async Task PetDeleteKeepsOwner()
    {
        await using var context = Context();
        var service = new KlinikKayitService(context);
        var id = await SahipEkle(service);
        var pet = await service.HayvanKaydetAsync(
            null, Hayvan(id), Cancellation);
        Assert.True((await service.HayvanSilAsync(
            pet.Id!.Value, Cancellation)).Basarili);
        await using var read = Context();
        Assert.Equal(0, await read.EvcilHayvanlar.CountAsync(Cancellation));
        Assert.Equal(1, await read.HayvanSahipleri.CountAsync(Cancellation));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InvalidOwnerIdIsRejectedOnCreateAndEdit(bool edit)
    {
        await using var context = Context();
        var service = new KlinikKayitService(context);
        var ownerId = await SahipEkle(service);
        int? petId = edit ? (await service.HayvanKaydetAsync(
            null, Hayvan(ownerId), Cancellation)).Id : null;
        var result = await service.HayvanKaydetAsync(
            petId, Hayvan(9999), Cancellation);
        Assert.False(result.Basarili);
        Assert.Contains(result.Hatalar,
            h => h.MemberNames.Contains("HayvanSahibiId"));
        await using var read = Context();
        Assert.Equal(edit ? 1 : 0,
            await read.EvcilHayvanlar.CountAsync(Cancellation));
        if (edit)
            Assert.Equal(ownerId, (await read.EvcilHayvanlar
                .SingleAsync(Cancellation)).HayvanSahibiId);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FutureBirthDateIsRejectedWithoutWriting(bool edit)
    {
        await using var context = Context();
        var service = new KlinikKayitService(context);
        var id = await SahipEkle(service);
        var input = Hayvan(id);
        int? petId = edit ? (await service.HayvanKaydetAsync(
            null, input, Cancellation)).Id : null;
        input.DogumTarihi = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        var result = await service.HayvanKaydetAsync(petId, input, Cancellation);
        Assert.False(result.Basarili);
        Assert.Contains(result.Hatalar,
            h => h.MemberNames.Contains("DogumTarihi"));
        await using var read = Context();
        Assert.False(await read.EvcilHayvanlar.AnyAsync(
            h => h.DogumTarihi == input.DogumTarihi, Cancellation));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(-1.0)]
    [InlineData(0.0)]
    [InlineData(1000.01)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public async Task InvalidWeightIsRejected(double? weight)
    {
        await using var context = Context();
        var service = new KlinikKayitService(context);
        var id = await SahipEkle(service);
        var input = Hayvan(id);
        input.Kilo = weight;
        var result = await service.HayvanKaydetAsync(null, input, Cancellation);
        Assert.False(result.Basarili);
        Assert.Contains(result.Hatalar, h => h.MemberNames.Contains("Kilo"));
        Assert.Empty(await context.EvcilHayvanlar.ToListAsync(Cancellation));
    }

    [Theory]
    [InlineData(0.01)]
    [InlineData(1000.0)]
    public async Task BoundaryWeightAndOptionalFieldsAreAccepted(double weight)
    {
        await using var context = Context();
        var service = new KlinikKayitService(context);
        var id = await SahipEkle(service);
        var input = Hayvan(id);
        input.Kilo = weight;
        input.DogumTarihi = null;
        input.Irk = " ";
        var result = await service.HayvanKaydetAsync(null, input, Cancellation);
        Assert.True(result.Basarili);
        await using var read = Context();
        var saved = await read.EvcilHayvanlar.SingleAsync(Cancellation);
        Assert.Equal(weight, saved.Kilo);
        Assert.Null(saved.DogumTarihi);
        Assert.Null(saved.Irk);
    }

    [Fact]
    public async Task MissingIdsReturnNotFoundWithoutCreatingRows()
    {
        await using var context = Context();
        var service = new KlinikKayitService(context);
        Assert.Null(await service.SahipGetirAsync(999, Cancellation));
        Assert.Null(await service.HayvanGetirAsync(999, Cancellation));
        Assert.True((await service.SahipKaydetAsync(
            999, Sahip(), Cancellation)).Bulunamadi);
        Assert.True((await service.HayvanKaydetAsync(
            999, Hayvan(999), Cancellation)).Bulunamadi);
        Assert.True((await service.SahipSilAsync(999, Cancellation)).Bulunamadi);
        Assert.True((await service.HayvanSilAsync(999, Cancellation)).Bulunamadi);
        Assert.Equal(0, await context.HayvanSahipleri.CountAsync(Cancellation));
        Assert.Equal(0, await context.EvcilHayvanlar.CountAsync(Cancellation));
    }

    [Fact]
    public async Task LinqSearchDetailsAndOwnerOptionsReadSqlite()
    {
        await using var context = Context();
        var service = new KlinikKayitService(context);
        var first = await SahipEkle(service, "Birinci");
        await SahipEkle(service, "İkinci");
        await service.HayvanKaydetAsync(null, Hayvan(first), Cancellation);
        Assert.Single(await service.SahipleriListeleAsync("Birinci", Cancellation));
        Assert.Single(await service.HayvanlariListeleAsync("Kedi", Cancellation));
        Assert.Single(await service.HayvanlariListeleAsync("Birinci", Cancellation));
        Assert.Empty(await service.HayvanlariListeleAsync("Bulunamaz", Cancellation));
        Assert.Equal(2, (await service.SahipSecenekleriAsync(Cancellation)).Count);
        var owner = await service.SahipGetirAsync(first, Cancellation);
        Assert.NotNull(owner);
        Assert.Single(owner.EvcilHayvanlar);
    }
}

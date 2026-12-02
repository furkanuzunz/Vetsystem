using System.ComponentModel.DataAnnotations;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Data;
using Vetsystem.Models.Entities;
using Xunit;

namespace Vetsystem.Tests;

// Her test ayrı bir SQLite bellek bağlantısı kullanır; yerel .db dosyası açılmaz.
public class DatabaseTests : IAsyncLifetime
{
    private readonly SqliteConnection _connection =
        new("Data Source=:memory:;Foreign Keys=True");

    private static CancellationToken Cancellation =>
        TestContext.Current.CancellationToken;

    private ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection)
            .Options;
        return new ApplicationDbContext(options);
    }

    public async ValueTask InitializeAsync()
    {
        await _connection.OpenAsync(Cancellation);
        await using var context = CreateContext();
        await context.Database.MigrateAsync(Cancellation);
    }

    public async ValueTask DisposeAsync() => await _connection.DisposeAsync();

    [Fact]
    public async Task MigrationCreatesTablesAndHasNoPendingChanges()
    {
        await using var context = CreateContext();
        Assert.Equal(context.Database.GetMigrations(),
            await context.Database.GetAppliedMigrationsAsync(Cancellation));
        Assert.Empty(await context.Database.GetPendingMigrationsAsync(Cancellation));
        Assert.False(context.Database.HasPendingModelChanges());
        Assert.Equal(0, await context.HayvanSahipleri.CountAsync(Cancellation));
        Assert.Equal(0, await context.EvcilHayvanlar.CountAsync(Cancellation));
    }

    [Fact]
    public async Task OwnerAndTwoPetsAreSavedAndLoadedThroughLinq()
    {
        int ownerId;
        await using (var context = CreateContext())
        {
            var owner = CreateOwner();
            owner.EvcilHayvanlar.Add(CreatePet("Mavi"));
            owner.EvcilHayvanlar.Add(CreatePet("Pati"));
            context.HayvanSahipleri.Add(owner);
            await context.SaveChangesAsync(Cancellation);
            ownerId = owner.Id;
        }

        // Yeni context, kayıtların gerçekten veritabanından okunduğunu gösterir.
        await using var readContext = CreateContext();
        var savedOwner = await readContext.HayvanSahipleri
            .AsNoTracking()
            .Include(sahip => sahip.EvcilHayvanlar)
            .SingleAsync(sahip => sahip.Id == ownerId, Cancellation);

        Assert.True(ownerId > 0);
        Assert.Equal(2, savedOwner.EvcilHayvanlar.Count);
        Assert.All(savedOwner.EvcilHayvanlar,
            hayvan => Assert.Equal(ownerId, hayvan.HayvanSahibiId));
        var names = await readContext.EvcilHayvanlar
            .Where(hayvan => hayvan.HayvanSahibiId == ownerId)
            .OrderBy(hayvan => hayvan.Ad)
            .Select(hayvan => hayvan.Ad)
            .ToListAsync(Cancellation);
        Assert.Equal(new[] { "Mavi", "Pati" }, names);
    }

    [Fact]
    public async Task ForeignKeyRejectsPetWithoutExistingOwner()
    {
        await using var context = CreateContext();
        var pet = CreatePet("Örnek");
        pet.HayvanSahibiId = 999;
        context.EvcilHayvanlar.Add(pet);

        var error = await Assert.ThrowsAsync<DbUpdateException>(
            () => context.SaveChangesAsync(Cancellation));
        Assert.Equal(787,
            Assert.IsType<SqliteException>(error.InnerException).SqliteExtendedErrorCode);
    }

    [Fact]
    public async Task OwnerWithPetsCannotBeDeletedAccidentally()
    {
        int ownerId;
        await using (var context = CreateContext())
        {
            var owner = CreateOwner();
            owner.EvcilHayvanlar.Add(CreatePet("Mavi"));
            context.HayvanSahipleri.Add(owner);
            await context.SaveChangesAsync(Cancellation);
            ownerId = owner.Id;
        }

        await using var deleteContext = CreateContext();
        // Hayvanlar yüklenmez; Restrict kuralını SQLite'ın uygulaması beklenir.
        var savedOwner = await deleteContext.HayvanSahipleri.SingleAsync(Cancellation);
        deleteContext.HayvanSahipleri.Remove(savedOwner);
        var error = await Assert.ThrowsAsync<DbUpdateException>(
            () => deleteContext.SaveChangesAsync(Cancellation));
        Assert.Equal(1811,
            Assert.IsType<SqliteException>(error.InnerException).SqliteExtendedErrorCode);

        await using var verifyContext = CreateContext();
        var remainingOwner = await verifyContext.HayvanSahipleri
            .SingleAsync(Cancellation);
        Assert.Equal(ownerId, remainingOwner.Id);
        Assert.Single(await verifyContext.EvcilHayvanlar.ToListAsync(Cancellation));
    }

    [Fact]
    public async Task DatabaseRejectsInvalidWeightWithoutApplicationValidation()
    {
        await using var context = CreateContext();
        var owner = CreateOwner();
        var pet = CreatePet("Örnek");
        pet.Kilo = 0;
        owner.EvcilHayvanlar.Add(pet);
        context.HayvanSahipleri.Add(owner);

        var error = await Assert.ThrowsAsync<DbUpdateException>(
            () => context.SaveChangesAsync(Cancellation));
        Assert.Equal(275,
            Assert.IsType<SqliteException>(error.InnerException).SqliteExtendedErrorCode);
    }

    [Fact]
    public void ValidationRejectsInvalidOwnerAndPetData()
    {
        var owner = CreateOwner();
        owner.Ad = " ";
        owner.Eposta = "gecersiz-adres";
        owner.Telefon = "telefon-degil";
        var ownerErrors = Validate(owner);
        Assert.Contains(ownerErrors, e => e.MemberNames.Contains(nameof(owner.Ad)));
        Assert.Contains(ownerErrors, e => e.MemberNames.Contains(nameof(owner.Eposta)));
        Assert.Contains(ownerErrors, e => e.MemberNames.Contains(nameof(owner.Telefon)));

        var pet = CreatePet("Örnek");
        pet.HayvanSahibiId = 1;
        pet.DogumTarihi = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        Assert.Contains(Validate(pet),
            e => e.MemberNames.Contains(nameof(pet.DogumTarihi)));
        pet.DogumTarihi = null;
        pet.Kilo = -1;
        Assert.Contains(Validate(pet), e => e.MemberNames.Contains(nameof(pet.Kilo)));
    }

    private static List<ValidationResult> Validate(object entity)
    {
        var errors = new List<ValidationResult>();
        Validator.TryValidateObject(entity, new ValidationContext(entity),
            errors, validateAllProperties: true);
        return errors;
    }

    private static HayvanSahibi CreateOwner() => new()
    {
        Ad = "Örnek", Soyad = "Kayıt", Telefon = "05000000000",
        Eposta = "ornek@example.invalid"
    };

    private static EvcilHayvan CreatePet(string name) => new()
    {
        Ad = name, Tur = "Kedi", Kilo = 4.5,
        DogumTarihi = new DateOnly(2022, 5, 1)
    };
}

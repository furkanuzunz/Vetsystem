using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Vetsystem.Data;
using Vetsystem.Models.Identity;
using Xunit;

namespace Vetsystem.Tests;

public class HealthMigrationTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly string[] LegacyTables =
    [
        "HayvanSahipleri", "EvcilHayvanlar", "Klinikler", "KlinikCalismaSaatleri",
        "Hizmetler", "Veterinerler", "Uzmanliklar", "VeterinerUzmanliklari",
        "VeterinerHizmetleri", "VeterinerMusaitlikleri", "AspNetUsers", "AspNetRoles",
        "AspNetUserRoles", "AspNetUserClaims", "AspNetRoleClaims", "AspNetUserLogins",
        "AspNetUserTokens"
    ];

    [Fact]
    public async Task UpgradePreservesEveryOldColumnIdentityLinkAndRelationshipInSeventeenNonEmptyTables()
    {
        await using var connection = new SqliteConnection(
            "Data Source=:memory:;Foreign Keys=True;Pooling=False");
        await connection.OpenAsync(Ct);
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection).Options;
        await using var before = new ApplicationDbContext(options);
        await before.GetService<IMigrator>().MigrateAsync(
            "20261205181403_AddIdentityAndAccountLinks", Ct);
        await SeedOldSchema(connection);

        var snapshots = new Dictionary<string, TableSnapshot>();
        foreach (var table in LegacyTables)
        {
            var columns = await Columns(connection, table);
            var rows = await Rows(connection, table, columns);
            Assert.NotEmpty(rows);
            snapshots.Add(table, new(columns, rows));
        }
        var oldTables = await TableNames(connection);
        await before.Database.MigrateAsync(Ct);

        await using var after = new ApplicationDbContext(options);
        foreach (var (table, snapshot) in snapshots)
            Assert.Equal(snapshot.Rows, await Rows(connection, table, snapshot.Columns));
        var addedTables = (await TableNames(connection)).Except(oldTables).ToArray();
        Assert.Contains("KlinikHastaKayitlari", addedTables);
        Assert.Contains("AsiKayitlari", addedTables);
        Assert.Contains("MuayeneKayitlari", addedTables);
        Assert.Equal(4, addedTables.Length);
        foreach (var table in addedTables)
            Assert.Empty(await Rows(connection, table, await Columns(connection, table)));
        Assert.Empty(await after.Database.GetPendingMigrationsAsync(Ct));
        Assert.NotEqual("20261205181403_AddIdentityAndAccountLinks",
            (await after.Database.GetAppliedMigrationsAsync(Ct)).Last());
        Assert.False(after.Database.HasPendingModelChanges());
        using var check = connection.CreateCommand();
        check.CommandText = "PRAGMA foreign_keys";
        Assert.Equal(1L, await check.ExecuteScalarAsync(Ct));
        check.CommandText = "PRAGMA foreign_key_check";
        await using (var reader = await check.ExecuteReaderAsync(Ct))
            Assert.False(await reader.ReadAsync(Ct));
        check.CommandText = "PRAGMA integrity_check";
        Assert.Equal("ok", await check.ExecuteScalarAsync(Ct));
    }

    private static async Task SeedOldSchema(SqliteConnection connection)
    {
        var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)) + "!aA9";
        var hash = new PasswordHasher<ApplicationUser>().HashPassword(
            new ApplicationUser { Id = "legacy-member" }, password);
        using var command = connection.CreateCommand();
        command.Parameters.AddWithValue("$hash", hash);
        command.Parameters.AddWithValue("$token",
            Convert.ToHexString(RandomNumberGenerator.GetBytes(16)));
        command.CommandText = """
            INSERT INTO AspNetUsers
                (Id,GelistirmeDemoHesabi,UserName,NormalizedUserName,Email,NormalizedEmail,
                 EmailConfirmed,PasswordHash,SecurityStamp,ConcurrencyStamp,
                 PhoneNumberConfirmed,TwoFactorEnabled,LockoutEnabled,AccessFailedCount)
            VALUES('legacy-member',0,'legacy-member@example.invalid','LEGACY-MEMBER@EXAMPLE.INVALID',
                   'legacy-member@example.invalid','LEGACY-MEMBER@EXAMPLE.INVALID',0,$hash,
                   'legacy-stamp-member','legacy-concurrency-member',0,0,1,0),
                  ('legacy-vet',0,'legacy-vet@example.invalid','LEGACY-VET@EXAMPLE.INVALID',
                   'legacy-vet@example.invalid','LEGACY-VET@EXAMPLE.INVALID',0,$hash,
                   'legacy-stamp-vet','legacy-concurrency-vet',0,0,1,0);
            INSERT INTO AspNetRoles (Id,Name,NormalizedName,ConcurrencyStamp)
            VALUES('legacy-role-member','Üye','ÜYE','legacy-role-stamp-member'),
                  ('legacy-role-vet','Veteriner','VETERINER','legacy-role-stamp-vet');
            INSERT INTO AspNetUserRoles (UserId,RoleId)
            VALUES('legacy-member','legacy-role-member'),('legacy-vet','legacy-role-vet');
            INSERT INTO AspNetUserClaims (Id,UserId,ClaimType,ClaimValue)
            VALUES(61,'legacy-member','legacy-fixture','member-value');
            INSERT INTO AspNetRoleClaims (Id,RoleId,ClaimType,ClaimValue)
            VALUES(67,'legacy-role-vet','legacy-fixture','vet-value');
            INSERT INTO AspNetUserLogins (LoginProvider,ProviderKey,ProviderDisplayName,UserId)
            VALUES('ExampleProvider','fixture-provider-key','Kurgusal sağlayıcı','legacy-member');
            INSERT INTO AspNetUserTokens (UserId,LoginProvider,Name,Value)
            VALUES('legacy-member','ExampleProvider','FixtureToken',$token);
            INSERT INTO HayvanSahipleri (Id,Ad,Soyad,Telefon,Eposta,ApplicationUserId)
            VALUES(17,'Eski sahip','Kurgusal','05000000000','legacy-owner@example.invalid','legacy-member');
            INSERT INTO EvcilHayvanlar (Id,Ad,Tur,Irk,DogumTarihi,Kilo,HayvanSahibiId)
            VALUES(23,'Eski pati','Kedi','Örnek ırk','2020-02-03',4.25,17);
            INSERT INTO Klinikler (Id,Ad,Telefon,Eposta,Adres,Aciklama)
            VALUES(31,'Eski klinik','05000000000','legacy-clinic@example.invalid',
                   'Kurgusal adres','Korunacak açıklama');
            INSERT INTO KlinikCalismaSaatleri (Id,KlinikId,Gun,AcilisSaati,KapanisSaati,Kapali)
            VALUES(37,31,1,'09:00:00','18:00:00',0);
            INSERT INTO Hizmetler (Id,Ad,Aciklama, SureDakika,UcretKurus,Aktif,KlinikId)
            VALUES(41,'Eski hizmet','Korunacak hizmet',30,12345,1,31);
            INSERT INTO Veterinerler
                (Id,Ad,Soyad,Telefon,Eposta,Aciklama,Aktif,KlinikId,ApplicationUserId)
            VALUES(43,'Eski hekim','Kurgusal','05000000000','legacy-vet@example.invalid',
                   'Korunacak hekim',1,31,'legacy-vet');
            INSERT INTO Uzmanliklar (Id,Ad,NormalizeAd,Aciklama)
            VALUES(47,'Cerrahi','CERRAHI','Korunacak uzmanlık');
            INSERT INTO VeterinerUzmanliklari (VeterinerId,UzmanlikId) VALUES(43,47);
            INSERT INTO VeterinerHizmetleri (VeterinerId,HizmetId,KlinikId) VALUES(43,41,31);
            INSERT INTO VeterinerMusaitlikleri
                (Id,VeterinerId,Gun,BaslangicSaati,BitisSaati)
            VALUES(53,43,1,'10:00:00','12:00:00');
            """;
        await command.ExecuteNonQueryAsync(Ct);
    }

    private static async Task<string[]> TableNames(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT name FROM sqlite_master WHERE type='table' " +
            "AND name NOT LIKE 'sqlite_%' ORDER BY name";
        var result = new List<string>();
        await using var reader = await command.ExecuteReaderAsync(Ct);
        while (await reader.ReadAsync(Ct)) result.Add(reader.GetString(0));
        return result.ToArray();
    }

    private static async Task<string[]> Columns(SqliteConnection connection, string table)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA table_info(" + Quote(table) + ")";
        var result = new List<string>();
        await using var reader = await command.ExecuteReaderAsync(Ct);
        while (await reader.ReadAsync(Ct)) result.Add(reader.GetString(1));
        return result.ToArray();
    }

    private static async Task<string[]> Rows(SqliteConnection connection, string table, string[] columns)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT " + string.Join(",", columns.Select(Quote)) +
            " FROM " + Quote(table);
        var result = new List<string>();
        await using var reader = await command.ExecuteReaderAsync(Ct);
        while (await reader.ReadAsync(Ct))
        {
            var values = new object?[reader.FieldCount];
            for (var i = 0; i < values.Length; i++)
                values[i] = reader.IsDBNull(i) ? null : reader.GetValue(i);
            result.Add(JsonSerializer.Serialize(values));
        }
        return result.OrderBy(row => row, StringComparer.Ordinal).ToArray();
    }

    private static string Quote(string identifier) => "\"" + identifier.Replace("\"", "\"\"") + "\"";
    private sealed record TableSnapshot(string[] Columns, string[] Rows);
}

using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Vetsystem.Data;
using Xunit;

namespace Vetsystem.Tests;

public class IdentityMigrationTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly string[] ApplicationTables =
    [
        "HayvanSahipleri", "EvcilHayvanlar", "Klinikler", "KlinikCalismaSaatleri",
        "Hizmetler", "Veterinerler", "Uzmanliklar", "VeterinerUzmanliklari",
        "VeterinerHizmetleri", "VeterinerMusaitlikleri"
    ];

    [Fact]
    public async Task IdentityUpgradePreservesEveryColumnAndRelationshipInNonEmptyStageSixDatabase()
    {
        await using var connection = new SqliteConnection(
            "Data Source=:memory:;Foreign Keys=True;Pooling=False");
        await connection.OpenAsync(Ct);
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        await using var before = new ApplicationDbContext(options);
        await before.GetService<IMigrator>().MigrateAsync("20261204101029_AddVeterinarianManagement", Ct);
        using (var insert = connection.CreateCommand())
        {
            // Eski şemada Identity kolonları yoktur; gerçek yükseltme başlangıcı budur.
            insert.CommandText = """
                INSERT INTO HayvanSahipleri (Id,Ad,Soyad,Telefon,Eposta)
                VALUES(17,'Eski sahip','Kurgusal','05000000000','legacy-owner@example.invalid');
                INSERT INTO EvcilHayvanlar (Id,Ad,Tur,Irk,DogumTarihi,Kilo,HayvanSahibiId)
                VALUES(23,'Eski pati','Kedi','Örnek ırk','2020-02-03',4.25,17);
                INSERT INTO Klinikler (Id,Ad,Telefon,Eposta,Adres,Aciklama)
                VALUES(31,'Eski klinik','05000000000','legacy-clinic@example.invalid','Kurgusal adres','Korunacak açıklama');
                INSERT INTO KlinikCalismaSaatleri (Id,KlinikId,Gun,AcilisSaati,KapanisSaati,Kapali)
                VALUES(37,31,1,'09:00:00','18:00:00',0);
                INSERT INTO Hizmetler (Id,Ad,Aciklama, SureDakika,UcretKurus,Aktif,KlinikId)
                VALUES(41,'Eski hizmet','Korunacak hizmet',30,12345,1,31);
                INSERT INTO Veterinerler (Id,Ad,Soyad,Telefon,Eposta,Aciklama,Aktif,KlinikId)
                VALUES(43,'Eski hekim','Kurgusal','05000000000','legacy-vet@example.invalid','Korunacak hekim',1,31);
                INSERT INTO Uzmanliklar (Id,Ad,NormalizeAd,Aciklama)
                VALUES(47,'Cerrahi','CERRAHI','Korunacak uzmanlık');
                INSERT INTO VeterinerUzmanliklari (VeterinerId,UzmanlikId) VALUES(43,47);
                INSERT INTO VeterinerHizmetleri (VeterinerId,HizmetId,KlinikId) VALUES(43,41,31);
                INSERT INTO VeterinerMusaitlikleri (Id,VeterinerId,Gun,BaslangicSaati,BitisSaati)
                VALUES(53,43,1,'10:00:00','12:00:00');
                """;
            await insert.ExecuteNonQueryAsync(Ct);
        }

        var snapshots = new Dictionary<string, TableSnapshot>();
        foreach (var table in ApplicationTables)
        {
            var columns = await Columns(connection, table);
            var rows = await Rows(connection, table, columns);
            Assert.NotEmpty(rows);
            snapshots.Add(table, new(columns, rows));
        }
        await before.Database.MigrateAsync(Ct);

        await using var after = new ApplicationDbContext(options);
        foreach (var (table, snapshot) in snapshots)
            Assert.Equal(snapshot.Rows, await Rows(connection, table, snapshot.Columns));
        Assert.Null((await after.HayvanSahipleri.SingleAsync(Ct)).ApplicationUserId);
        Assert.Null((await after.Veterinerler.SingleAsync(Ct)).ApplicationUserId);
        Assert.Empty(await after.Users.ToListAsync(Ct));
        Assert.Empty(await after.Roles.ToListAsync(Ct));
        Assert.Empty(await after.Database.GetPendingMigrationsAsync(Ct));
        var applied = (await after.Database.GetAppliedMigrationsAsync(Ct)).ToArray();
        Assert.Contains("20261205181403_AddIdentityAndAccountLinks", applied);
        Assert.Equal(after.Database.GetMigrations(), applied);
        Assert.False(after.Database.HasPendingModelChanges());
        using var check = connection.CreateCommand();
        check.CommandText = "PRAGMA foreign_keys";
        Assert.Equal(1L, await check.ExecuteScalarAsync(Ct));
        check.CommandText = "PRAGMA foreign_key_check";
        await using (var rows = await check.ExecuteReaderAsync(Ct)) Assert.False(await rows.ReadAsync(Ct));
        check.CommandText = "PRAGMA integrity_check";
        Assert.Equal("ok", await check.ExecuteScalarAsync(Ct));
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
        command.CommandText = "SELECT " + string.Join(",", columns.Select(Quote)) + " FROM " + Quote(table);
        var result = new List<string>();
        await using var reader = await command.ExecuteReaderAsync(Ct);
        while (await reader.ReadAsync(Ct))
        {
            var values = new object?[reader.FieldCount];
            for (var i = 0; i < values.Length; i++) values[i] = reader.IsDBNull(i) ? null : reader.GetValue(i);
            result.Add(JsonSerializer.Serialize(values));
        }
        return result.OrderBy(row => row, StringComparer.Ordinal).ToArray();
    }

    private static string Quote(string identifier) => "\"" + identifier.Replace("\"", "\"\"") + "\"";
    private sealed record TableSnapshot(string[] Columns, string[] Rows);
}

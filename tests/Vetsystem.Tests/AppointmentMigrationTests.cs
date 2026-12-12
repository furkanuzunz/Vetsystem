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

public class AppointmentMigrationTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly string[] LegacyTables =
    [
        "HayvanSahipleri", "EvcilHayvanlar", "Klinikler", "KlinikCalismaSaatleri",
        "Hizmetler", "Veterinerler", "Uzmanliklar", "VeterinerUzmanliklari",
        "VeterinerHizmetleri", "VeterinerMusaitlikleri", "AspNetUsers", "AspNetRoles",
        "AspNetUserRoles", "AspNetUserClaims", "AspNetRoleClaims", "AspNetUserLogins",
        "AspNetUserTokens", "KlinikHastaKayitlari", "AsiKayitlari", "MuayeneKayitlari"
    ];

    [Fact]
    public async Task UpgradePreservesEveryOldColumnAndRelationshipInTwentyNonEmptyTables()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True;Pooling=False");
        await connection.OpenAsync(Ct);
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        await using var before = new ApplicationDbContext(options);
        await before.GetService<IMigrator>().MigrateAsync("20261209100311_AddHealthRecordsAndClinicPatients", Ct);
        await Seed(connection);
        var snapshots = new Dictionary<string, Snapshot>();
        foreach (var table in LegacyTables)
        {
            var columns = await Columns(connection, table);
            var rows = await Rows(connection, table, columns);
            Assert.NotEmpty(rows); snapshots.Add(table, new(columns, rows));
        }
        await before.Database.MigrateAsync(Ct);
        await using var after = new ApplicationDbContext(options);
        foreach (var (table, original) in snapshots)
            Assert.Equal(original.Rows, await Rows(connection, table, original.Columns));
        Assert.Empty(await after.Randevular.ToListAsync(Ct));
        var note = Assert.Single(await after.MuayeneKayitlari.ToListAsync(Ct));
        Assert.Null(note.RandevuId);
        Assert.All(await after.Klinikler.ToListAsync(Ct), c => Assert.True(c.Aktif));
        Assert.Empty(await after.Database.GetPendingMigrationsAsync(Ct));
        Assert.False(after.Database.HasPendingModelChanges());
        Assert.Contains("20261211204120_AddAppointmentSchedulingAndExamLinks", await after.Database.GetAppliedMigrationsAsync(Ct));
        using var check = connection.CreateCommand();
        check.CommandText = "PRAGMA foreign_keys"; Assert.Equal(1L, await check.ExecuteScalarAsync(Ct));
        check.CommandText = "PRAGMA foreign_key_check";
        await using (var reader = await check.ExecuteReaderAsync(Ct)) Assert.False(await reader.ReadAsync(Ct));
        check.CommandText = "PRAGMA integrity_check"; Assert.Equal("ok", await check.ExecuteScalarAsync(Ct));
        check.CommandText = "SELECT count(*) FROM sqlite_master WHERE type='trigger'";
        Assert.True(Convert.ToInt64(await check.ExecuteScalarAsync(Ct)) >= 7);
    }

    private static async Task Seed(SqliteConnection connection)
    {
        using var cmd = connection.CreateCommand();
        var randomPassword = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)) + "!aA9";
        cmd.Parameters.AddWithValue("$hash", new PasswordHasher<ApplicationUser>().HashPassword(new ApplicationUser(), randomPassword));
        cmd.Parameters.AddWithValue("$token", Convert.ToHexString(RandomNumberGenerator.GetBytes(16)));
        cmd.CommandText = """
            INSERT INTO AspNetUsers
                (Id,GelistirmeDemoHesabi,UserName,NormalizedUserName,Email,NormalizedEmail,
                 EmailConfirmed,PasswordHash,SecurityStamp,ConcurrencyStamp,
                 PhoneNumberConfirmed,TwoFactorEnabled,LockoutEnabled,AccessFailedCount)
            VALUES('appointment-legacy-member',0,'appointment-member@example.invalid','APPOINTMENT-MEMBER@EXAMPLE.INVALID',
                   'appointment-member@example.invalid','APPOINTMENT-MEMBER@EXAMPLE.INVALID',0,$hash,
                   'fixture-member-stamp','fixture-member-concurrency',0,0,1,0),
                  ('appointment-legacy-vet',0,'appointment-vet@example.invalid','APPOINTMENT-VET@EXAMPLE.INVALID',
                   'appointment-vet@example.invalid','APPOINTMENT-VET@EXAMPLE.INVALID',0,$hash,
                   'fixture-vet-stamp','fixture-vet-concurrency',0,0,1,0);
            INSERT INTO AspNetRoles (Id,Name,NormalizedName,ConcurrencyStamp)
            VALUES('fixture-role-member','Üye','ÜYE','fixture-role-stamp-member'),
                  ('fixture-role-vet','Veteriner','VETERINER','fixture-role-stamp-vet');
            INSERT INTO AspNetUserRoles (UserId,RoleId)
            VALUES('appointment-legacy-member','fixture-role-member'),('appointment-legacy-vet','fixture-role-vet');
            INSERT INTO AspNetUserClaims (Id,UserId,ClaimType,ClaimValue)
            VALUES(61,'appointment-legacy-member','fixture','member-value');
            INSERT INTO AspNetRoleClaims (Id,RoleId,ClaimType,ClaimValue)
            VALUES(67,'fixture-role-vet','fixture','vet-value');
            INSERT INTO AspNetUserLogins (LoginProvider,ProviderKey,ProviderDisplayName,UserId)
            VALUES('ExampleProvider','fixture-provider-key','Kurgusal sağlayıcı','appointment-legacy-member');
            INSERT INTO AspNetUserTokens (UserId,LoginProvider,Name,Value)
            VALUES('appointment-legacy-member','ExampleProvider','FixtureToken',$token);
            INSERT INTO HayvanSahipleri (Id,Ad,Soyad,Telefon,Eposta,ApplicationUserId)
            VALUES(17,'Eski sahip','Kurgusal','05000000000','fixture-owner@example.invalid','appointment-legacy-member');
            INSERT INTO EvcilHayvanlar (Id,Ad,Tur,Irk,DogumTarihi,Kilo,HayvanSahibiId)
            VALUES(23,'Eski pati','Kedi','Örnek ırk','2020-02-03',4.25,17);
            INSERT INTO Klinikler (Id,Ad,Telefon,Eposta,Adres,Aciklama)
            VALUES(31,'Eski klinik','05000000000','fixture-clinic@example.invalid','Kurgusal adres','Korunacak açıklama');
            INSERT INTO KlinikCalismaSaatleri (Id,KlinikId,Gun,AcilisSaati,KapanisSaati,Kapali)
            VALUES(37,31,1,'09:00:00','18:00:00',0);
            INSERT INTO Hizmetler (Id,Ad,Aciklama,SureDakika,UcretKurus,Aktif,KlinikId)
            VALUES(41,'Eski hizmet','Korunacak hizmet',30,12345,1,31);
            INSERT INTO Veterinerler
                (Id,Ad,Soyad,Telefon,Eposta,Aciklama,Aktif,KlinikId,ApplicationUserId)
            VALUES(43,'Eski hekim','Kurgusal','05000000000','fixture-vet@example.invalid','Korunacak hekim',1,31,'appointment-legacy-vet');
            INSERT INTO Uzmanliklar (Id,Ad,NormalizeAd,Aciklama)
            VALUES(47,'Cerrahi','CERRAHI','Korunacak uzmanlık');
            INSERT INTO VeterinerUzmanliklari (VeterinerId,UzmanlikId) VALUES(43,47);
            INSERT INTO VeterinerHizmetleri (VeterinerId,HizmetId,KlinikId) VALUES(43,41,31);
            INSERT INTO VeterinerMusaitlikleri (Id,VeterinerId,Gun,BaslangicSaati,BitisSaati)
            VALUES(53,43,1,'10:00:00','12:00:00');
            INSERT INTO KlinikHastaKayitlari (EvcilHayvanId,KlinikId,OlusturanKullaniciId,OlusturulmaZamani)
            VALUES(23,31,'appointment-legacy-vet','2026-12-01 10:00:00+00:00');
            INSERT INTO AsiKayitlari
                (Id,EvcilHayvanId,KlinikId,AsiAdi,UygulamaTarihi,SonrakiDozTarihi,Aciklama,OlusturanKullaniciId,OlusturulmaZamani)
            VALUES(71,23,31,'Kurgusal eski aşı','2026-11-01','2027-01-01','Korunacak aşı açıklaması',
                   'appointment-legacy-vet','2026-12-01 10:00:00+00:00');
            INSERT INTO MuayeneKayitlari
                (Id,EvcilHayvanId,KlinikId,VeterinerId,MuayeneTarihi,Sikayet,KlinikGozlem,TaniNotu,
                 TedaviOneriNotu,Kaynak,OlusturanKullaniciId,OlusturulmaZamani)
            VALUES(73,23,31,43,'2026-11-01','Kurgusal eski başvuru','Kurgusal eski gözlem','Kurgusal eski tanı',
                   'Kurgusal eski öneri',0,'appointment-legacy-vet','2026-12-01 10:00:00+00:00');
            """;
        await cmd.ExecuteNonQueryAsync(Ct);
    }
    private static async Task<string[]> Columns(SqliteConnection connection, string table)
    {
        using var cmd = connection.CreateCommand(); cmd.CommandText = "PRAGMA table_info(" + Quote(table) + ")";
        var result = new List<string>();
        await using var reader = await cmd.ExecuteReaderAsync(Ct);
        while (await reader.ReadAsync(Ct)) result.Add(reader.GetString(1));
        return result.ToArray();
    }
    private static async Task<string[]> Rows(SqliteConnection connection, string table, string[] columns)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT " + string.Join(",", columns.Select(Quote)) + " FROM " + Quote(table);
        var result = new List<string>();
        await using var reader = await cmd.ExecuteReaderAsync(Ct);
        while (await reader.ReadAsync(Ct))
        {
            var values = new object?[reader.FieldCount];
            for (var i = 0; i < values.Length; i++) values[i] = reader.IsDBNull(i) ? null : reader.GetValue(i);
            result.Add(JsonSerializer.Serialize(values));
        }
        return result.OrderBy(x => x, StringComparer.Ordinal).ToArray();
    }
    private static string Quote(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";
    private sealed record Snapshot(string[] Columns, string[] Rows);
}

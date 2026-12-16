using System.Net;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Models.Entities;
using Xunit;

namespace Vetsystem.Tests;

public class ApiReadHttpTests : ApiHttpTestBase
{
    [Theory]
    [InlineData("veterinerler")]
    [InlineData("veteriner")]
    [InlineData("hayvanlar")]
    [InlineData("hayvan")]
    [InlineData("asilar")]
    [InlineData("muayeneler")]
    [InlineData("randevular")]
    [InlineData("randevu")]
    [InlineData("uygun-saatler")]
    [InlineData("raporlar/randevular")]
    [InlineData("raporlar/hizmetler")]
    [InlineData("oturum/antiforgery")]
    public async Task ProductionAnonymousReadsReturn401ProblemInsteadOfLoginRedirect(string kind)
    {
        var path = kind switch
        {
            "veteriner" => $"/api/v1/veterinerler/{Data.Health.VetA}",
            "hayvan" => $"/api/v1/hayvanlar/{Data.Health.PetA}",
            "asilar" or "muayeneler" => $"/api/v1/hayvanlar/{Data.Health.PetA}/{kind}",
            "randevu" => $"/api/v1/randevular/{Data.Own}",
            "uygun-saatler" => AvailabilityPath,
            _ => "/api/v1/" + kind
        };
        using var response = await Client.GetAsync(path, Ct);
        await AssertProblemAsync(response, HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("veterinerler?page=0")]
    [InlineData("veterinerler?pageSize=101")]
    [InlineData("hayvanlar?page=-1")]
    [InlineData("hayvanlar?pageSize=0")]
    [InlineData("hayvanlar?pageSize=-2")]
    [InlineData("randevular?page=wrong")]
    [InlineData("randevular?pageSize=101")]
    [InlineData("randevular?durum=99")]
    [InlineData("randevular?baslangicTarihi=not-a-date")]
    [InlineData("veterinerler?aktif=wrong")]
    public async Task InvalidQueryOrPaginationReturns400ValidationProblem(string query)
    {
        await LoginAsync(Data.Health.Admin);
        using var response = await Client.GetAsync("/api/v1/" + query, Ct);
        await AssertProblemAsync(response, HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("member", 2)]
    [InlineData("vet", 2)]
    [InlineData("admin", 4)]
    public async Task AnimalListCountsOnlyAuthorizedRowsBeforePaging(string role, int total)
    {
        await LoginAsync(role == "admin" ? Data.Health.Admin : role == "vet"
            ? Data.Health.VetAccountA : Data.Health.MemberA);
        var first = await GetJsonAsync("/api/v1/hayvanlar?page=1&pageSize=1");
        var second = await GetJsonAsync("/api/v1/hayvanlar?page=2&pageSize=1");
        Assert.Equal(total, first.GetProperty("toplamKayit").GetInt32());
        Assert.Equal(total, second.GetProperty("toplamKayit").GetInt32());
        Assert.Equal(1, first.GetProperty("page").GetInt32());
        Assert.Equal(1, first.GetProperty("pageSize").GetInt32());
        Assert.Single(Rows(first)); Assert.Single(Rows(second));
        Assert.NotEqual(Ids(first)[0], Ids(second)[0]);
        if (role != "admin")
            Assert.DoesNotContain(Data.Health.PetB, Ids(first).Concat(Ids(second)));
    }

    [Theory]
    [InlineData("member", 3)]
    [InlineData("vet", 3)]
    [InlineData("admin", 5)]
    public async Task AppointmentListUsesOwnerOrAssignedVetScopeBeforeCountAndPage(string role, int total)
    {
        await LoginAsync(role == "admin" ? Data.Health.Admin : role == "vet"
            ? Data.Health.VetAccountA : Data.Health.MemberA);
        var json = await GetJsonAsync("/api/v1/randevular?page=1&pageSize=2");
        Assert.Equal(total, json.GetProperty("toplamKayit").GetInt32());
        Assert.Equal(2, Rows(json).Length);
        if (role != "admin")
        {
            Assert.DoesNotContain(Data.Foreign, Ids(json));
            Assert.DoesNotContain(Data.Peer, Ids(json));
        }
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("/asilar", false)]
    [InlineData("/muayeneler", false)]
    [InlineData("", true)]
    [InlineData("/asilar", true)]
    [InlineData("/muayeneler", true)]
    public async Task MemberCannotReadAnotherOwnersAnimalOrHealthHistory(string suffix, bool otherClinic)
    {
        await LoginAsync(Data.Health.MemberA);
        var pet = otherClinic ? Data.Health.PetB : Data.Health.PeerPet;
        using var response = await Client.GetAsync($"/api/v1/hayvanlar/{pet}{suffix}", Ct);
        await AssertProblemAsync(response, HttpStatusCode.NotFound);
        Assert.DoesNotContain("HttpPetBOnly", await response.Content.ReadAsStringAsync(Ct));
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("/asilar", false)]
    [InlineData("/muayeneler", false)]
    [InlineData("", true)]
    [InlineData("/asilar", true)]
    [InlineData("/muayeneler", true)]
    public async Task VetCannotReadOtherClinicOrUnassignedPatients(string suffix, bool unassigned)
    {
        await LoginAsync(Data.Health.VetAccountA);
        var pet = unassigned ? Data.Health.UnassignedPet : Data.Health.PetB;
        using var response = await Client.GetAsync($"/api/v1/hayvanlar/{pet}{suffix}", Ct);
        await AssertProblemAsync(response, HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("veterinerler")]
    [InlineData("hayvanlar")]
    [InlineData("randevular")]
    [InlineData("asilar")]
    [InlineData("muayeneler")]
    public async Task ReadResponsesContainCamelCaseDtosWithoutIdentityOrEntityNavigations(string kind)
    {
        await LoginAsync(Data.Health.Admin);
        var path = kind is "asilar" or "muayeneler"
            ? $"/api/v1/hayvanlar/{Data.Health.PetA}/{kind}"
            : "/api/v1/" + kind;
        var json = await GetJsonAsync(path);
        AssertDtoJson(json); Assert.NotEmpty(Rows(json));
        if (kind == "randevular")
        {
            var row = Rows(json).Single(x => x.GetProperty("id").GetInt32() == Data.Own);
            Assert.Equal(Data.Date.ToString("yyyy-MM-dd"), row.GetProperty("randevuTarihi").GetString());
            Assert.Equal("11:00:00", row.GetProperty("baslangicSaati").GetString());
            Assert.Equal("OnayBekliyor", row.GetProperty("durum").GetString());
            Assert.Equal(123.45m, row.GetProperty("hizmetUcreti").GetDecimal());
        }
    }

    [Fact]
    public async Task AuthorizedAnimalDetailUsesDateOnlyAndDoesNotExposeOwnerAccount()
    {
        await using (var db = Data.Host.Database())
        {
            var pet = await db.EvcilHayvanlar.SingleAsync(x => x.Id == Data.Health.PetA, Ct);
            pet.DogumTarihi = new DateOnly(2020, 2, 29); await db.SaveChangesAsync(Ct);
        }
        await LoginAsync(Data.Health.MemberA);
        var json = await GetJsonAsync($"/api/v1/hayvanlar/{Data.Health.PetA}");
        Assert.Equal("2020-02-29", json.GetProperty("dogumTarihi").GetString());
        Assert.Equal(Data.Health.PetA, json.GetProperty("id").GetInt32());
        AssertDtoJson(json);
    }

    [Theory]
    [InlineData("asilar", 5)]
    [InlineData("muayeneler", 6)]
    public async Task HealthDatesAreInclusiveAndExcludedDatesReturnAnEmptyPage(string kind, int age)
    {
        await LoginAsync(Data.Health.MemberA);
        var date = Data.Health.Today.AddDays(-age).ToString("yyyy-MM-dd");
        var path = $"/api/v1/hayvanlar/{Data.Health.PetA}/{kind}";
        var included = await GetJsonAsync(path + $"?baslangicTarihi={date}&bitisTarihi={date}");
        Assert.Single(Rows(included)); Assert.Equal(1, included.GetProperty("toplamKayit").GetInt32());
        var excluded = await GetJsonAsync(path + $"?baslangicTarihi={Data.Health.Today:yyyy-MM-dd}");
        Assert.Empty(Rows(excluded)); Assert.Equal(0, excluded.GetProperty("toplamKayit").GetInt32());
    }

    [Theory]
    [InlineData("asilar")]
    [InlineData("muayeneler")]
    public async Task ASharedPatientDoesNotLeakAnotherClinicsHealthRecordsToVet(string kind)
    {
        await using (var db = Data.Host.Database())
        {
            db.KlinikHastaKayitlari.Add(new KlinikHastaKaydi
            {
                EvcilHayvanId = Data.Health.PetA, KlinikId = Data.Health.ClinicB,
                OlusturanKullaniciId = Data.Health.Admin.Id, OlusturulmaZamani = DateTimeOffset.UtcNow
            });
            if (kind == "asilar") db.AsiKayitlari.Add(new AsiKaydi
            {
                EvcilHayvanId = Data.Health.PetA, KlinikId = Data.Health.ClinicB,
                AsiAdi = "ApiOtherClinicVaccineOnly", UygulamaTarihi = Data.Health.Today,
                OlusturanKullaniciId = Data.Health.VetAccountB.Id, OlusturulmaZamani = DateTimeOffset.UtcNow
            });
            else db.MuayeneKayitlari.Add(new MuayeneKaydi
            {
                EvcilHayvanId = Data.Health.PetA, KlinikId = Data.Health.ClinicB,
                VeterinerId = Data.Health.VetB, MuayeneTarihi = Data.Health.Today,
                Sikayet = "ApiOtherClinicExaminationOnly", Kaynak = MuayeneKaynakTuru.GecmisKayit,
                OlusturanKullaniciId = Data.Health.VetAccountB.Id, OlusturulmaZamani = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync(Ct);
        }
        await LoginAsync(Data.Health.VetAccountA);
        var json = await GetJsonAsync($"/api/v1/hayvanlar/{Data.Health.PetA}/{kind}");
        Assert.Single(Rows(json)); Assert.Equal(1, json.GetProperty("toplamKayit").GetInt32());
        Assert.DoesNotContain("ApiOtherClinic", json.GetRawText());
    }

    [Fact]
    public async Task MemberAnimalSearchCannotRevealForeignRowsOrTheirCount()
    {
        await LoginAsync(Data.Health.MemberA);
        var json = await GetJsonAsync("/api/v1/hayvanlar?arama=HttpPetBOnly");
        Assert.Empty(Rows(json)); Assert.Equal(0, json.GetProperty("toplamKayit").GetInt32());
    }

    [Fact]
    public async Task AnimalTypeFilterIsCombinedWithAuthorization()
    {
        await LoginAsync(Data.Health.MemberA);
        var dogs = await GetJsonAsync("/api/v1/hayvanlar?tur=Köpek");
        Assert.Empty(Rows(dogs)); Assert.Equal(0, dogs.GetProperty("toplamKayit").GetInt32());
        var cats = await GetJsonAsync("/api/v1/hayvanlar?tur=Kedi");
        Assert.Equal(2, cats.GetProperty("toplamKayit").GetInt32());
    }

    [Theory]
    [InlineData("member", 2)]
    [InlineData("vet", 1)]
    [InlineData("admin", 3)]
    public async Task VeterinarianListsRespectBookingAndAccountScope(string role, int total)
    {
        await LoginAsync(role == "admin" ? Data.Health.Admin : role == "vet"
            ? Data.Health.VetAccountA : Data.Health.MemberA);
        var json = await GetJsonAsync("/api/v1/veterinerler");
        Assert.Equal(total, json.GetProperty("toplamKayit").GetInt32());
        if (role == "vet") Assert.Equal(Data.Health.VetA, Assert.Single(Ids(json)));
        if (role == "member") Assert.DoesNotContain(Data.Health.VetB, Ids(json));
    }

    [Theory]
    [InlineData("arama")]
    [InlineData("hizmet")]
    [InlineData("uzmanlik")]
    [InlineData("aktif")]
    public async Task VeterinarianFiltersRunAgainstRealSqliteData(string filter)
    {
        await LoginAsync(Data.Health.Admin);
        string query;
        if (filter == "arama") query = "arama=HttpVetAOnly";
        else if (filter == "hizmet") query = $"hizmetId={Data.ForeignServiceId}";
        else if (filter == "uzmanlik")
        {
            await using var db = Data.Host.Database();
            var specialty = new Uzmanlik { Ad = "ApiSurgeryOnly" };
            db.Uzmanliklar.Add(specialty); await db.SaveChangesAsync(Ct);
            db.VeterinerUzmanliklari.Add(new VeterinerUzmanlik
            { VeterinerId = Data.Health.VetA, UzmanlikId = specialty.Id });
            await db.SaveChangesAsync(Ct); query = $"uzmanlikId={specialty.Id}";
        }
        else
        {
            await using var db = Data.Host.Database();
            var vet = await db.Veterinerler.SingleAsync(x => x.Id == Data.Health.VetB, Ct);
            vet.Aktif = false; await db.SaveChangesAsync(Ct); query = "aktif=false";
        }
        var json = await GetJsonAsync("/api/v1/veterinerler?" + query);
        var id = filter is "hizmet" or "aktif" ? Data.Health.VetB : Data.Health.VetA;
        Assert.Equal(id, Assert.Single(Ids(json)));
        Assert.Equal(1, json.GetProperty("toplamKayit").GetInt32());
    }

    [Fact]
    public async Task EqualAnimalNamesStillGiveStableNonoverlappingPages()
    {
        await using (var db = Data.Host.Database())
        {
            foreach (var pet in await db.EvcilHayvanlar.ToListAsync(Ct)) pet.Ad = "ApiSameName";
            await db.SaveChangesAsync(Ct);
        }
        await LoginAsync(Data.Health.Admin);
        var all = await GetJsonAsync("/api/v1/hayvanlar?pageSize=100");
        var ids = new List<int>();
        for (var page = 1; page <= 4; page++)
            ids.AddRange(Ids(await GetJsonAsync($"/api/v1/hayvanlar?page={page}&pageSize=1")));
        Assert.Equal(Ids(all), ids); Assert.Equal(4, ids.Distinct().Count());
        Assert.Equal(ids.OrderBy(x => x), ids);
        Assert.Empty(Rows(await GetJsonAsync("/api/v1/hayvanlar?page=5&pageSize=1")));
    }
}

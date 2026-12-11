using System.Net;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Models.Entities;
using Vetsystem.Security;
using Xunit;

namespace Vetsystem.Tests;

// Gerçek Identity cookie'si ve antiforgery ile çalışır; sahte giriş şeması yoktur.
public class HealthHttpTests : IAsyncLifetime
{
    private HealthHttpData _data = null!;
    private HttpClient _client = null!;
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _data = await HealthHttpData.CreateAsync("Production", Ct);
        _client = _data.Host.NewClient();
    }
    public async ValueTask DisposeAsync()
    { _client.Dispose(); await _data.DisposeAsync(); }

    [Theory]
    [InlineData("vaccines-index")]
    [InlineData("exams-index")]
    [InlineData("patients-index")]
    [InlineData("vaccine-detail")]
    [InlineData("exam-detail")]
    [InlineData("patient-detail")]
    public async Task AnonymousHealthReadsRequireLogin(string kind)
    {
        var path = kind switch
        {
            "vaccines-index" => "/AsiKayitlari",
            "exams-index" => "/MuayeneKayitlari",
            "patients-index" => "/KlinikHastalar",
            "vaccine-detail" => $"/AsiKayitlari/Details/{_data.VaccineA}",
            "exam-detail" => $"/MuayeneKayitlari/Details/{_data.ExaminationA}",
            _ => $"/KlinikHastalar/Details/{_data.PetA}"
        };
        using var response = await _client.GetAsync(path, Ct);
        IdentityHttpTests.AssertLoginRedirect(response);
    }

    [Fact]
    public async Task MemberListsDetailsAndExistingPetPageShowOnlyTheirOwnRealHealthHistory()
    {
        await Login(_data.MemberA);
        var vaccines = await Html("/AsiKayitlari");
        Assert.Contains("HttpVaccineAOnly", vaccines);
        Assert.DoesNotContain("HttpVaccineBOnly", vaccines);
        Assert.DoesNotContain("HttpPeerVaccineOnly", vaccines);
        Assert.DoesNotContain("/AsiKayitlari/Create", vaccines);
        var exams = await Html("/MuayeneKayitlari");
        Assert.Contains("HttpExamAOnly", exams);
        Assert.DoesNotContain("HttpExamBOnly", exams);
        Assert.DoesNotContain("HttpPeerExamOnly", exams);
        var details = await Html($"/EvcilHayvanlar/Details/{_data.PetA}");
        Assert.Contains("Aşı geçmişi", details); Assert.Contains("Muayene geçmişi", details);
        Assert.Contains("HttpVaccineAOnly", details); Assert.Contains("HttpExamAOnly", details);
        var empty = await Html($"/EvcilHayvanlar/Details/{_data.UnassignedPet}");
        Assert.Contains("Henüz aşı kaydı yok", empty);
        Assert.Contains("Henüz muayene kaydı yok", empty);
    }

    [Theory]
    [InlineData("vaccine")]
    [InlineData("examination")]
    [InlineData("patient")]
    public async Task MemberChangingHealthUrlIdsCannotReadAnotherOwnersData(string kind)
    {
        await Login(_data.MemberA);
        var path = kind switch
        {
            "vaccine" => $"/AsiKayitlari/Details/{_data.VaccineB}",
            "examination" => $"/MuayeneKayitlari/Details/{_data.ExaminationB}",
            _ => $"/KlinikHastalar/Details/{_data.PetB}"
        };
        using var response = await _client.GetAsync(path, Ct);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync(Ct);
        Assert.DoesNotContain("HttpVaccineBOnly", html);
        Assert.DoesNotContain("HttpExamBOnly", html);
        Assert.DoesNotContain("HttpPetBOnly", html);
    }

    [Theory]
    [InlineData("vaccine-create")]
    [InlineData("vaccine-edit")]
    [InlineData("vaccine-delete")]
    [InlineData("exam-create")]
    [InlineData("exam-edit")]
    [InlineData("exam-delete")]
    [InlineData("patient-create")]
    [InlineData("patient-delete")]
    public async Task MemberCannotWriteClinicalDataEvenWithAValidAntiforgeryToken(string action)
    {
        await Login(_data.MemberA);
        using var response = await IdentityTestHost.FormPostAsync(_client,
            ActionPath(action), _data.ExaminationForm(), Ct, "/Hesap/Profil");
        AssertDenied(response);
        await AssertOriginalHealthRows();
    }

    [Fact]
    public async Task VetReadsOwnClinicPatientFilesWithoutGainingGeneralOwnerCrud()
    {
        await Login(_data.VetAccountA);
        var patients = await Html("/KlinikHastalar");
        Assert.Contains("HttpPetAOnly", patients); Assert.Contains("HttpPeerPetOnly", patients);
        Assert.DoesNotContain("HttpPetBOnly", patients);
        Assert.DoesNotContain("HttpUnassignedPetOnly", patients);
        var vaccines = await Html("/AsiKayitlari");
        Assert.Contains("HttpVaccineAOnly", vaccines);
        Assert.Contains("HttpPeerVaccineOnly", vaccines);
        Assert.DoesNotContain("HttpVaccineBOnly", vaccines);
        var ownPatient = await Html($"/KlinikHastalar/Details/{_data.PetA}");
        Assert.Contains("HttpVaccineAOnly", ownPatient); Assert.Contains("HttpExamAOnly", ownPatient);
        using var oldCrud = await _client.GetAsync($"/EvcilHayvanlar/Details/{_data.PetA}", Ct);
        AssertDenied(oldCrud);
    }

    [Theory]
    [InlineData("vaccine")]
    [InlineData("examination")]
    [InlineData("patient")]
    public async Task VetChangingUrlToAnotherClinicCannotReadHealthData(string kind)
    {
        await Login(_data.VetAccountA);
        var path = kind switch
        {
            "vaccine" => $"/AsiKayitlari/Details/{_data.VaccineB}",
            "examination" => $"/MuayeneKayitlari/Details/{_data.ExaminationB}",
            _ => $"/KlinikHastalar/Details/{_data.PetB}"
        };
        using var response = await _client.GetAsync(path, Ct);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("vaccine", false)]
    [InlineData("vaccine", true)]
    [InlineData("examination", false)]
    [InlineData("examination", true)]
    public async Task VetCannotUpdateAnotherAuthorsOrAnotherClinicsHealthRecord(
        string kind, bool foreignClinic)
    {
        await Login(_data.VetAccountA);
        var prefix = kind == "vaccine" ? "/AsiKayitlari" : "/MuayeneKayitlari";
        var id = kind == "vaccine"
            ? foreignClinic ? _data.VaccineB : _data.PeerVaccine
            : foreignClinic ? _data.ExaminationB : _data.PeerExamination;
        var pet = foreignClinic ? _data.PetB : _data.PeerPet;
        var clinic = foreignClinic ? _data.ClinicB : _data.ClinicA;
        var input = kind == "vaccine" ? _data.VaccineForm(pet, clinic)
            : _data.ExaminationForm(pet, clinic, foreignClinic ? _data.VetB : _data.VetPeer);
        using var result = await IdentityTestHost.FormPostAsync(_client,
            $"{prefix}/Edit/{id}", input, Ct, prefix + "/Create");
        if (foreignClinic) Assert.Equal(HttpStatusCode.NotFound, result.StatusCode);
        else AssertDenied(result);
        await AssertOriginalHealthRows();
    }

    [Theory]
    [InlineData("vaccine")]
    [InlineData("examination")]
    public async Task VetCannotDeleteEvenTheirOwnClinicalRecord(string kind)
    {
        await Login(_data.VetAccountA);
        var path = kind == "vaccine" ? $"/AsiKayitlari/Delete/{_data.VaccineA}"
            : $"/MuayeneKayitlari/Delete/{_data.ExaminationA}";
        using var get = await _client.GetAsync(path, Ct); AssertDenied(get);
        using var post = await IdentityTestHost.FormPostAsync(_client, path,
            new Dictionary<string, string>(), Ct, "/Hesap/Profil");
        AssertDenied(post); await AssertOriginalHealthRows();
    }

    [Fact]
    public async Task VetCannotImpersonatePeerButOwnVisitIgnoresForgedCreatorAndAppointmentFields()
    {
        await Login(_data.VetAccountA);
        using var denied = await IdentityTestHost.FormPostAsync(_client,
            "/MuayeneKayitlari/Create", _data.ExaminationForm(vet: _data.VetPeer), Ct);
        Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
        var input = _data.ExaminationForm();
        input["OlusturanKullaniciId"] = _data.Admin.Id;
        input["Kaynak"] = "1"; input["RandevuId"] = "999";
        input["Id"] = _data.ExaminationB.ToString();
        using var created = await IdentityTestHost.FormPostAsync(_client,
            "/MuayeneKayitlari/Create", input, Ct);
        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        await using var db = _data.Host.Database();
        var saved = await db.MuayeneKayitlari.SingleAsync(x => x.Sikayet == "HttpCreatedExam", Ct);
        Assert.Equal(_data.VetAccountA.Id, saved.OlusturanKullaniciId);
        Assert.Equal(_data.VetA, saved.VeterinerId);
        Assert.Equal(MuayeneKaynakTuru.GecmisKayit, saved.Kaynak);
        Assert.Equal(_data.PetA, saved.EvcilHayvanId); Assert.Equal(_data.ClinicA, saved.KlinikId);
        Assert.Equal(4, await db.MuayeneKayitlari.CountAsync(Ct));
        Assert.Equal("HttpExamBOnly", (await db.MuayeneKayitlari.SingleAsync(
            x => x.Id == _data.ExaminationB, Ct)).Sikayet);
    }

    [Theory]
    [InlineData("vaccine")]
    [InlineData("examination")]
    public async Task AdminCanUseRealCreateDetailEditAndConfirmedDeleteFlow(string kind)
    {
        await Login(_data.Admin);
        var prefix = kind == "vaccine" ? "/AsiKayitlari" : "/MuayeneKayitlari";
        var input = kind == "vaccine" ? _data.VaccineForm() : _data.ExaminationForm();
        input["OlusturanKullaniciId"] = _data.MemberB.Id;
        input["OlusturulmaZamani"] = "2001-01-01T00:00:00Z";
        input["Kaynak"] = "1"; input["RandevuId"] = "999";
        using var created = await IdentityTestHost.FormPostAsync(_client, prefix + "/Create", input, Ct);
        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        var id = IdFrom(created);
        Assert.Contains(kind == "vaccine" ? "HttpCreatedVaccine" : "HttpCreatedExam",
            await Html($"{prefix}/Details/{id}"));
        input[kind == "vaccine" ? "AsiAdi" : "Sikayet"] = "HttpUpdatedRecord";
        input["Id"] = (kind == "vaccine" ? _data.VaccineB : _data.ExaminationB).ToString();
        using var edit = await IdentityTestHost.FormPostAsync(_client,
            $"{prefix}/Edit/{id}", input, Ct);
        Assert.Equal(HttpStatusCode.Redirect, edit.StatusCode);
        Assert.Contains("HttpUpdatedRecord", await Html($"{prefix}/Details/{id}"));
        using (var getDelete = await _client.GetAsync($"{prefix}/Delete/{id}", Ct))
            Assert.Equal(HttpStatusCode.OK, getDelete.StatusCode);
        await using (var db = _data.Host.Database())
        {
            if (kind == "vaccine")
            {
                var item = await db.AsiKayitlari.SingleAsync(x => x.Id == id, Ct);
                Assert.Equal(_data.Admin.Id, item.OlusturanKullaniciId);
                Assert.True(item.OlusturulmaZamani.Year > 2001);
                Assert.Equal("HttpVaccineBOnly", (await db.AsiKayitlari.SingleAsync(
                    x => x.Id == _data.VaccineB, Ct)).AsiAdi);
            }
            else
            {
                var item = await db.MuayeneKayitlari.SingleAsync(x => x.Id == id, Ct);
                Assert.Equal(_data.Admin.Id, item.OlusturanKullaniciId);
                Assert.Equal(MuayeneKaynakTuru.GecmisKayit, item.Kaynak);
                Assert.True(item.OlusturulmaZamani.Year > 2001);
                Assert.Equal("HttpExamBOnly", (await db.MuayeneKayitlari.SingleAsync(
                    x => x.Id == _data.ExaminationB, Ct)).Sikayet);
            }
        }
        using var deleted = await IdentityTestHost.FormPostAsync(_client,
            $"{prefix}/Delete/{id}", new Dictionary<string, string>(), Ct);
        Assert.Equal(HttpStatusCode.Redirect, deleted.StatusCode);
        using var gone = await _client.GetAsync($"{prefix}/Details/{id}", Ct);
        Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);
    }

    [Theory]
    [InlineData("vaccine", "future")]
    [InlineData("vaccine", "missing-date")]
    [InlineData("vaccine", "wrong-pet")]
    [InlineData("examination", "future")]
    [InlineData("examination", "missing-date")]
    [InlineData("examination", "wrong-pet")]
    public async Task InvalidHealthPostShowsValidationOr404WithoutPersisting(string kind, string error)
    {
        await Login(_data.Admin);
        var prefix = kind == "vaccine" ? "/AsiKayitlari" : "/MuayeneKayitlari";
        var input = kind == "vaccine" ? _data.VaccineForm() : _data.ExaminationForm();
        var dateField = kind == "vaccine" ? "UygulamaTarihi" : "MuayeneTarihi";
        if (error == "future")
        {
            input[dateField] = _data.Today.AddDays(365).ToString("yyyy-MM-dd");
            if (kind == "vaccine") input["SonrakiDozTarihi"] = _data.Today.AddDays(400).ToString("yyyy-MM-dd");
        }
        else if (error == "missing-date") input[dateField] = "";
        else input["EvcilHayvanId"] = int.MaxValue.ToString();
        using var response = await IdentityTestHost.FormPostAsync(_client, prefix + "/Create", input, Ct);
        Assert.Equal(error == "wrong-pet" ? HttpStatusCode.NotFound : HttpStatusCode.OK,
            response.StatusCode);
        if (error != "wrong-pet")
        {
            var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync(Ct));
            Assert.Contains("HttpPetAOnly", html); Assert.Contains("HttpClinicAOnly", html);
            Assert.Contains("text-danger", html);
        }
        await AssertOriginalHealthRows();
    }

    [Theory]
    [InlineData("vaccine")]
    [InlineData("examination")]
    public async Task AdminCannotMoveClinicalHistoryWithForgedPetAndClinicIds(string kind)
    {
        await Login(_data.Admin);
        var prefix = kind == "vaccine" ? "/AsiKayitlari" : "/MuayeneKayitlari";
        var id = kind == "vaccine" ? _data.VaccineA : _data.ExaminationA;
        var input = kind == "vaccine" ? _data.VaccineForm(_data.PetB, _data.ClinicB)
            : _data.ExaminationForm(_data.PetB, _data.ClinicB, _data.VetB);
        using var result = await IdentityTestHost.FormPostAsync(_client, $"{prefix}/Edit/{id}", input, Ct);
        Assert.Equal(HttpStatusCode.OK, result.StatusCode);
        await AssertOriginalHealthRows();
    }

    [Fact]
    public async Task AdminMayExplicitlyBindAndUnbindOnlyAnEmptyPatientFile()
    {
        await Login(_data.Admin);
        var input = new Dictionary<string, string>
        {
            ["EvcilHayvanId"] = _data.UnassignedPet.ToString(), ["KlinikId"] = _data.ClinicA.ToString(),
            ["OlusturanKullaniciId"] = _data.VetAccountB.Id
        };
        using var created = await IdentityTestHost.FormPostAsync(_client, "/KlinikHastalar/Create", input, Ct);
        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        var delete = $"/KlinikHastalar/Delete/{_data.UnassignedPet}?klinikId={_data.ClinicA}";
        using (var get = await _client.GetAsync(delete, Ct)) Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        await using (var db = _data.Host.Database())
        {
            var row = await db.KlinikHastaKayitlari.SingleAsync(x => x.EvcilHayvanId == _data.UnassignedPet, Ct);
            Assert.Equal(_data.Admin.Id, row.OlusturanKullaniciId);
        }
        using var removed = await IdentityTestHost.FormPostAsync(_client, delete,
            new Dictionary<string, string> { ["id"] = _data.PetB.ToString(), ["klinikId"] = _data.ClinicB.ToString() }, Ct);
        Assert.Equal(HttpStatusCode.Redirect, removed.StatusCode);
        await using var read = _data.Host.Database();
        Assert.False(await read.KlinikHastaKayitlari.AnyAsync(x => x.EvcilHayvanId == _data.UnassignedPet, Ct));
        Assert.True(await read.KlinikHastaKayitlari.AnyAsync(x => x.EvcilHayvanId == _data.PetB && x.KlinikId == _data.ClinicB, Ct));
        using var protectedHistory = await IdentityTestHost.FormPostAsync(_client,
            $"/KlinikHastalar/Delete/{_data.PetA}?klinikId={_data.ClinicA}", new Dictionary<string, string>(), Ct);
        Assert.Equal(HttpStatusCode.OK, protectedHistory.StatusCode);
        Assert.Contains("Sağlık geçmişi bulunan", WebUtility.HtmlDecode(await protectedHistory.Content.ReadAsStringAsync(Ct)));
    }

    [Theory]
    [InlineData("vaccine-create")]
    [InlineData("vaccine-edit")]
    [InlineData("vaccine-delete")]
    [InlineData("exam-create")]
    [InlineData("exam-edit")]
    [InlineData("exam-delete")]
    [InlineData("patient-create")]
    [InlineData("patient-delete")]
    public async Task HealthPostActionsRequireAntiforgeryEvenForAnAdmin(string action)
    {
        await Login(_data.Admin);
        using var response = await _client.PostAsync(ActionPath(action),
            new FormUrlEncodedContent(_data.ExaminationForm()), Ct);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await AssertOriginalHealthRows();
    }

    [Theory]
    [InlineData("/AsiKayitlari/Details/2147483647")]
    [InlineData("/MuayeneKayitlari/Details/2147483647")]
    [InlineData("/KlinikHastalar/Details/2147483647")]
    public async Task UnknownHealthIdsReturn404(string path)
    {
        await Login(_data.Admin);
        using var response = await _client.GetAsync(path, Ct);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task HealthFiltersUseDatabaseRowsAndExcludeOtherPetAndVeterinarianRecords()
    {
        await Login(_data.Admin);
        var vaccines = await Html($"/AsiKayitlari?evcilHayvanId={_data.PetA}&eskiTarihten=true&yaklasanlar=true");
        Assert.Contains("HttpVaccineAOnly", vaccines); Assert.DoesNotContain("HttpVaccineBOnly", vaccines);
        Assert.DoesNotContain("HttpPeerVaccineOnly", vaccines);
        var exams = await Html($"/MuayeneKayitlari?evcilHayvanId={_data.PetA}&veterinerId={_data.VetA}");
        Assert.Contains("HttpExamAOnly", exams); Assert.DoesNotContain("HttpExamBOnly", exams);
        Assert.DoesNotContain("HttpPeerExamOnly", exams);
    }

    [Fact]
    public async Task ClinicalNotesAreHtmlEncodedWhenReadBack()
    {
        await Login(_data.Admin);
        var input = _data.ExaminationForm();
        input["TaniNotu"] = "<script>alert('fixture')</script>";
        using var saved = await IdentityTestHost.FormPostAsync(_client,
            "/MuayeneKayitlari/Create", input, Ct);
        Assert.Equal(HttpStatusCode.Redirect, saved.StatusCode);
        using var page = await _client.GetAsync($"/MuayeneKayitlari/Details/{IdFrom(saved)}", Ct);
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        var html = await page.Content.ReadAsStringAsync(Ct);
        Assert.Contains("&lt;script&gt;", html);
        Assert.DoesNotContain("<script>alert('fixture')</script>", html);
    }

    private string ActionPath(string action) => action switch
    {
        "vaccine-create" => "/AsiKayitlari/Create",
        "vaccine-edit" => $"/AsiKayitlari/Edit/{_data.VaccineA}",
        "vaccine-delete" => $"/AsiKayitlari/Delete/{_data.VaccineA}",
        "exam-create" => "/MuayeneKayitlari/Create",
        "exam-edit" => $"/MuayeneKayitlari/Edit/{_data.ExaminationA}",
        "exam-delete" => $"/MuayeneKayitlari/Delete/{_data.ExaminationA}",
        "patient-create" => "/KlinikHastalar/Create",
        _ => $"/KlinikHastalar/Delete/{_data.PetA}?klinikId={_data.ClinicA}"
    };

    private async Task Login(TestAccount account)
    {
        using var response = await IdentityTestHost.LoginAsync(_client, account, Ct);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }
    private async Task<string> Html(string path)
    {
        using var response = await _client.GetAsync(path, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync(Ct));
    }
    private async Task AssertOriginalHealthRows()
    {
        await using var db = _data.Host.Database();
        Assert.Equal(3, await db.AsiKayitlari.CountAsync(Ct));
        Assert.Equal(3, await db.MuayeneKayitlari.CountAsync(Ct));
        Assert.Equal("HttpVaccineAOnly", (await db.AsiKayitlari.SingleAsync(x => x.Id == _data.VaccineA, Ct)).AsiAdi);
        Assert.Equal("HttpVaccineBOnly", (await db.AsiKayitlari.SingleAsync(x => x.Id == _data.VaccineB, Ct)).AsiAdi);
        Assert.Equal("HttpPeerVaccineOnly", (await db.AsiKayitlari.SingleAsync(x => x.Id == _data.PeerVaccine, Ct)).AsiAdi);
        Assert.Equal("HttpExamAOnly", (await db.MuayeneKayitlari.SingleAsync(x => x.Id == _data.ExaminationA, Ct)).Sikayet);
        Assert.Equal("HttpExamBOnly", (await db.MuayeneKayitlari.SingleAsync(x => x.Id == _data.ExaminationB, Ct)).Sikayet);
        Assert.Equal("HttpPeerExamOnly", (await db.MuayeneKayitlari.SingleAsync(x => x.Id == _data.PeerExamination, Ct)).Sikayet);
    }
    private static int IdFrom(HttpResponseMessage response)
    {
        var uri = new Uri(new Uri("https://localhost"), response.Headers.Location!);
        return int.Parse(uri.Segments.Last().Trim('/'));
    }
    private static void AssertDenied(HttpResponseMessage response)
    {
        if (response.StatusCode == HttpStatusCode.Forbidden) return;
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var uri = new Uri(new Uri("https://localhost"), response.Headers.Location!);
        Assert.Equal("localhost", uri.Host); Assert.Equal("/Hesap/ErisimEngellendi", uri.AbsolutePath);
    }
}

public class HealthEnvironmentHttpTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("Development", "Admin")]
    [InlineData("Development", "Veteriner")]
    [InlineData("Development", "Üye")]
    [InlineData("Production", "Admin")]
    [InlineData("Production", "Veteriner")]
    [InlineData("Production", "Üye")]
    public async Task HealthReadAndWriteRolesAreEnforcedInBothEnvironments(string environment, string role)
    {
        await using var d = await HealthHttpData.CreateAsync(environment, Ct);
        using var client = d.Host.NewClient();
        var account = role == Roller.Admin ? d.Admin : role == Roller.Veteriner ? d.VetAccountA : d.MemberA;
        using var login = await IdentityTestHost.LoginAsync(client, account, Ct);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        using var read = await client.GetAsync($"/AsiKayitlari/Details/{d.VaccineA}", Ct);
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        using var write = await client.GetAsync("/AsiKayitlari/Create", Ct);
        if (role == Roller.Uye)
        {
            Assert.Equal(HttpStatusCode.Redirect, write.StatusCode);
            Assert.Contains("/Hesap/ErisimEngellendi", write.Headers.Location!.OriginalString);
        }
        else Assert.Equal(HttpStatusCode.OK, write.StatusCode);
        using var delete = await client.GetAsync($"/MuayeneKayitlari/Delete/{d.ExaminationA}", Ct);
        if (role == Roller.Admin) Assert.Equal(HttpStatusCode.OK, delete.StatusCode);
        else
        {
            Assert.Equal(HttpStatusCode.Redirect, delete.StatusCode);
            Assert.Contains("/Hesap/ErisimEngellendi", delete.Headers.Location!.OriginalString);
        }
    }
}

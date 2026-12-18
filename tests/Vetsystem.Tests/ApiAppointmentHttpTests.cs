using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Models.Entities;
using Xunit;

namespace Vetsystem.Tests;

public class ApiAppointmentHttpTests : ApiHttpTestBase
{
    [Fact]
    public async Task VetCannotBypassMvcCreationRestrictionThroughTheApi()
    {
        await LoginAsync(Data.Health.VetAccountA);
        using var response = await PostAsync("/api/v1/randevular", CreateBody());
        await AssertProblemAsync(response, HttpStatusCode.NotFound);
        await AssertOriginalAppointmentsAsync();
    }

    [Fact]
    public async Task AnonymousJsonMutationReturns401WithoutCsrfOrLoginRedirect()
    {
        using var response = await PostAsync("/api/v1/randevular", CreateBody(), csrf: false);
        await AssertProblemAsync(response, HttpStatusCode.Unauthorized);
        await AssertOriginalAppointmentsAsync();
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("invalid")]
    [InlineData("other-session")]
    public async Task CookieAloneOrInvalidAntiforgeryCannotCreateAnAppointment(string kind)
    {
        await LoginAsync(Data.Health.MemberA);
        string? token = null;
        if (kind == "invalid") token = "invalid-csrf-test-value";
        if (kind == "other-session")
        {
            using var other = Data.Host.NewClient(); await LoginAsync(Data.Health.MemberB, other);
            token = await TokenAsync(other);
        }
        using var response = await PostAsync("/api/v1/randevular", CreateBody(),
            csrf: kind != "missing", token: token);
        await AssertProblemAsync(response, HttpStatusCode.BadRequest);
        await AssertOriginalAppointmentsAsync();
    }

    [Fact]
    public async Task TokenEndpointIsNotCacheableAndDoesNotChangeAppointments()
    {
        await LoginAsync(Data.Health.MemberA);
        using var response = await Client.GetAsync("/api/v1/oturum/antiforgery", Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Null(response.Headers.AccessControlAllowOrigin());
        await AssertOriginalAppointmentsAsync();
    }

    [Theory]
    [InlineData("onayla")]
    [InlineData("reddet")]
    [InlineData("iptal-et")]
    [InlineData("tamamla")]
    public async Task EveryStateMutationRequiresAntiforgeryEvenForAdmin(string action)
    {
        await LoginAsync(Data.Health.Admin);
        var id = action == "tamamla" ? Data.PastApproved : Data.Own;
        using var response = await PostAsync($"/api/v1/randevular/{id}/{action}", new { }, csrf: false);
        await AssertProblemAsync(response, HttpStatusCode.BadRequest);
        await AssertOriginalAppointmentsAsync();
    }

    [Fact]
    public async Task ValidCookieAndCsrfCreate201WithLocationAndServerSnapshot()
    {
        await LoginAsync(Data.Health.MemberA);
        using var response = await PostAsync("/api/v1/randevular", CreateBody());
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var json = await JsonAsync(response); AssertDtoJson(json);
        var id = json.GetProperty("id").GetInt32();
        Assert.NotNull(response.Headers.Location);
        Assert.EndsWith($"/api/v1/randevular/{id}", response.Headers.Location.OriginalString);
        Assert.Equal("OnayBekliyor", json.GetProperty("durum").GetString());
        Assert.Equal(123.45m, json.GetProperty("hizmetUcreti").GetDecimal());
        Assert.Equal(60, json.GetProperty("hizmetSuresiDakika").GetInt32());
        Assert.Equal("10:00:00", json.GetProperty("bitisSaati").GetString());
        var found = await GetJsonAsync(response.Headers.Location.OriginalString);
        Assert.Equal(id, found.GetProperty("id").GetInt32());
        await using var db = Data.Host.Database();
        var row = await db.Randevular.SingleAsync(x => x.Id == id, Ct);
        Assert.Equal(Data.Health.MemberA.Id, row.OlusturanKullaniciId);
        Assert.Equal(Data.Health.ClinicA, row.KlinikId);
        Assert.Null(row.OnayRedKullaniciId);
        using var mvc = await Client.GetAsync($"/Randevular/Details/{id}", Ct);
        Assert.Equal(HttpStatusCode.OK, mvc.StatusCode);
        Assert.Contains("ApiCreatedOnly", await mvc.Content.ReadAsStringAsync(Ct));
    }

    [Theory]
    [InlineData("durum")]
    [InlineData("hizmetUcreti")]
    [InlineData("hizmetSuresiDakika")]
    [InlineData("olusturanKullaniciId")]
    [InlineData("klinikId")]
    [InlineData("id")]
    public async Task ClientCannotSupplyServerManagedProperties(string property)
    {
        await LoginAsync(Data.Health.MemberA); var body = CreateBody();
        body[property] = property == "olusturanKullaniciId" ? Data.Health.Admin.Id : 1;
        using var response = await PostAsync("/api/v1/randevular", body);
        await AssertProblemAsync(response, HttpStatusCode.BadRequest);
        await AssertOriginalAppointmentsAsync();
    }

    [Theory]
    [InlineData("missing-date")]
    [InlineData("missing-time")]
    [InlineData("zero-id")]
    [InlineData("date-format")]
    [InlineData("time-format")]
    [InlineData("description")]
    [InlineData("past-date")]
    public async Task InvalidCreateDtoReturns400AndDoesNotPersist(string kind)
    {
        await LoginAsync(Data.Health.MemberA); var body = CreateBody();
        switch (kind)
        {
            case "missing-date": body.Remove("randevuTarihi"); break;
            case "missing-time": body.Remove("baslangicSaati"); break;
            case "zero-id": body["evcilHayvanId"] = 0; break;
            case "date-format": body["randevuTarihi"] = "not-a-date"; break;
            case "time-format": body["baslangicSaati"] = "25:01"; break;
            case "description": body["aciklama"] = new string('x', 2001); break;
            default: body["randevuTarihi"] = Data.Health.Today.AddDays(-1).ToString("yyyy-MM-dd"); break;
        }
        using var response = await PostAsync("/api/v1/randevular", body);
        await AssertProblemAsync(response, HttpStatusCode.BadRequest);
        await AssertOriginalAppointmentsAsync();
    }

    [Fact]
    public async Task MalformedJsonProducesValidationProblemWithoutExceptionDetails()
    {
        await LoginAsync(Data.Health.MemberA);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/randevular")
        { Content = new StringContent("{\"evcilHayvanId\":", Encoding.UTF8, "application/json") };
        request.Headers.Add("X-CSRF-TOKEN", await TokenAsync());
        using var response = await Client.SendAsync(request, Ct);
        await AssertProblemAsync(response, HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("other-pet")]
    [InlineData("other-service")]
    [InlineData("unknown-vet")]
    public async Task MemberCannotForgeBookingSelectionToAccessAnotherScope(string kind)
    {
        await LoginAsync(Data.Health.MemberA); var body = CreateBody();
        if (kind == "other-pet") body["evcilHayvanId"] = Data.Health.PeerPet;
        else if (kind == "other-service") body["hizmetId"] = Data.ForeignServiceId;
        else body["veterinerId"] = int.MaxValue;
        using var response = await PostAsync("/api/v1/randevular", body);
        await AssertProblemAsync(response, HttpStatusCode.NotFound);
        await AssertOriginalAppointmentsAsync();
    }

    [Fact]
    public async Task VetCannotCreateAnAppointmentAssignedToAnotherVet()
    {
        await LoginAsync(Data.Health.VetAccountA); var body = CreateBody();
        body["veterinerId"] = Data.Health.VetPeer;
        using var response = await PostAsync("/api/v1/randevular", body);
        await AssertProblemAsync(response, HttpStatusCode.NotFound);
        await AssertOriginalAppointmentsAsync();
    }

    [Fact]
    public async Task StaleAvailabilitySelectionReturns409AndPersistsOnlyOneRow()
    {
        await LoginAsync(Data.Health.MemberA);
        var slots = await GetJsonAsync(AvailabilityPath);
        Assert.Contains("09:00:00", slots.GetProperty("baslangicSaatleri").EnumerateArray()
            .Select(x => x.GetString()));
        using var first = await PostAsync("/api/v1/randevular", CreateBody());
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        using var stale = await PostAsync("/api/v1/randevular", CreateBody());
        await AssertProblemAsync(stale, HttpStatusCode.Conflict);
        await using var db = Data.Host.Database();
        Assert.Equal(1, await db.Randevular.CountAsync(x => x.RandevuTarihi == Data.Date &&
            x.VeterinerId == Data.Health.VetA && x.BaslangicSaati == new TimeOnly(9, 0), Ct));
    }

    [Fact]
    public async Task ApiSnapshotSurvivesAServicePriceChange()
    {
        await LoginAsync(Data.Health.MemberA);
        using var create = await PostAsync("/api/v1/randevular", CreateBody());
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var id = (await JsonAsync(create)).GetProperty("id").GetInt32();
        await using (var db = Data.Host.Database())
        {
            var service = await db.Hizmetler.SingleAsync(x => x.Id == Data.ServiceId, Ct);
            service.Ucret = 999.99m; await db.SaveChangesAsync(Ct);
        }
        var json = await GetJsonAsync($"/api/v1/randevular/{id}");
        Assert.Equal(123.45m, json.GetProperty("hizmetUcreti").GetDecimal());
    }

    [Fact]
    public async Task BothAvailabilityEndpointsUseTheSameActualDurationAndBusySlots()
    {
        await LoginAsync(Data.Health.MemberA);
        var booking = await GetJsonAsync(AvailabilityPath);
        var vet = await GetJsonAsync($"/api/v1/veterinerler/{Data.Health.VetA}/musaitlik" +
            $"?evcilHayvanId={Data.Health.PetA}&hizmetId={Data.ServiceId}&tarih={Data.Date:yyyy-MM-dd}");
        var hours = booking.GetProperty("baslangicSaatleri").EnumerateArray().Select(x => x.GetString()).ToArray();
        Assert.Equal(hours, vet.GetProperty("baslangicSaatleri").EnumerateArray().Select(x => x.GetString()));
        Assert.Contains("09:00:00", hours); Assert.Contains("17:00:00", hours);
        Assert.DoesNotContain("11:00:00", hours); Assert.DoesNotContain("10:30:00", hours);
        Assert.DoesNotContain("17:30:00", hours);
        using var mvc = await Client.GetAsync(Data.PreparedCreate, Ct);
        var html = await mvc.Content.ReadAsStringAsync(Ct);
        Assert.Contains("value=\"09:00\"", html);
        Assert.DoesNotContain("value=\"11:00\"", html);
    }

    [Theory]
    [InlineData("other-pet", 404)]
    [InlineData("missing-id", 400)]
    [InlineData("past", 400)]
    [InlineData("bad-date", 400)]
    public async Task AvailabilityRejectsInvalidOrUnauthorizedContext(string kind, int status)
    {
        await LoginAsync(Data.Health.MemberA);
        var path = AvailabilityPath;
        if (kind == "other-pet") path = path.Replace($"evcilHayvanId={Data.Health.PetA}", $"evcilHayvanId={Data.Health.PeerPet}");
        if (kind == "missing-id") path = path.Replace($"evcilHayvanId={Data.Health.PetA}&", "");
        if (kind == "past") path = path.Replace(Data.Date.ToString("yyyy-MM-dd"), Data.Health.Today.AddDays(-1).ToString("yyyy-MM-dd"));
        if (kind == "bad-date") path = path.Replace(Data.Date.ToString("yyyy-MM-dd"), "not-a-date");
        using var response = await Client.GetAsync(path, Ct);
        await AssertProblemAsync(response, (HttpStatusCode)status);
    }

    [Theory]
    [InlineData("onayla")]
    [InlineData("reddet")]
    [InlineData("tamamla")]
    public async Task MemberCannotPerformClinicalStateActionsEvenWithValidCsrf(string action)
    {
        await LoginAsync(Data.Health.MemberA);
        using var response = await PostAsync($"/api/v1/randevular/{Data.Own}/{action}", new { });
        await AssertProblemAsync(response, HttpStatusCode.Forbidden);
        await AssertOriginalAppointmentsAsync();
    }

    [Theory]
    [InlineData("onayla", false)]
    [InlineData("reddet", false)]
    [InlineData("iptal-et", false)]
    [InlineData("tamamla", false)]
    [InlineData("onayla", true)]
    [InlineData("reddet", true)]
    public async Task VetCannotMutateAnotherAssignedVetOrClinicsBooking(string action, bool otherClinic)
    {
        await LoginAsync(Data.Health.VetAccountA);
        var id = otherClinic ? Data.Foreign : Data.Peer;
        using var response = await PostAsync($"/api/v1/randevular/{id}/{action}", new { });
        await AssertProblemAsync(response, HttpStatusCode.NotFound);
        await AssertOriginalAppointmentsAsync();
    }

    [Theory]
    [InlineData("onayla", "Onaylandi")]
    [InlineData("reddet", "Reddedildi")]
    [InlineData("iptal-et", "IptalEdildi")]
    [InlineData("tamamla", "Tamamlandi")]
    public async Task AuthorizedStateActionsPersistTheRequestedTransition(string action, string expected)
    {
        await LoginAsync(action == "iptal-et" ? Data.Health.MemberA : Data.Health.VetAccountA);
        var id = action == "tamamla" ? Data.PastApproved : Data.Own;
        using var response = await PostAsync($"/api/v1/randevular/{id}/{action}", new { islemNotu = "ApiStateOnly" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await JsonAsync(response); AssertDtoJson(json);
        Assert.Equal(expected, json.GetProperty("durum").GetString());
        Assert.Equal("ApiStateOnly", json.GetProperty("islemNotu").GetString());
        await using var db = Data.Host.Database();
        Assert.Equal(expected, (await db.Randevular.SingleAsync(x => x.Id == id, Ct)).Durum.ToString());
        Assert.Equal(5, await db.Randevular.CountAsync(Ct));
    }

    [Fact]
    public async Task RepeatingApprovalReturns409InsteadOfSilentlySucceeding()
    {
        await LoginAsync(Data.Health.VetAccountA);
        using var first = await PostAsync($"/api/v1/randevular/{Data.Own}/onayla", new { });
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        using var again = await PostAsync($"/api/v1/randevular/{Data.Own}/onayla", new { });
        await AssertProblemAsync(again, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task CompletingAnUnapprovedFutureBookingReturns409()
    {
        await LoginAsync(Data.Health.Admin);
        using var response = await PostAsync($"/api/v1/randevular/{Data.Own}/tamamla", new { });
        await AssertProblemAsync(response, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ForgedStateBodyIdCannotRedirectTheMutation()
    {
        await LoginAsync(Data.Health.VetAccountA);
        using var response = await PostAsync($"/api/v1/randevular/{Data.Own}/onayla",
            new { id = Data.Foreign, durum = "Tamamlandi", islemNotu = "ApiForgedOnly" });
        await AssertProblemAsync(response, HttpStatusCode.BadRequest);
        await AssertOriginalAppointmentsAsync();
    }

    [Theory]
    [InlineData("member", false)]
    [InlineData("member", true)]
    [InlineData("vet", false)]
    [InlineData("vet", true)]
    public async Task ChangingAppointmentDetailIdCannotReadAnotherOwnerOrVet(string role, bool otherClinic)
    {
        await LoginAsync(role == "vet" ? Data.Health.VetAccountA : Data.Health.MemberA);
        using var response = await Client.GetAsync($"/api/v1/randevular/{(otherClinic ? Data.Foreign : Data.Peer)}", Ct);
        await AssertProblemAsync(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ConcurrentHttpReservationsWithTwoRealSessionsPersistOnlyOneAppointment()
    {
        await LoginAsync(Data.Health.MemberA);
        using var second = Data.Host.NewClient(); await LoginAsync(Data.Health.MemberA, second);
        var firstToken = await TokenAsync(); var secondToken = await TokenAsync(second);
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<HttpResponseMessage> Reserve(HttpClient client, string token) => Task.Run(async () =>
        {
            await gate.Task;
            return await PostAsync("/api/v1/randevular", CreateBody(), client: client, token: token);
        }, Ct);
        var first = Reserve(Client, firstToken); var other = Reserve(second, secondToken);
        gate.SetResult(); var results = await Task.WhenAll(first, other);
        try
        {
            Assert.Single(results, r => r.StatusCode == HttpStatusCode.Created);
            await AssertProblemAsync(Assert.Single(results, r => r.StatusCode == HttpStatusCode.Conflict), HttpStatusCode.Conflict);
            await using var db = Data.Host.Database();
            Assert.Equal(1, await db.Randevular.CountAsync(x => x.RandevuTarihi == Data.Date &&
                x.VeterinerId == Data.Health.VetA && x.BaslangicSaati == new TimeOnly(9, 0), Ct));
            Assert.Equal(6, await db.Randevular.CountAsync(Ct));
        }
        finally { foreach (var result in results) result.Dispose(); }
    }
}

internal static class ApiResponseHeaderAssertions
{
    internal static string? AccessControlAllowOrigin(this System.Net.Http.Headers.HttpResponseHeaders headers) =>
        headers.TryGetValues("Access-Control-Allow-Origin", out var values) ? string.Join(",", values) : null;
}

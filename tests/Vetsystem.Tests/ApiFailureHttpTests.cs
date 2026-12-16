using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Vetsystem.Tests;

public class ApiFailureHttpTests : ApiHttpTestBase
{
    [Fact]
    public async Task UnexpectedDatabaseFailureReturnsGenericProblemInsteadOfException()
    {
        await LoginAsync(Data.Health.Admin);
        // Yalnız bu vakanın sahip olduğu geçici SQLite dosyasında sorgu hatası üret.
        await using (var db = Data.Host.Database())
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE EvcilHayvanlar RENAME TO IsolatedUnavailableAnimals", Ct);
        using var response = await Client.GetAsync("/api/v1/hayvanlar", Ct);
        await AssertProblemAsync(response, HttpStatusCode.InternalServerError);
        var text = await response.Content.ReadAsStringAsync(Ct);
        Assert.DoesNotContain("IsolatedUnavailableAnimals", text);
        Assert.DoesNotContain(Data.Host.DatabasePath, text);
        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task MalformedJsonWithValidSessionAndCsrfIsSafe400()
    {
        await LoginAsync(Data.Health.MemberA);
        var token = await TokenAsync();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/randevular")
        {
            Content = new StringContent("{\"evcilHayvanId\":", Encoding.UTF8,
                "application/json")
        };
        request.Headers.Add("X-CSRF-TOKEN", token);
        using var response = await Client.SendAsync(request, Ct);
        await AssertProblemAsync(response, HttpStatusCode.BadRequest);
        Assert.True((await JsonAsync(response)).TryGetProperty("errors", out _));
        await AssertOriginalAppointmentsAsync();
    }

    [Fact]
    public async Task AuthenticatedCrossOriginReadDoesNotEnableCorsCredentials()
    {
        await LoginAsync(Data.Health.Admin);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/hayvanlar");
        request.Headers.Add("Origin", "https://external.example.invalid");
        using var response = await Client.SendAsync(request, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
        Assert.False(response.Headers.Contains("Access-Control-Allow-Credentials"));
        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [Theory]
    [InlineData("/api/v1/hayvanlar")]
    [InlineData("/api/v1/oturum/antiforgery")]
    public async Task AuthenticatedAccountWithoutAnApplicationRoleGets403(string path)
    {
        var account = await Data.Host.CreateAccountAsync("UnprivilegedTestRole", Ct);
        await LoginAsync(account);
        using var response = await Client.GetAsync(path, Ct);
        await AssertProblemAsync(response, HttpStatusCode.Forbidden);
    }
}

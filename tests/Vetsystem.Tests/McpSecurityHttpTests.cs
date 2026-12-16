using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Vetsystem.Models.Identity;
using Vetsystem.Security;
using Xunit;

namespace Vetsystem.Tests;

public class McpSecurityHttpTests : McpHttpTestBase
{
    [Fact]
    public async Task AnonymousAccessTokenRequestUses401WithoutLoginRedirect()
    {
        using var response = await PostAsync(AccessPath, new { }, csrf: false);
        await AssertProblemAsync(response, HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AuthenticatedTokenIssuanceRequiresValidAntiforgery(bool invalidToken)
    {
        await LoginAsync(Data.Health.MemberA);
        using var response = await PostAsync(AccessPath, new { }, csrf: invalidToken,
            token: invalidToken ? "invalid-antiforgery-value" : null);
        await AssertProblemAsync(response, HttpStatusCode.BadRequest);
        Assert.DoesNotContain("accessToken", await response.Content.ReadAsStringAsync(Ct));
    }

    [Theory]
    [InlineData("userId")]
    [InlineData("role")]
    [InlineData("expiresInSeconds")]
    public async Task ClientCannotChooseTokenOwnerRoleOrLifetime(string field)
    {
        await LoginAsync(Data.Health.MemberA);
        using var response = await PostAsync(AccessPath,
            new Dictionary<string, object?> { [field] = field == "expiresInSeconds" ? 86400 : Data.Health.Admin.Id });
        await AssertProblemAsync(response, HttpStatusCode.BadRequest);
        Assert.DoesNotContain("accessToken", await response.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task IssuedPersonalTokenHasFiveMinuteLifetimeAndCannotBeCached()
    {
        await LoginAsync(Data.Health.MemberA);
        var before = DateTimeOffset.UtcNow;
        using var response = await PostAsync(AccessPath, new { });
        var after = DateTimeOffset.UtcNow;
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var json = await JsonAsync(response);
        Assert.Equal(new[] { "accessToken", "endpoint", "expiresAt", "expiresInSeconds", "tokenType" },
            json.EnumerateObject().Select(x => x.Name).Order(StringComparer.Ordinal).ToArray());
        Assert.Equal(300, json.GetProperty("expiresInSeconds").GetInt32());
        Assert.Equal("Bearer", json.GetProperty("tokenType").GetString());
        Assert.Equal("/mcp", json.GetProperty("endpoint").GetString());
        var expiry = json.GetProperty("expiresAt").GetDateTimeOffset();
        Assert.InRange(expiry, before.AddMinutes(5), after.AddMinutes(5));
        Assert.DoesNotContain(Data.Health.MemberA.Id, json.GetProperty("accessToken").GetString()!);
        Assert.False(json.TryGetProperty("password", out _));
        Assert.False(json.TryGetProperty("securityStamp", out _));
    }

    [Fact]
    public async Task UnsupportedIdentityRoleCannotIssueOrDiscoverTools()
    {
        var account = await Data.Host.CreateAccountAsync("McpNoAccess", Ct);
        await LoginAsync(account);
        using var issuance = await PostAsync(AccessPath, new { }, csrf: false);
        await AssertProblemAsync(issuance, HttpStatusCode.Forbidden);
        using var discovery = await Client.GetAsync("/mcp", Ct);
        Assert.Equal(HttpStatusCode.Unauthorized, discovery.StatusCode);
        Assert.Null(discovery.Headers.Location);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task McpRejectsAnonymousAndIdentityCookieOnlyRequests(bool authenticatedCookie)
    {
        if (authenticatedCookie) await LoginAsync(Data.Health.Admin);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/mcp")
        { Content = JsonContent.Create(new { }) };
        request.Headers.Accept.ParseAdd("application/json");
        request.Headers.Accept.ParseAdd("text/event-stream");
        using var response = await Client.SendAsync(request, Ct);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Null(response.Headers.Location);
        Assert.Contains(response.Headers.WwwAuthenticate, x => x.Scheme == "Bearer");
        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [Theory]
    [InlineData("Basic invalid")]
    [InlineData("Bearer invalid")]
    [InlineData("Bearer ")]
    [InlineData("Bearervalue")]
    public async Task InvalidAuthorizationCannotFallBackToAuthenticatedAdminCookie(string header)
    {
        await LoginAsync(Data.Health.Admin);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/mcp");
        request.Headers.TryAddWithoutValidation("Authorization", header);
        using var response = await Client.SendAsync(request, Ct);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(response.Headers.WwwAuthenticate, x => x.Scheme == "Bearer");
        Assert.Null(response.Headers.Location);
    }

    [Fact]
    public async Task TamperedOversizedAndMultipleBearerValuesAreRejected()
    {
        var bearer = await MintBearerAsync(Data.Health.MemberA);
        var middle = bearer.Length / 2;
        var tampered = bearer[..middle] + (bearer[middle] == 'A' ? 'B' : 'A') + bearer[(middle + 1)..];
        foreach (var value in new[] { tampered, new string('x', 4097), bearer + ", " + bearer })
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/mcp");
            request.Headers.TryAddWithoutValidation("Authorization", "Bearer " + value);
            using var response = await Client.SendAsync(request, Ct);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
        using var multiple = new HttpRequestMessage(HttpMethod.Get, "/mcp");
        multiple.Headers.TryAddWithoutValidation("Authorization", new[] { "Bearer " + bearer, "Bearer " + bearer });
        using var result = await Client.SendAsync(multiple, Ct);
        Assert.Equal(HttpStatusCode.Unauthorized, result.StatusCode);
    }

    [Theory]
    [InlineData("stamp")]
    [InlineData("lockout")]
    [InlineData("deleted")]
    public async Task ExistingSdkConnectionRejectsTokenWhenIdentityIsRevoked(string change)
    {
        var account = await Data.Host.CreateAccountAsync(Roller.Uye, Ct);
        var bearer = await MintBearerAsync(account);
        await using var connection = await ConnectAsync(bearer);
        Assert.Equal(4, (await connection.Client.ListToolsAsync(cancellationToken: Ct)).Count);
        using (var scope = Data.Host.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = (await users.FindByIdAsync(account.Id))!;
            var result = change switch
            {
                "stamp" => await users.UpdateSecurityStampAsync(user),
                "lockout" => await users.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddMinutes(10)),
                _ => await users.DeleteAsync(user)
            };
            Assert.True(result.Succeeded);
        }
        await Assert.ThrowsAnyAsync<Exception>(async () =>
            await connection.Client.ListToolsAsync(cancellationToken: Ct));
        Assert.Contains(connection.Probe.Requests, x => x.StatusCode == HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task RoleRemovalIsEnforcedOnNextRequestWithoutWaitingForTokenExpiry()
    {
        var account = await Data.Host.CreateAccountAsync(Roller.Uye, Ct);
        var bearer = await MintBearerAsync(account);
        await using var connection = await ConnectAsync(bearer);
        using (var scope = Data.Host.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = (await users.FindByIdAsync(account.Id))!;
            Assert.True((await users.RemoveFromRoleAsync(user, Roller.Uye)).Succeeded);
        }
        await Assert.ThrowsAnyAsync<Exception>(async () =>
            await connection.Client.ListToolsAsync(cancellationToken: Ct));
        Assert.Contains(connection.Probe.Requests, x => x.StatusCode == HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task TokenDoesNotRetainAdminScopeAfterCurrentRoleChanges()
    {
        var bearer = await MintBearerAsync(Data.Health.Admin);
        await using var connection = await ConnectAsync(bearer);
        var before = Success(await connection.Client.CallToolAsync(VeterinariansTool, cancellationToken: Ct));
        Assert.Equal(3, before.GetProperty("toplamKayit").GetInt32());
        using (var scope = Data.Host.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = (await users.FindByIdAsync(Data.Health.Admin.Id))!;
            Assert.True((await users.RemoveFromRoleAsync(user, Roller.Admin)).Succeeded);
            Assert.True((await users.AddToRoleAsync(user, Roller.Uye)).Succeeded);
        }
        var after = Success(await connection.Client.CallToolAsync(VeterinariansTool, cancellationToken: Ct));
        Assert.Empty(Rows(after));
        Assert.Equal(0, after.GetProperty("toplamKayit").GetInt32());
        await AssertOriginalAppointmentsAsync();
    }

    [Fact]
    public async Task TokenExpiresAtFiveMinutesUsingClockWithoutWaitingOrRewritingToken()
    {
        var clock = new McpMutableTimeProvider(DateTimeOffset.UtcNow);
        await using var host = Data.Host.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(clock);
        }));
        using var cookie = host.CreateClient(new()
        { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        var bearer = await MintBearerAsync(Data.Health.MemberA, cookie);
        await using var connection = await ConnectAsync(bearer, host);
        clock.Advance(TimeSpan.FromMinutes(5));
        await Assert.ThrowsAnyAsync<Exception>(async () =>
            await connection.Client.ListToolsAsync(cancellationToken: Ct));
        Assert.Contains(connection.Probe.Requests, x => x.StatusCode == HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task TokenIsNotAcceptedByRestAsAnIdentityCookieReplacement()
    {
        var bearer = await MintBearerAsync(Data.Health.MemberA);
        using var native = Data.Host.CreateClient(new()
        { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false, HandleCookies = false });
        native.DefaultRequestHeaders.Authorization = new("Bearer", bearer);
        using var response = await native.GetAsync("/api/v1/veterinerler", Ct);
        await AssertProblemAsync(response, HttpStatusCode.Unauthorized);
        await AssertOriginalAppointmentsAsync();
    }

    [Fact]
    public async Task AdminCookieCannotExpandMembersBearerScopeInTheSameMcpRequest()
    {
        using var memberCookie = Data.Host.NewClient();
        var bearer = await MintBearerAsync(Data.Health.MemberA, memberCookie);
        var adminCookie = Data.Host.NewClient();
        await LoginAsync(Data.Health.Admin, adminCookie);
        await using var connection = await McpTestConnection.CreateAsync(Data.Host, bearer, Ct,
            authenticatedHttpClient: adminCookie);
        var json = Success(await connection.Client.CallToolAsync(VeterinariansTool, cancellationToken: Ct));
        Assert.Equal(2, json.GetProperty("toplamKayit").GetInt32());
        Assert.DoesNotContain(Data.Health.VetB, Ids(json));
        var arguments = AvailabilityArguments(); arguments["evcilHayvanId"] = Data.Health.PeerPet;
        ToolError(await connection.Client.CallToolAsync(AvailabilityTool, arguments,
            cancellationToken: Ct), 404);
        await AssertOriginalAppointmentsAsync();
    }

    [Fact]
    public async Task ValidTokenInQueryStringCannotAuthenticateWithoutAuthorizationHeader()
    {
        var bearer = await MintBearerAsync(Data.Health.MemberA);
        // İstek URI'sinde taşınan geçici test token'ı log çıktısına yazdırılmaz.
        await using var host = Data.Host.WithWebHostBuilder(builder =>
            builder.ConfigureLogging(logging => logging.ClearProviders()));
        using var http = host.CreateClient(new()
        { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false, HandleCookies = false });
        using var response = await http.GetAsync("/mcp?access_token=" + Uri.EscapeDataString(bearer), Ct);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(response.Headers.WwwAuthenticate, x => x.Scheme == "Bearer");
        Assert.Null(response.Headers.Location);
    }
}

internal sealed class McpMutableTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    private DateTimeOffset _utcNow = utcNow;
    public override DateTimeOffset GetUtcNow() => _utcNow;
    public void Advance(TimeSpan duration) => _utcNow = _utcNow.Add(duration);
}

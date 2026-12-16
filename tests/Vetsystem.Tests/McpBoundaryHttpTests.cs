using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Vetsystem.Tests;

public class McpBoundaryHttpTests : McpHttpTestBase
{
    [Theory]
    [InlineData("localhost")]
    [InlineData("LOCALHOST")]
    [InlineData("localhost:443")]
    [InlineData("127.0.0.1")]
    [InlineData("[::1]")]
    public async Task ExactLoopbackHostsPassBoundaryButStillRequireBearer(string host)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/mcp");
        request.Headers.Host = host;
        using var response = await Client.SendAsync(request, Ct);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(response.Headers.WwwAuthenticate, x => x.Scheme == "Bearer");
    }

    [Theory]
    [InlineData("localhost.attacker.invalid")]
    [InlineData("attacker.localhost")]
    [InlineData("127.0.0.2")]
    [InlineData("0.0.0.0")]
    [InlineData("192.0.2.10")]
    [InlineData("example.invalid")]
    public async Task RebindingAndOtherHostsAreRejectedBeforeAuthentication(string host)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/mcp");
        request.Headers.Host = host;
        using var response = await Client.SendAsync(request, Ct);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Null(response.Headers.Location);
        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [Theory]
    [InlineData("https://localhost")]
    [InlineData("https://localhost:443")]
    [InlineData("https://LOCALHOST")]
    public async Task MatchingBrowserOriginWorksWithOfficialSdkAndPersonalBearer(string origin)
    {
        var bearer = await MintBearerAsync(Data.Health.MemberA);
        await using var connection = await ConnectAsync(bearer, headers:
            new Dictionary<string, string> { ["Origin"] = origin });
        Assert.Equal(4, (await connection.Client.ListToolsAsync(cancellationToken: Ct)).Count);
        var json = Success(await connection.Client.CallToolAsync(VeterinariansTool, cancellationToken: Ct));
        Assert.Equal(2, json.GetProperty("toplamKayit").GetInt32());
    }

    [Theory]
    [InlineData("https://attacker.invalid")]
    [InlineData("https://localhost.attacker.invalid")]
    [InlineData("https://localhost:444")]
    [InlineData("http://localhost")]
    [InlineData("https://127.0.0.1")]
    [InlineData("null")]
    [InlineData("not-an-origin")]
    [InlineData("https://user@localhost")]
    [InlineData("https://localhost/mcp")]
    [InlineData("https://localhost?query=value")]
    [InlineData("https://localhost#fragment")]
    [InlineData("https://localhost, https://attacker.invalid")]
    public async Task ForeignMalformedOrAmbiguousOriginsCannotUseEitherMcpEndpoint(string origin)
    {
        var bearer = await MintBearerAsync(Data.Health.MemberA);
        foreach (var path in new[] { "/mcp", AccessPath, "/MCP/", "/API/V1/MCP/ERISIM/" })
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, path)
            { Content = JsonContent.Create(new { }) };
            request.Headers.TryAddWithoutValidation("Origin", origin);
            request.Headers.Authorization = new("Bearer", bearer);
            using var response = await Client.SendAsync(request, Ct);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
            Assert.Null(response.Headers.Location);
        }
    }

    [Fact]
    public async Task MultipleOriginValuesAreRejectedEvenWhenFirstValueMatches()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/mcp");
        request.Headers.TryAddWithoutValidation("Origin", new[] { "https://localhost", "https://attacker.invalid" });
        using var response = await Client.SendAsync(request, Ct);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("192.0.2.10")]
    [InlineData("2001:db8::10")]
    [InlineData(null)]
    public async Task NonLoopbackOrUnknownRemoteAddressCannotBeRepairedWithForwardedHeaders(string? address)
    {
        await using var host = Data.Host.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.AddSingleton<IStartupFilter>(new McpRemoteAddressFilter(address))));
        using var http = host.CreateClient(new()
        { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        foreach (var path in new[] { "/mcp", AccessPath })
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            request.Headers.TryAddWithoutValidation("X-Forwarded-For", "127.0.0.1");
            request.Headers.TryAddWithoutValidation("X-Forwarded-Host", "localhost");
            request.Headers.TryAddWithoutValidation("X-Forwarded-Proto", "https");
            request.Headers.TryAddWithoutValidation("Forwarded", "for=127.0.0.1;host=localhost;proto=https");
            using var response = await http.SendAsync(request, Ct);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            Assert.Null(response.Headers.Location);
        }
    }

    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("::1")]
    [InlineData("::ffff:127.0.0.1")]
    public async Task LoopbackConnectionVariantsPassBoundaryAndRemainAuthenticated(string address)
    {
        await using var host = Data.Host.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.AddSingleton<IStartupFilter>(new McpRemoteAddressFilter(address))));
        using var http = host.CreateClient(new()
        { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        using var response = await http.GetAsync("/mcp", Ct);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(response.Headers.WwwAuthenticate, x => x.Scheme == "Bearer");
    }

    [Theory]
    [InlineData(false, "https://localhost")]
    [InlineData(true, "https://localhost")]
    [InlineData(false, "http://localhost")]
    [InlineData(true, "http://localhost")]
    public async Task ProductionClosesMcpTokenAndProtocolPathsBeforeAnyAuthentication(bool identityCookie,
        string address)
    {
        var bearer = await MintBearerAsync(Data.Health.MemberA);
        await using var production = new IdentityTestHost("Production", Data.Host.DatabasePath);
        await using var configured = production.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["HTTPS_PORT"] = "7443" })));
        using var http = configured.CreateClient(new()
        { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        if (identityCookie)
        {
            using var login = await IdentityTestHost.LoginAsync(http, Data.Health.Admin, Ct);
            Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        }
        foreach (var path in new[] { "/mcp", "/mcp/", "/mcp/.well-known/mcp", AccessPath,
                     "/MCP/", "/API/V1/MCP/ERISIM/" })
            foreach (var method in new[] { HttpMethod.Get, HttpMethod.Post })
            {
                using var request = new HttpRequestMessage(method, new Uri(new Uri(address), path));
                if (method == HttpMethod.Post) request.Content = JsonContent.Create(new { });
                request.Headers.Authorization = new("Bearer", bearer);
                using var response = await http.SendAsync(request, Ct);
                Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
                Assert.Null(response.Headers.Location);
                Assert.DoesNotContain("accessToken", await response.Content.ReadAsStringAsync(Ct));
            }
        if (identityCookie)
        {
            using var rest = await http.GetAsync("https://localhost/api/v1/veterinerler", Ct);
            Assert.Equal(HttpStatusCode.OK, rest.StatusCode);
        }
        await AssertOriginalAppointmentsAsync();
    }

    [Fact]
    public async Task NativeBearerDoesNotEnableCrossOriginPreflightWithFourTools()
    {
        var bearer = await MintBearerAsync(Data.Health.MemberA);
        using var request = new HttpRequestMessage(HttpMethod.Options, "/mcp");
        request.Headers.TryAddWithoutValidation("Origin", "https://attacker.invalid");
        request.Headers.TryAddWithoutValidation("Access-Control-Request-Method", "POST");
        request.Headers.TryAddWithoutValidation("Access-Control-Request-Headers", "authorization");
        using var response = await Client.SendAsync(request, Ct);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));

        await using var connection = await ConnectAsync(bearer);
        var names = (await connection.Client.ListToolsAsync(cancellationToken: Ct)).Select(x => x.Name).ToArray();
        Assert.Contains("randevu_olustur", names);
        Assert.Contains("asi_takvimi_getir", names);
        await AssertOriginalAppointmentsAsync();
    }
}

internal sealed class McpRemoteAddressFilter(string? address) : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use((context, following) =>
        {
            context.Connection.RemoteIpAddress = address is null ? null : IPAddress.Parse(address);
            return following(context);
        });
        next(app);
    };
}

using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Xunit;

namespace Vetsystem.Tests;

// Gerçek cookie ve antiforgery ile alınan kişisel bearer yalnız bellekte tutulur.
// MCP paketlerini, sürüm görüşmesini ve HTTP mesajlarını resmi SDK oluşturur.
public abstract class McpHttpTestBase : ApiHttpTestBase
{
    protected override string EnvironmentName => "Development";
    protected const string AccessPath = "/api/v1/mcp/erisim";
    protected const string VeterinariansTool = "veterinerleri_listele";
    protected const string AvailabilityTool = "uygun_saatleri_getir";

    private protected async Task<string> MintBearerAsync(TestAccount account,
        HttpClient? client = null)
    {
        var http = client ?? Client;
        await LoginAsync(account, http);
        using var response = await PostAsync(AccessPath, new { }, client: http);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await JsonAsync(response);
        Assert.Equal("Bearer", json.GetProperty("tokenType").GetString());
        Assert.Equal(300, json.GetProperty("expiresInSeconds").GetInt32());
        Assert.Equal("/mcp", json.GetProperty("endpoint").GetString());
        Assert.True(json.GetProperty("expiresAt").TryGetDateTimeOffset(out _));
        var token = json.GetProperty("accessToken").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token));
        return token!;
    }

    private protected Task<McpTestConnection> ConnectAsync(string bearer,
        WebApplicationFactory<Program>? host = null,
        IReadOnlyDictionary<string, string>? headers = null) =>
        McpTestConnection.CreateAsync(host ?? Data.Host, bearer, Ct, headers);

    protected Dictionary<string, object?> AvailabilityArguments() => new()
    {
        ["veterinerId"] = Data.Health.VetA,
        ["hizmetId"] = Data.ServiceId,
        ["tarih"] = Data.Date.ToString("yyyy-MM-dd"),
        ["evcilHayvanId"] = Data.Health.PetA
    };

    protected static JsonElement Success(CallToolResult result)
    {
        Assert.NotEqual(true, result.IsError);
        Assert.True(result.StructuredContent.HasValue);
        var json = result.StructuredContent.Value;
        Assert.Equal(JsonValueKind.Object, json.ValueKind);
        var text = Assert.IsType<TextContentBlock>(Assert.Single(result.Content));
        using var parsed = JsonDocument.Parse(text.Text);
        Assert.True(JsonElement.DeepEquals(json, parsed.RootElement));
        AssertDtoJson(json);
        return json;
    }

    protected static JsonElement ToolError(CallToolResult result, int status)
    {
        Assert.True(result.IsError);
        Assert.True(result.StructuredContent.HasValue);
        var json = result.StructuredContent.Value;
        var error = json.GetProperty("hata");
        Assert.Equal(status, error.GetProperty("kod").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(error.GetProperty("mesaj").GetString()));
        var text = Assert.IsType<TextContentBlock>(Assert.Single(result.Content));
        using var parsed = JsonDocument.Parse(text.Text);
        Assert.True(JsonElement.DeepEquals(json, parsed.RootElement));
        foreach (var forbidden in new[] { "SQLite", "Exception", "stackTrace", "passwordHash",
                     "securityStamp", "ConnectionStrings", "HttpPetBOnly", "HttpVetBOnly" })
            Assert.DoesNotContain(forbidden, json.GetRawText(), StringComparison.OrdinalIgnoreCase);
        return error;
    }
}

internal sealed class McpTestConnection : IAsyncDisposable
{
    private readonly HttpClient _http;
    public McpClient Client { get; }
    public McpRequestProbe Probe { get; }

    private McpTestConnection(HttpClient http, McpClient client, McpRequestProbe probe)
    { _http = http; Client = client; Probe = probe; }

    public static async Task<McpTestConnection> CreateAsync(WebApplicationFactory<Program> host,
        string bearer, CancellationToken ct, IReadOnlyDictionary<string, string>? headers = null,
        HttpClient? authenticatedHttpClient = null)
    {
        var probe = new McpRequestProbe();
        var http = authenticatedHttpClient ?? host.CreateDefaultClient(probe);
        if (authenticatedHttpClient is null) http.BaseAddress = new Uri("https://localhost");
        var additional = new Dictionary<string, string> { ["Authorization"] = "Bearer " + bearer };
        if (headers is not null)
            foreach (var header in headers) additional.Add(header.Key, header.Value);
        var transport = new HttpClientTransport(new HttpClientTransportOptions
        {
            Endpoint = new Uri(http.BaseAddress!, "/mcp"),
            TransportMode = HttpTransportMode.StreamableHttp,
            EnableStandaloneGetStream = false,
            AdditionalHeaders = additional
        }, http, loggerFactory: null, ownsHttpClient: false);
        try
        {
            // ProtocolVersion verilmez: desteklenen sürümü SDK kendisi seçer.
            var client = await McpClient.CreateAsync(transport, cancellationToken: ct);
            return new McpTestConnection(http, client, probe);
        }
        catch
        {
            await transport.DisposeAsync();
            http.Dispose();
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    { await Client.DisposeAsync(); _http.Dispose(); }
}

internal sealed class McpRequestProbe : DelegatingHandler
{
    public ConcurrentQueue<McpHttpObservation> Requests { get; } = new();

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var response = await base.SendAsync(request, cancellationToken);
        // Token, cookie ve gerçek JSON gövdeleri kaydedilmez.
        Requests.Enqueue(new(request.Method, request.RequestUri!.AbsolutePath,
            request.Headers.Authorization?.Scheme == "Bearer", response.StatusCode));
        return response;
    }
}

internal sealed record McpHttpObservation(HttpMethod Method, string Path,
    bool HasBearer, HttpStatusCode StatusCode);

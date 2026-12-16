using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Models.Entities;
using Xunit;

namespace Vetsystem.Tests;

// Her vaka ayrı gerçek SQLite dosyası ve gerçek Identity cookie'si kullanır.
public abstract class ApiHttpTestBase : IAsyncLifetime
{
    private protected AppointmentHttpData Data { get; private set; } = null!;
    protected HttpClient Client { get; private set; } = null!;
    protected static CancellationToken Ct => TestContext.Current.CancellationToken;
    protected virtual string EnvironmentName => "Production";

    public async ValueTask InitializeAsync()
    {
        Data = await AppointmentHttpData.CreateAsync(EnvironmentName, Ct);
        Client = Data.Host.NewClient();
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await Data.DisposeAsync();
    }

    private protected async Task LoginAsync(TestAccount account, HttpClient? client = null)
    {
        using var response = await IdentityTestHost.LoginAsync(client ?? Client, account, Ct);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    protected async Task<JsonElement> GetJsonAsync(string path, HttpClient? client = null)
    {
        using var response = await (client ?? Client).GetAsync(path, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await JsonAsync(response);
    }

    protected static async Task<JsonElement> JsonAsync(HttpResponseMessage response)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        return json.RootElement.Clone();
    }

    protected async Task<string> TokenAsync(HttpClient? client = null)
    {
        var json = await GetJsonAsync("/api/v1/oturum/antiforgery", client);
        Assert.Equal("X-CSRF-TOKEN", json.GetProperty("headerName").GetString());
        var token = json.GetProperty("token").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token));
        return token!;
    }

    protected async Task<HttpResponseMessage> PostAsync(string path, object body,
        bool csrf = true, HttpClient? client = null, string? token = null)
    {
        var http = client ?? Client;
        using var request = new HttpRequestMessage(HttpMethod.Post, path)
        { Content = JsonContent.Create(body) };
        if (csrf) request.Headers.Add("X-CSRF-TOKEN", token ?? await TokenAsync(http));
        return await http.SendAsync(request, Ct);
    }

    protected Dictionary<string, object?> CreateBody(string time = "09:00:00") => new()
    {
        ["evcilHayvanId"] = Data.Health.PetA,
        ["hizmetId"] = Data.ServiceId,
        ["veterinerId"] = Data.Health.VetA,
        ["randevuTarihi"] = Data.Date.ToString("yyyy-MM-dd"),
        ["baslangicSaati"] = time,
        ["aciklama"] = "ApiCreatedOnly"
    };

    protected string AvailabilityPath => "/api/v1/randevular/uygun-saatler" +
        $"?evcilHayvanId={Data.Health.PetA}&hizmetId={Data.ServiceId}" +
        $"&veterinerId={Data.Health.VetA}&tarih={Data.Date:yyyy-MM-dd}";

    protected static async Task AssertProblemAsync(HttpResponseMessage response,
        HttpStatusCode status)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Null(response.Headers.Location);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var json = await JsonAsync(response);
        Assert.Equal((int)status, json.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(json.GetProperty("title").GetString()));
        var body = json.GetRawText();
        Assert.DoesNotContain("SQLite", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("stackTrace", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("ConnectionStrings", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Exception", body, StringComparison.OrdinalIgnoreCase);
    }

    protected static JsonElement[] Rows(JsonElement page) =>
        page.GetProperty("kayitlar").EnumerateArray().ToArray();

    protected static int[] Ids(JsonElement page) => Rows(page)
        .Select(x => x.GetProperty("id").GetInt32()).ToArray();

    protected static void AssertDtoJson(JsonElement json)
    {
        var forbidden = new[] { "applicationUserId", "passwordHash", "securityStamp",
            "concurrencyStamp", "normalizedEmail", "normalizedUserName",
            "olusturanKullaniciId", "onayRedKullaniciId", "sonIslemKullaniciId",
            "hayvanSahibi", "applicationUser", "$id", "$ref" };
        Inspect(json);
        void Inspect(JsonElement element)
        {
            if (element.ValueKind == JsonValueKind.Object)
                foreach (var property in element.EnumerateObject())
                {
                    Assert.DoesNotContain(property.Name, forbidden, StringComparer.OrdinalIgnoreCase);
                    Assert.False(char.IsUpper(property.Name[0]), $"JSON alanı camelCase değil: {property.Name}");
                    Inspect(property.Value);
                }
            else if (element.ValueKind == JsonValueKind.Array)
                foreach (var item in element.EnumerateArray()) Inspect(item);
        }
    }

    protected async Task AssertOriginalAppointmentsAsync()
    {
        await using var db = Data.Host.Database();
        Assert.Equal(5, await db.Randevular.CountAsync(Ct));
        Assert.Equal(RandevuDurumu.OnayBekliyor,
            (await db.Randevular.SingleAsync(x => x.Id == Data.Own, Ct)).Durum);
    }
}

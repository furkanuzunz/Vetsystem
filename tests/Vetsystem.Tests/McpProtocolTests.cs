using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Models.Entities;
using Xunit;

namespace Vetsystem.Tests;

public class McpProtocolTests : McpHttpTestBase
{
    [Fact]
    public async Task OfficialSdkNegotiatesListsFourToolsAndCallsOriginalReadToolsOverHttp()
    {
        var bearer = await MintBearerAsync(Data.Health.MemberA);
        await using var connection = await ConnectAsync(bearer);
        var tools = await connection.Client.ListToolsAsync(cancellationToken: Ct);
        Assert.Equal(new[] { "asi_takvimi_getir", "randevu_olustur", AvailabilityTool, VeterinariansTool },
            tools.Select(x => x.Name).Order(StringComparer.Ordinal).ToArray());

        foreach (var tool in tools)
        {
            Assert.False(string.IsNullOrWhiteSpace(tool.Description));
            var metadata = JsonSerializer.SerializeToElement(tool.ProtocolTool);
            var annotations = metadata.GetProperty("annotations");
            Assert.Equal(tool.Name != "randevu_olustur", annotations.GetProperty("readOnlyHint").GetBoolean());
            Assert.False(annotations.GetProperty("destructiveHint").GetBoolean());
            Assert.Equal(tool.Name != "randevu_olustur", annotations.GetProperty("idempotentHint").GetBoolean());
            Assert.False(annotations.GetProperty("openWorldHint").GetBoolean());
            Assert.Equal("object", metadata.GetProperty("inputSchema").GetProperty("type").GetString());
            Assert.Equal("object", metadata.GetProperty("outputSchema").GetProperty("type").GetString());
            var names = metadata.GetProperty("inputSchema").GetProperty("properties")
                .EnumerateObject().Select(x => x.Name).Order(StringComparer.Ordinal).ToArray();
            var expected = tool.Name switch
            {
                VeterinariansTool => new[] { "aktif", "arama", "hizmetId", "page", "pageSize", "uzmanlikId" },
                AvailabilityTool => new[] { "evcilHayvanId", "hizmetId", "tarih", "veterinerId" },
                "asi_takvimi_getir" => new[] { "evcilHayvanId", "hayvanAdi", "page", "pageSize" },
                _ => new[] { "evcilHayvanId", "hizmetId", "veterinerId", "randevuTarihi", "baslangicSaati", "aciklama" }
            };
            Assert.Equal(expected.Order(StringComparer.Ordinal), names);
            Assert.DoesNotContain("userId", names, StringComparer.OrdinalIgnoreCase);
        }

        // Gerçek istemci tools/list sözleşmesi: TimeOnly ofsetsiz yerel saattir;
        // RFC 3339 "time" diye ilan edilirse sıkı Inspector doğrulaması reddeder.
        var availabilitySchema = tools.Single(t => t.Name == AvailabilityTool).ProtocolTool.OutputSchema!.Value;
        var availabilityProperties = availabilitySchema.GetProperty("properties");
        var timeSchema = availabilityProperties.GetProperty("baslangicSaatleri").GetProperty("items");
        Assert.False(timeSchema.TryGetProperty("format", out _));
        var localTimePattern = timeSchema.GetProperty("pattern").GetString()!;
        Assert.Matches(localTimePattern, "09:00:00");
        Assert.Matches(localTimePattern, "23:59:59.1234567");
        foreach (var invalid in new[] { "24:00:00", "09:60:00", "09:00:00Z", "09:00:00+03:00" })
            Assert.DoesNotMatch(localTimePattern, invalid);
        Assert.Equal("date", availabilityProperties.GetProperty("tarih").GetProperty("format").GetString());
        var bookingProperties = tools.Single(t => t.Name == "randevu_olustur").ProtocolTool.OutputSchema!.Value
            .GetProperty("properties");
        foreach (var name in new[] { "baslangicSaati", "bitisSaati" })
        {
            var schema = bookingProperties.GetProperty(name);
            Assert.False(schema.TryGetProperty("format", out _));
            Assert.Equal(localTimePattern, schema.GetProperty("pattern").GetString());
        }
        Assert.Equal("date", bookingProperties.GetProperty("randevuTarihi").GetProperty("format").GetString());
        Assert.Equal("date-time", bookingProperties.GetProperty("olusturulmaZamani").GetProperty("format").GetString());
        Assert.Contains("OnayBekliyor", bookingProperties.GetProperty("durum").GetProperty("enum")
            .EnumerateArray().Select(v => v.GetString()));

        Assert.NotEmpty(Rows(Success(await connection.Client.CallToolAsync(
            VeterinariansTool, cancellationToken: Ct))));
        var availability = Success(await connection.Client.CallToolAsync(AvailabilityTool,
            AvailabilityArguments(), cancellationToken: Ct));
        Assert.NotEmpty(availability.GetProperty("baslangicSaatleri").EnumerateArray());
        Assert.All(availability.GetProperty("baslangicSaatleri").EnumerateArray(),
            time => Assert.Matches(localTimePattern, time.GetString()!));

        var observations = connection.Probe.Requests.ToArray();
        Assert.Contains(observations, x => x.Path.StartsWith("/mcp", StringComparison.Ordinal));
        Assert.Contains(observations, x => x.Method == HttpMethod.Post && x.Path == "/mcp");
        Assert.All(observations.Where(x => x.Path.StartsWith("/mcp", StringComparison.Ordinal)),
            x => Assert.True(x.HasBearer));
        Assert.DoesNotContain(observations, x => x.StatusCode is HttpStatusCode.Unauthorized
            or HttpStatusCode.Forbidden or HttpStatusCode.InternalServerError);
        await AssertOriginalAppointmentsAsync();
    }

    [Theory]
    [InlineData("member", 2)]
    [InlineData("vet", 1)]
    [InlineData("admin", 3)]
    public async Task ToolVeterinarianScopeAndDtoExactlyMatchRestForCurrentIdentity(string role, int count)
    {
        var account = role == "admin" ? Data.Health.Admin : role == "vet"
            ? Data.Health.VetAccountA : Data.Health.MemberA;
        var bearer = await MintBearerAsync(account);
        var rest = await GetJsonAsync("/api/v1/veterinerler");
        await using var connection = await ConnectAsync(bearer);
        var tool = Success(await connection.Client.CallToolAsync(VeterinariansTool, cancellationToken: Ct));
        Assert.True(JsonElement.DeepEquals(rest, tool));
        Assert.Equal(count, tool.GetProperty("toplamKayit").GetInt32());
        Assert.Equal(count, Rows(tool).Length);
        if (role == "vet") Assert.Equal(Data.Health.VetA, Assert.Single(Ids(tool)));
        if (role == "member") Assert.DoesNotContain(Data.Health.VetB, Ids(tool));
        foreach (var row in Rows(tool))
        {
            Assert.False(row.TryGetProperty("telefon", out _));
            Assert.False(row.TryGetProperty("eposta", out _));
            Assert.False(row.TryGetProperty("applicationUserId", out _));
        }
        await AssertOriginalAppointmentsAsync();
    }

    [Fact]
    public async Task SearchCannotExposeAnotherClinicsVeterinarianOrCount()
    {
        var bearer = await MintBearerAsync(Data.Health.MemberA);
        await using var connection = await ConnectAsync(bearer);
        var json = Success(await connection.Client.CallToolAsync(VeterinariansTool,
            new Dictionary<string, object?> { ["arama"] = "HttpVetBOnly" }, cancellationToken: Ct));
        Assert.Empty(Rows(json));
        Assert.Equal(0, json.GetProperty("toplamKayit").GetInt32());
    }

    [Fact]
    public async Task PaginationCountsAuthorizedRowsAndReturnsDistinctBoundedPages()
    {
        var bearer = await MintBearerAsync(Data.Health.MemberA);
        await using var connection = await ConnectAsync(bearer);
        async Task<JsonElement> Page(int page) => Success(await connection.Client.CallToolAsync(
            VeterinariansTool, new Dictionary<string, object?> { ["page"] = page, ["pageSize"] = 1 },
            cancellationToken: Ct));
        var first = await Page(1);
        var second = await Page(2);
        var beyond = await Page(3);
        Assert.Equal(2, first.GetProperty("toplamKayit").GetInt32());
        Assert.Equal(2, second.GetProperty("toplamKayit").GetInt32());
        Assert.NotEqual(Assert.Single(Ids(first)), Assert.Single(Ids(second)));
        Assert.Empty(Rows(beyond));
        Assert.Equal(1, first.GetProperty("pageSize").GetInt32());
        Assert.Equal(2, second.GetProperty("page").GetInt32());
    }

    [Fact]
    public async Task SpecialtyServiceActiveAndNameFiltersAreCombinedThroughExistingQueryService()
    {
        int specialtyId;
        await using (var db = Data.Host.Database())
        {
            var specialty = new Uzmanlik { Ad = "McpTestSpecialtyOnly", NormalizeAd = "MCPTESTSPECIALTYONLY" };
            db.Uzmanliklar.Add(specialty);
            await db.SaveChangesAsync(Ct);
            specialtyId = specialty.Id;
            db.VeterinerUzmanliklari.Add(new VeterinerUzmanlik
            { VeterinerId = Data.Health.VetA, UzmanlikId = specialtyId });
            await db.SaveChangesAsync(Ct);
        }
        var bearer = await MintBearerAsync(Data.Health.Admin);
        var rest = await GetJsonAsync($"/api/v1/veterinerler?arama=HttpVetAOnly&uzmanlikId={specialtyId}" +
            $"&hizmetId={Data.ServiceId}&aktif=true&page=1&pageSize=100");
        await using var connection = await ConnectAsync(bearer);
        var tool = Success(await connection.Client.CallToolAsync(VeterinariansTool,
            new Dictionary<string, object?>
            {
                ["arama"] = "HttpVetAOnly", ["uzmanlikId"] = specialtyId,
                ["hizmetId"] = Data.ServiceId, ["aktif"] = true, ["page"] = 1, ["pageSize"] = 100
            }, cancellationToken: Ct));
        Assert.True(JsonElement.DeepEquals(rest, tool));
        Assert.Equal(Data.Health.VetA, Assert.Single(Ids(tool)));
    }

    [Theory]
    [InlineData("page", 0)]
    [InlineData("page", -1)]
    [InlineData("pageSize", 0)]
    [InlineData("pageSize", 101)]
    [InlineData("pageSize", -1)]
    [InlineData("uzmanlikId", 0)]
    [InlineData("hizmetId", -1)]
    public async Task InvalidListParametersReturnControlledToolValidationErrors(string field, int value)
    {
        var bearer = await MintBearerAsync(Data.Health.Admin);
        await using var connection = await ConnectAsync(bearer);
        ToolError(await connection.Client.CallToolAsync(VeterinariansTool,
            new Dictionary<string, object?> { [field] = value }, cancellationToken: Ct), 400);
        await AssertOriginalAppointmentsAsync();
    }

    [Fact]
    public async Task ExcessiveSearchAndPaginationOverflowCannotRunUnboundedQueries()
    {
        var bearer = await MintBearerAsync(Data.Health.Admin);
        await using var connection = await ConnectAsync(bearer);
        foreach (var arguments in new[]
                 {
                     new Dictionary<string, object?> { ["arama"] = new string('x', 161) },
                     new Dictionary<string, object?> { ["page"] = int.MaxValue, ["pageSize"] = 100 }
                 })
            ToolError(await connection.Client.CallToolAsync(VeterinariansTool, arguments,
                cancellationToken: Ct), 400);
    }

    [Theory]
    [InlineData("member")]
    [InlineData("vet")]
    [InlineData("admin")]
    public async Task AvailabilityUsesRestDtoAndExistingDurationConflictCalculation(string role)
    {
        var account = role == "admin" ? Data.Health.Admin : role == "vet"
            ? Data.Health.VetAccountA : Data.Health.MemberA;
        var bearer = await MintBearerAsync(account);
        var rest = await GetJsonAsync(AvailabilityPath);
        await using var connection = await ConnectAsync(bearer);
        var tool = Success(await connection.Client.CallToolAsync(AvailabilityTool,
            AvailabilityArguments(), cancellationToken: Ct));
        Assert.True(JsonElement.DeepEquals(rest, tool));
        Assert.Equal(Data.Date.ToString("yyyy-MM-dd"), tool.GetProperty("tarih").GetString());
        var starts = tool.GetProperty("baslangicSaatleri").EnumerateArray().Select(x => x.GetString()).ToArray();
        Assert.Contains("09:00:00", starts);
        Assert.Contains("17:00:00", starts);
        Assert.DoesNotContain("10:30:00", starts);
        Assert.DoesNotContain("11:00:00", starts);
        Assert.DoesNotContain("17:30:00", starts);
        await AssertOriginalAppointmentsAsync();
    }

    [Theory]
    [InlineData("other-owner")]
    [InlineData("other-clinic")]
    [InlineData("other-service")]
    [InlineData("missing-pet")]
    [InlineData("missing-vet")]
    [InlineData("missing-service")]
    public async Task MemberCannotChangeToolIdsToReadUnauthorizedOrMissingResources(string change)
    {
        var bearer = await MintBearerAsync(Data.Health.MemberA);
        var arguments = AvailabilityArguments();
        switch (change)
        {
            case "other-owner": arguments["evcilHayvanId"] = Data.Health.PeerPet; break;
            case "other-clinic": arguments["veterinerId"] = Data.Health.VetB; break;
            case "other-service": arguments["hizmetId"] = Data.ForeignServiceId; break;
            case "missing-pet": arguments["evcilHayvanId"] = int.MaxValue; break;
            case "missing-vet": arguments["veterinerId"] = int.MaxValue; break;
            case "missing-service": arguments["hizmetId"] = int.MaxValue; break;
        }
        await using var connection = await ConnectAsync(bearer);
        ToolError(await connection.Client.CallToolAsync(AvailabilityTool, arguments,
            cancellationToken: Ct), 404);
        await AssertOriginalAppointmentsAsync();
    }

    [Fact]
    public async Task VetCannotImpersonatePeerOrReadOtherClinicsAvailability()
    {
        var bearer = await MintBearerAsync(Data.Health.VetAccountA);
        await using var connection = await ConnectAsync(bearer);
        foreach (var vet in new[] { Data.Health.VetPeer, Data.Health.VetB })
        {
            var arguments = AvailabilityArguments(); arguments["veterinerId"] = vet;
            ToolError(await connection.Client.CallToolAsync(AvailabilityTool, arguments,
                cancellationToken: Ct), 404);
        }
        await AssertOriginalAppointmentsAsync();
    }

    [Theory]
    [InlineData("veterinerId", 0)]
    [InlineData("hizmetId", -1)]
    [InlineData("evcilHayvanId", 0)]
    [InlineData("tarih", "wrong")]
    [InlineData("tarih", "2026-02-30")]
    [InlineData("tarih", "0001-01-01")]
    [InlineData("tarih", "2026-12-16T09:00:00Z")]
    public async Task InvalidAvailabilityArgumentsReturnControlledValidationErrors(string field, object value)
    {
        var bearer = await MintBearerAsync(Data.Health.MemberA);
        var arguments = AvailabilityArguments(); arguments[field] = value;
        await using var connection = await ConnectAsync(bearer);
        ToolError(await connection.Client.CallToolAsync(AvailabilityTool, arguments,
            cancellationToken: Ct), 400);
        await AssertOriginalAppointmentsAsync();
    }

    [Fact]
    public async Task PastDateReturnsValidationErrorWithoutCreatingAppointment()
    {
        var bearer = await MintBearerAsync(Data.Health.MemberA);
        var arguments = AvailabilityArguments(); arguments["tarih"] = Data.Health.Today.AddDays(-1).ToString("yyyy-MM-dd");
        await using var connection = await ConnectAsync(bearer);
        ToolError(await connection.Client.CallToolAsync(AvailabilityTool, arguments,
            cancellationToken: Ct), 400);
        await AssertOriginalAppointmentsAsync();
    }
}

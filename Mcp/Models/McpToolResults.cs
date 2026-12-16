using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using ModelContextProtocol.Protocol;
using Vetsystem.Security;

namespace Vetsystem.Mcp.Models;

internal static class McpToolResults
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    { Converters = { new JsonStringEnumConverter() } };

    internal static bool Izinli(IIstekKullanicisi actor) =>
        actor.KimligiDogrulanmis && !string.IsNullOrWhiteSpace(actor.KullaniciId) &&
        Roller.TumRoller.Any(actor.RolundeMi);

    internal static CallToolResult Sonuc<T>(T data, bool error = false)
    {
        var json = JsonSerializer.SerializeToElement(data, Json);
        return new() { IsError = error, StructuredContent = json,
            Content = [new TextContentBlock { Text = json.GetRawText() }] };
    }

    internal static CallToolResult Hata(int code, string message) =>
        Sonuc(new McpToolErrorResponse(new(code, message)), true);

    internal static CallToolResult Dogrulama(IEnumerable<ValidationResult> errors)
    {
        var fields = errors.SelectMany(e => e.MemberNames.DefaultIfEmpty(string.Empty)
                .Select(n => new { Name = JsonNamingPolicy.CamelCase.ConvertName(n),
                    Message = e.ErrorMessage ?? "Geçersiz değer." }))
            .GroupBy(e => e.Name).ToDictionary(g => g.Key,
                g => g.Select(e => e.Message).Distinct().ToArray());
        return Sonuc(new McpToolErrorResponse(new(400,
            "İstek doğrulanamadı.", fields)), true);
    }
}

using System.Text.Json.Serialization;

namespace Vetsystem.Mcp.Models;

// MCP iş hataları yalnız istemciye açıklanabilen mesajları taşır.
public sealed record McpToolError(int Kod, string Mesaj,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyDictionary<string, string[]>? Alanlar = null);

public sealed record McpToolErrorResponse(McpToolError Hata);

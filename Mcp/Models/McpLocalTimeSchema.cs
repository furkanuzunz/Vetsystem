using System.Text.Json;
using System.Text.Json.Nodes;

namespace Vetsystem.Mcp.Models;

// TimeOnly bir saat dilimi/ofset taşımaz. JSON Schema'nın RFC 3339 "time"
// biçimi ise ofset ister; mevcut Türkiye duvar saati yanıtını doğru tanımlarız.
internal static class McpLocalTimeSchema
{
    private const string Pattern = @"^([01][0-9]|2[0-3]):[0-5][0-9]:[0-5][0-9](\.[0-9]{1,7})?$";

    internal static JsonElement Normalize(JsonElement schema)
    {
        var node = JsonNode.Parse(schema.GetRawText())!;
        Visit(node);
        return JsonSerializer.SerializeToElement(node);
    }

    private static void Visit(JsonNode? node)
    {
        if (node is JsonObject obj)
        {
            if (obj["format"] is JsonValue format &&
                format.TryGetValue<string>(out var name) && name == "time")
            {
                obj.Remove("format");
                obj["pattern"] = Pattern;
                obj["description"] = "Europe/Istanbul yerel duvar saati; HH:mm:ss, isteğe bağlı 1–7 kesir hanesi. Saat dilimi/ofset içermez.";
            }
            foreach (var value in obj.Select(p => p.Value).ToArray()) Visit(value);
        }
        else if (node is JsonArray array)
            foreach (var value in array) Visit(value);
    }
}

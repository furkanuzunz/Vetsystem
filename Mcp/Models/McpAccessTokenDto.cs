using System.Text.Json.Serialization;

namespace Vetsystem.Mcp.Models;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class McpAccessRequest { }

public sealed record McpAccessTokenDto(string AccessToken, string TokenType,
    DateTimeOffset ExpiresAt, int ExpiresInSeconds, string Endpoint);

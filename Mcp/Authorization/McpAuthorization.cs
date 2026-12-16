namespace Vetsystem.Mcp.Authorization;

public static class McpAuthorization
{
    public const string Scheme = "Vetsystem.Mcp.Access";
    public const string Policy = "McpLocalReaders";
    public static readonly TimeSpan TokenLifetime = TimeSpan.FromMinutes(5);
}

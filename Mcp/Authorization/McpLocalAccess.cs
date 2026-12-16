using System.Net;

namespace Vetsystem.Mcp.Authorization;

// Yönlendirilmiş başlıklara güvenmeden, gerçek bağlantı ve tam origin kontrolü.
public static class McpLocalAccess
{
    public static bool IsMcpPath(PathString path) =>
        path.StartsWithSegments("/mcp", StringComparison.OrdinalIgnoreCase) ||
        path.StartsWithSegments("/api/v1/mcp/erisim", StringComparison.OrdinalIgnoreCase);

    public static bool IsAllowed(HttpContext context)
    {
        var address = context.Connection.RemoteIpAddress;
        if (address?.IsIPv4MappedToIPv6 == true) address = address.MapToIPv4();
        if (address is null || !IPAddress.IsLoopback(address)) return false;
        var request = context.Request;
        if (request.Scheme is not ("http" or "https") || request.Headers.Host.Count != 1)
            return false;
        var host = request.Host.Host;
        if (!string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase) &&
            host is not ("127.0.0.1" or "[::1]" or "::1")) return false;
        var origins = request.Headers.Origin;
        // Native MCP istemcisi Origin göndermez; tarayıcı origin'i varsa tam eşleşir.
        if (origins.Count == 0) return true;
        if (origins.Count != 1 || !Uri.TryCreate(origins[0], UriKind.Absolute, out var origin) ||
            origin.Scheme is not ("http" or "https") ||
            origin.UserInfo.Length != 0 || origin.AbsolutePath != "/" ||
            origin.Query.Length != 0 || origin.Fragment.Length != 0)
            return false;
        var originHost = origin.Host.Trim('[', ']');
        var requestHost = host.Trim('[', ']');
        var port = request.Host.Port ?? (request.Scheme == "https" ? 443 : 80);
        return string.Equals(origin.Scheme, request.Scheme, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(originHost, requestHost, StringComparison.OrdinalIgnoreCase) &&
            origin.Port == port;
    }
}

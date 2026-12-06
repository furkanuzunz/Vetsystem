using System.Net;
using Vetsystem.Models.Identity;

namespace Vetsystem.Security;

public sealed class LocalDemoAccess(IHostEnvironment environment,
    IHttpContextAccessor accessor)
{
    public const string DemoClaim = "vetsystem:local-demo";
    public bool DemoIcinYerelOrtam => environment.IsDevelopment() &&
        YerelIstekMi(accessor.HttpContext);

    public bool IzinliMi(ApplicationUser user) =>
        !user.GelistirmeDemoHesabi || DemoIcinYerelOrtam;

    public static bool YerelIstekMi(HttpContext? context)
    {
        if (context?.Connection.RemoteIpAddress is not { } remote ||
            !IPAddress.IsLoopback(remote)) return false;
        var host = context.Request.Host.Host;
        return string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase) ||
            IPAddress.TryParse(host.Trim('[', ']'), out var ip) &&
            IPAddress.IsLoopback(ip);
    }
}

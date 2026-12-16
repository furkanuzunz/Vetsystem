using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Vetsystem.Mcp.Models;
using Vetsystem.Models.Identity;
using Vetsystem.Security;

namespace Vetsystem.Mcp.Authorization;

// Token saklanmaz; kullanıcı, stamp ve son kullanım zamanı purpose-bound korunur.
public sealed class McpAccessTokenService(IDataProtectionProvider protection,
    UserManager<ApplicationUser> users, IUserClaimsPrincipalFactory<ApplicationUser> claims,
    IIstekKullanicisi actor, IHttpContextAccessor accessor, IHostEnvironment environment,
    LocalDemoAccess demo, TimeProvider clock)
{
    private readonly IDataProtector protector = protection.CreateProtector(
        "Vetsystem.Mcp.DevelopmentAccess.v1");

    public async Task<McpAccessTokenDto?> IssueAsync(CancellationToken cancellationToken)
    {
        if (!environment.IsDevelopment() || accessor.HttpContext is not { } context ||
            !McpLocalAccess.IsAllowed(context) || !actor.KimligiDogrulanmis ||
            actor.KullaniciId is null ||
            !Roller.TumRoller.Any(actor.RolundeMi)) return null;
        var user = await users.FindByIdAsync(actor.KullaniciId);
        cancellationToken.ThrowIfCancellationRequested();
        if (!await IsUsableAsync(user)) return null;
        var stamp = await users.GetSecurityStampAsync(user!);
        if (string.IsNullOrEmpty(stamp)) return null;
        var now = clock.GetUtcNow();
        var expiry = now.Add(McpAuthorization.TokenLifetime);
        var payload = new AccessTicket(user!.Id, stamp,
            now.ToUnixTimeMilliseconds(), expiry.ToUnixTimeMilliseconds());
        var token = protector.Protect(JsonSerializer.Serialize(payload));
        return new(token, "Bearer", expiry,
            (int)McpAuthorization.TokenLifetime.TotalSeconds, "/mcp");
    }

    public async Task<ClaimsPrincipal?> ValidateAsync(string token,
        CancellationToken cancellationToken)
    {
        if (!environment.IsDevelopment() || accessor.HttpContext is not { } context ||
            !McpLocalAccess.IsAllowed(context) || token.Length > 4096) return null;
        AccessTicket? ticket;
        try
        {
            ticket = JsonSerializer.Deserialize<AccessTicket>(protector.Unprotect(token));
        }
        catch (Exception error) when (error is CryptographicException or
            JsonException or FormatException or ArgumentException)
        {
            return null;
        }
        var now = clock.GetUtcNow().ToUnixTimeMilliseconds();
        if (ticket is null || string.IsNullOrWhiteSpace(ticket.UserId) ||
            string.IsNullOrWhiteSpace(ticket.SecurityStamp) || ticket.IssuedAt > now ||
            ticket.ExpiresAt <= now || ticket.ExpiresAt <= ticket.IssuedAt ||
            ticket.ExpiresAt - ticket.IssuedAt >
                (long)McpAuthorization.TokenLifetime.TotalMilliseconds) return null;
        var user = await users.FindByIdAsync(ticket.UserId);
        cancellationToken.ThrowIfCancellationRequested();
        if (!await IsUsableAsync(user)) return null;
        var stamp = await users.GetSecurityStampAsync(user!);
        if (string.IsNullOrEmpty(stamp) || !CryptographicOperations.FixedTimeEquals(
                SHA256.HashData(Encoding.UTF8.GetBytes(stamp)),
                SHA256.HashData(Encoding.UTF8.GetBytes(ticket.SecurityStamp)))) return null;
        // Rol ve profil bağları token içindeki bir iddiadan değil, güncel Identity'den gelir.
        return await claims.CreateAsync(user!);
    }

    private async Task<bool> IsUsableAsync(ApplicationUser? user) =>
        user is not null && !await users.IsLockedOutAsync(user) &&
        (!user.GelistirmeDemoHesabi || demo.DemoIcinYerelOrtam);

    private sealed record AccessTicket(string UserId, string SecurityStamp,
        long IssuedAt, long ExpiresAt);
}

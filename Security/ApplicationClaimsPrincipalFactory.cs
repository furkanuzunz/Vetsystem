using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Vetsystem.Models.Identity;

namespace Vetsystem.Security;

public sealed class ApplicationClaimsPrincipalFactory(
    UserManager<ApplicationUser> users, RoleManager<IdentityRole> roles,
    IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>(users, roles, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(
        ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        if (user.GelistirmeDemoHesabi)
            identity.AddClaim(new Claim(LocalDemoAccess.DemoClaim, "true"));
        return identity;
    }
}

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Vetsystem.Data;
using Vetsystem.Models.Identity;

namespace Vetsystem.Security;

public static class IdentityServiceExtensions
{
    public static IServiceCollection AddVetsystemIdentity(
        this IServiceCollection services, IHostEnvironment environment)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<IIstekKullanicisi, IstekKullanicisi>();
        services.AddScoped<LocalDemoAccess>();
        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = 10;
            options.Password.RequiredUniqueChars = 4;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = true;
            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            // E-posta gönderimi yok; doğrulanmış hesap iddia edilmez.
            options.SignIn.RequireConfirmedAccount = false;
        }).AddEntityFrameworkStores<ApplicationDbContext>()
            .AddErrorDescriber<TurkceIdentityErrorDescriber>()
            .AddClaimsPrincipalFactory<ApplicationClaimsPrincipalFactory>()
            .AddDefaultTokenProviders();
        services.Configure<SecurityStampValidatorOptions>(options =>
            options.ValidationInterval = TimeSpan.Zero);
        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = ".Vetsystem.Identity";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.SecurePolicy = environment.IsDevelopment()
                ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
            options.LoginPath = "/Hesap/Giris";
            options.AccessDeniedPath = "/Hesap/ErisimEngellendi";
            options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
            options.SlidingExpiration = true;
            options.Events.OnRedirectToLogin = context =>
            {
                if (context.Request.Path.StartsWithSegments("/api"))
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                else context.Response.Redirect(context.RedirectUri);
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = context =>
            {
                if (context.Request.Path.StartsWithSegments("/api"))
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                else context.Response.Redirect(context.RedirectUri);
                return Task.CompletedTask;
            };
            options.Events.OnValidatePrincipal = async context =>
            {
                await SecurityStampValidator.ValidatePrincipalAsync(context);
                if (context.Principal?.HasClaim(
                        LocalDemoAccess.DemoClaim, "true") == true &&
                    !context.HttpContext.RequestServices
                        .GetRequiredService<LocalDemoAccess>().DemoIcinYerelOrtam)
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(
                        IdentityConstants.ApplicationScheme);
                }
            };
        });
        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser().Build();
            options.AddPolicy(YetkiPolitikalari.UyeKayitlari,
                policy => policy.RequireAuthenticatedUser()
                    .RequireRole(Roller.Admin, Roller.Uye));
            options.AddPolicy(YetkiPolitikalari.HekimIslemleri,
                policy => policy.RequireAuthenticatedUser()
                    .RequireRole(Roller.Admin, Roller.Veteriner));
            options.AddPolicy(YetkiPolitikalari.KlinikIslemleri,
                policy => policy.RequireAuthenticatedUser()
                    .RequireRole(Roller.Admin, Roller.Veteriner));
        });
        return services;
    }
}

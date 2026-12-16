using Microsoft.AspNetCore.Authentication;
using ModelContextProtocol.AspNetCore;
using System.Text.Json;
using System.Text.Json.Serialization;
using Vetsystem.Mcp.Authorization;
using Vetsystem.Mcp.Tools;
using Vetsystem.Mcp.Services;
using Vetsystem.Security;

namespace Vetsystem.Mcp;

public static class McpServiceExtensions
{
    public static IServiceCollection AddVetsystemMcp(this IServiceCollection services,
        IHostEnvironment environment)
    {
        services.AddScoped<McpAccessTokenService>();
        services.AddScoped<McpVaccinationCalendarService>();
        // Varsayılan MVC/REST Identity cookie şeması değişmez.
        services.AddAuthentication().AddScheme<AuthenticationSchemeOptions,
            McpAccessAuthenticationHandler>(McpAuthorization.Scheme, _ => { });
        services.AddAuthorization(options => options.AddPolicy(McpAuthorization.Policy,
            policy => policy.AddAuthenticationSchemes(McpAuthorization.Scheme)
                .RequireAuthenticatedUser().RequireRole(Roller.TumRoller)));
        if (environment.IsDevelopment())
            services.AddMcpServer()
                .WithHttpTransport(options =>
                    options.SessionMode = HttpServerSessionMode.Stateless)
                .WithTools<VetsystemReadTools>(serializerOptions:
                    new JsonSerializerOptions(JsonSerializerDefaults.Web))
                .WithTools<VetsystemVaccinationTools>(serializerOptions:
                    new JsonSerializerOptions(JsonSerializerDefaults.Web))
                .WithTools<VetsystemAppointmentTools>(serializerOptions:
                    new JsonSerializerOptions(JsonSerializerDefaults.Web)
                    { Converters = { new JsonStringEnumConverter() } })
                .AddAuthorizationFilters();
        return services;
    }
}

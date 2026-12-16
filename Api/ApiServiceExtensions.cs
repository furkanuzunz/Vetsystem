using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;
using Vetsystem.Services;

namespace Vetsystem.Api;

public static class ApiServiceExtensions
{
    public static IServiceCollection AddVetsystemApi(this IServiceCollection services,
        IHostEnvironment environment)
    {
        services.AddScoped<ApiAntiforgeryFilter>();
        services.AddScoped<IApiOkumaService, ApiOkumaService>();
        services.AddScoped<IApiRandevuService, ApiRandevuService>();
        services.AddProblemDetails();
        services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-TOKEN";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = environment.IsDevelopment()
                ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        });
        services.Configure<JsonOptions>(options =>
        {
            options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
            options.JsonSerializerOptions.Converters.Add(
                new JsonStringEnumConverter(allowIntegerValues: false));
        });
        services.Configure<ApiBehaviorOptions>(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
            {
                var errors = context.ModelState.Where(x => x.Value!.Errors.Count > 0)
                    .ToDictionary(x => x.Key, x => x.Value!.Errors.Select(e =>
                        e.Exception is not null || x.Key.StartsWith('$')
                            ? "İstek gövdesi veya parametre biçimi geçersiz."
                            : string.IsNullOrEmpty(e.ErrorMessage)
                                ? "Geçersiz değer." : e.ErrorMessage).ToArray());
                return new BadRequestObjectResult(new ValidationProblemDetails(errors)
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "İstek alanlarını kontrol ediniz."
                });
            };
        });
        services.AddOpenApi("v1", options =>
        {
            // MVC HTML action'ları JSON API sözleşmesine dahil edilmez.
            options.ShouldInclude = description =>
                description.RelativePath?.StartsWith("api/v1/", StringComparison.Ordinal) == true;
            options.AddOperationTransformer((operation, context, cancellationToken) =>
            {
                var roles = context.Description.ActionDescriptor.EndpointMetadata
                    .OfType<IAuthorizeData>().Select(a => a.Roles)
                    .Where(r => !string.IsNullOrWhiteSpace(r));
                operation.Description = (operation.Description ?? "") +
                    " Identity oturum cookie'si gereklidir. Rol kısıtları birlikte uygulanır: " +
                    string.Join("; ", roles) + ".";
                if (context.Description.HttpMethod is "POST" or "PUT" or "PATCH" or "DELETE")
                {
                    operation.Parameters ??= [];
                    operation.Parameters.Add(new OpenApiParameter
                    {
                        Name = "X-CSRF-TOKEN", In = ParameterLocation.Header,
                        Required = true,
                        Description = "GET /api/v1/oturum/antiforgery yanıtındaki token; aynı oturum/cookie ile gönderilir.",
                        Schema = new OpenApiSchema { Type = JsonSchemaType.String }
                    });
                }
                return Task.CompletedTask;
            });
            options.AddDocumentTransformer((document, context, cancellationToken) =>
            {
                document.Info.Title = "Vetsystem REST API";
                document.Info.Version = "v1";
                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                document.Components.SecuritySchemes["IdentityCookie"] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.ApiKey, In = ParameterLocation.Cookie,
                    Name = ".Vetsystem.Identity",
                    Description = "Mevcut MVC giriş formundan alınan Identity oturum cookie'si."
                };
                foreach (var path in document.Paths.Values)
                {
                    if (path.Operations is null) continue;
                    foreach (var operation in path.Operations.Values)
                    {
                        operation.Security ??= [];
                        operation.Security.Add(new OpenApiSecurityRequirement
                        {
                            [new OpenApiSecuritySchemeReference("IdentityCookie", document)] = []
                        });
                    }
                }
                return Task.CompletedTask;
            });
        });
        return services;
    }
}

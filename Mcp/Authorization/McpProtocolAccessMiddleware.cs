using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

namespace Vetsystem.Mcp.Authorization;

// Stateless SDK yalnız POST açar. Desteklenmeyen metot ve alt yollar da aynı
// Bearer policy'sinden geçer; MVC'nin cookie yönlendirmesine düşmez.
public sealed class McpProtocolAccessMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context,
        IAuthorizationPolicyProvider policies, IPolicyEvaluator evaluator,
        IAuthorizationMiddlewareResultHandler results)
    {
        if (!context.Request.Path.StartsWithSegments("/mcp",
                StringComparison.OrdinalIgnoreCase))
        {
            await next(context);
            return;
        }
        var policy = await policies.GetPolicyAsync(McpAuthorization.Policy)
            ?? throw new InvalidOperationException("MCP erişim policy'si kayıtlı değil.");
        var identity = await evaluator.AuthenticateAsync(policy, context);
        var authorization = await evaluator.AuthorizeAsync(policy, identity,
            context, context);
        await results.HandleAsync(next, context, policy, authorization);
    }
}

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Vetsystem.Filters;

// Identity yetkilendirmesi gelene kadar tüm CRUD action'larını kapatır.
[AttributeUsage(AttributeTargets.Class)]
public sealed class DevelopmentOnlyAttribute : TypeFilterAttribute
{
    public DevelopmentOnlyAttribute() : base(typeof(DevelopmentOnlyFilter))
    {
    }
}

public sealed class DevelopmentOnlyFilter(IHostEnvironment environment)
    : IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        if (!environment.IsDevelopment())
        {
            context.Result = new NotFoundResult();
        }
    }
}

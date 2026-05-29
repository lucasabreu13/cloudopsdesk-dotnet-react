using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CloudOpsDesk.Api.Auth;

public sealed class TenantScopeFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (!context.RouteData.Values.TryGetValue("tenantSlug", out var routeTenant))
        {
            await next();
            return;
        }

        var tenantClaim = context.HttpContext.User.FindFirst("tenant_slug")?.Value;

        if (string.IsNullOrWhiteSpace(tenantClaim)
            || (!string.Equals(tenantClaim, "*", StringComparison.Ordinal)
                && !string.Equals(tenantClaim, routeTenant?.ToString(), StringComparison.OrdinalIgnoreCase)))
        {
            context.Result = new ForbidResult();
            return;
        }

        await next();
    }
}

using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Souqly.DataAccess.Data;

namespace Souqly.DataAccess.Hubs;

public sealed class HubScopeMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, SouqlyDbContext db, HubScope scope)
    {
        var principal = context.User;
        if (principal.Identity?.IsAuthenticated == true)
        {
            var isAdmin = principal.IsInRole("Admin") || principal.IsInRole("Administrator");
            scope.BypassHubFilter = isAdmin;
            scope.IsHubStaff = principal.IsInRole("HubStaff");

            if (scope.IsHubStaff)
            {
                var userIdValue = principal.FindFirstValue(ClaimTypes.NameIdentifier);
                if (Guid.TryParse(userIdValue, out var userId))
                {
                    scope.HubId = await db.HubStaff.AsNoTracking()
                        .Where(staff => staff.UserId == userId && staff.IsActive && staff.Hub.IsActive)
                        .Select(staff => (int?)staff.HubId)
                        .SingleOrDefaultAsync(context.RequestAborted);
                }
            }

            scope.IsHubStaff = scope.IsHubStaff || scope.HubId.HasValue;
        }

        if (scope.IsHubStaff && !scope.BypassHubFilter)
        {
            var path = context.Request.Path;
            var allowed = path.StartsWithSegments("/hub") ||
                          path.StartsWithSegments("/error") ||
                          path.StartsWithSegments("/notifications") ||
                          path.StartsWithSegments("/account/logout") ||
                          path.StartsWithSegments("/identity/account/logout") ||
                          path.StartsWithSegments("/account/accessdenied");
            if (!allowed)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }
        }

        await next(context);
    }
}

using System.Linq;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PlanillaVentas.Api.Shared.Rbac;

namespace PlanillaVentas.Api.Modules.Users;

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/users")
            .WithTags("Users")
            .RequireAuthorization(PolicyNames.AnyAuthenticated);

        group.MapGet("/me", (HttpContext context) =>
        {
            var projects = context.User.FindAll("project").Select(claim => claim.Value).ToArray();

                return Results.Ok(new
                {
                userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                username = context.User.FindFirst(ClaimTypes.Name)?.Value,
                role = context.User.FindFirst(ClaimTypes.Role)?.Value,
                projects
            });
        });

        return app;
    }
}

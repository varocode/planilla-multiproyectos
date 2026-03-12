using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using PlanillaVentas.Api.Shared.Contracts;

namespace PlanillaVentas.Api.Shared.Rbac;

public static class ProjectScopeAuthorizer
{
    public static async Task<IResult?> AuthorizeAsync(
        HttpContext context,
        IAuthorizationService authorizationService,
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        var authResult = await authorizationService.AuthorizeAsync(
            context.User,
            resource: projectId,
            policyName: PolicyNames.ProjectScopeAccess);

        if (authResult.Succeeded)
        {
            return null;
        }

        return Results.Json(
            new ApiError(ErrorCodes.Forbidden, "Access denied for the requested project scope."),
            statusCode: StatusCodes.Status403Forbidden);
    }
}

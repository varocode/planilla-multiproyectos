using System;
using System.Threading;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PlanillaVentas.Api.Shared.Rbac;

namespace PlanillaVentas.Api.Modules.Audit;

public static class AuditEndpoints
{
    public static IEndpointRouteBuilder MapAuditEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/audit")
            .WithTags("Audit")
            .RequireAuthorization(PolicyNames.CanViewAuditTrail);

        group.MapGet("/{projectId:guid}", async (
            Guid projectId,
            HttpContext context,
            IAuthorizationService authorizationService,
            IAuditTrailService auditTrail,
            CancellationToken ct) =>
        {
            var forbiddenResult = await ProjectScopeAuthorizer.AuthorizeAsync(context, authorizationService, projectId, ct);
            if (forbiddenResult is not null)
            {
                return forbiddenResult;
            }

            return Results.Ok(auditTrail.GetByProject(projectId));
        });

        return app;
    }
}

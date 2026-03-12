using System;
using System.Threading;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PlanillaVentas.Api.Shared.Contracts;
using PlanillaVentas.Api.Shared.Rbac;

namespace PlanillaVentas.Api.Modules.Projects;

public static class ProjectEndpoints
{
    public static IEndpointRouteBuilder MapProjectEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/projects")
            .WithTags("Projects")
            .RequireAuthorization(PolicyNames.AnyAuthenticated);

        group.MapGet("/{projectId:guid}", async (
            Guid projectId,
            HttpContext context,
            IAuthorizationService authorizationService,
            IProjectCatalogService projects,
            CancellationToken ct) =>
        {
            var forbiddenResult = await ProjectScopeAuthorizer.AuthorizeAsync(context, authorizationService, projectId, ct);
            if (forbiddenResult is not null)
            {
                return forbiddenResult;
            }

            var project = projects.GetRequired(projectId);
            return Results.Ok(new ProjectConfigurationResponse(project.ProjectId, project.Name, project.IsActive, project.DuplicateRule));
        });

        return app;
    }
}

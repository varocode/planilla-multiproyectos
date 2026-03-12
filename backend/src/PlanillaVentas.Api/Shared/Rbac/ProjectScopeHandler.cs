using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;

namespace PlanillaVentas.Api.Shared.Rbac;

public sealed class ProjectScopeHandler : AuthorizationHandler<ProjectScopeRequirement, Guid>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ProjectScopeRequirement requirement,
        Guid projectId)
    {
        if (!context.User.Identity?.IsAuthenticated ?? true)
        {
            return Task.CompletedTask;
        }

        var assignedProjectIds = context.User
            .FindAll("project")
            .Select(claim => Guid.TryParse(claim.Value, out var value) ? value : Guid.Empty)
            .Where(id => id != Guid.Empty);

        if (assignedProjectIds.Contains(projectId))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.Extensions.DependencyInjection;
using PlanillaVentas.Domain.Common.Enums;

namespace PlanillaVentas.Api.Shared.Rbac;

public static class RbacServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationRbac(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            options.AddPolicy(PolicyNames.AnyAuthenticated, policy =>
            {
                policy.RequireAuthenticatedUser();
            });

            options.AddPolicy(PolicyNames.CanCreateSale, policy =>
            {
                policy.RequireAuthenticatedUser();
                policy.RequireRole(
                    AppRole.Admin.ToString(),
                    AppRole.Supervisor.ToString(),
                    AppRole.Agent.ToString());
            });

            options.AddPolicy(PolicyNames.CanVerifySale, policy =>
            {
                policy.RequireAuthenticatedUser();
                policy.RequireRole(
                    AppRole.Admin.ToString(),
                    AppRole.Supervisor.ToString(),
                    AppRole.Verifier.ToString());
            });

            options.AddPolicy(PolicyNames.CanExportSensitiveReport, policy =>
            {
                policy.RequireAuthenticatedUser();
                policy.RequireRole(AppRole.Admin.ToString(), AppRole.Supervisor.ToString());
            });

            options.AddPolicy(PolicyNames.CanViewDashboard, policy =>
            {
                policy.RequireAuthenticatedUser();
                policy.RequireRole(AppRole.Admin.ToString(), AppRole.Supervisor.ToString());
            });

            options.AddPolicy(PolicyNames.CanViewAuditTrail, policy =>
            {
                policy.RequireAuthenticatedUser();
                policy.RequireRole(AppRole.Admin.ToString(), AppRole.Supervisor.ToString());
            });

            options.AddPolicy(PolicyNames.ProjectScopeAccess, policy =>
            {
                policy.RequireAuthenticatedUser();
                policy.Requirements.Add(new ProjectScopeRequirement());
            });
        });

        services.AddSingleton<IAuthorizationHandler, ProjectScopeHandler>();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, ApiErrorAuthorizationMiddlewareResultHandler>();

        return services;
    }
}

using System;
using System.Linq;
using System.Threading;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PlanillaVentas.Api.Modules.Audit;
using PlanillaVentas.Api.Modules.Sales;
using PlanillaVentas.Api.Shared.Contracts;
using PlanillaVentas.Api.Shared.Rbac;
using PlanillaVentas.Domain.Common.Enums;

namespace PlanillaVentas.Api.Modules.Dashboard;

public static class DashboardEndpoints
{
    public static IEndpointRouteBuilder MapDashboardEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/dashboard")
            .WithTags("Dashboard")
            .RequireAuthorization(PolicyNames.CanViewDashboard);

        group.MapGet("/{projectId:guid}", async (
            Guid projectId,
            DateOnly? fromDate,
            DateOnly? toDate,
            HttpContext context,
            IAuthorizationService authorizationService,
            ISalesService salesService,
            IAuditTrailService auditTrail,
            CancellationToken ct) =>
        {
            var forbiddenResult = await ProjectScopeAuthorizer.AuthorizeAsync(context, authorizationService, projectId, ct);
            if (forbiddenResult is not null)
            {
                return forbiddenResult;
            }

            if (fromDate.HasValue && toDate.HasValue && fromDate > toDate)
            {
                return Results.BadRequest(new ApiError(ErrorCodes.InvalidPayload, "fromDate cannot be greater than toDate."));
            }

            var filteredSales = salesService
                .GetByProject(projectId)
                .Where(sale => !fromDate.HasValue || sale.SaleDate >= fromDate.Value)
                .Where(sale => !toDate.HasValue || sale.SaleDate <= toDate.Value)
                .ToArray();

            var totalSales = filteredSales.Length;
            var approvedCount = filteredSales.Count(sale => sale.State == SaleState.Approved);
            var rejectedCount = filteredSales.Count(sale => sale.State == SaleState.Rejected);
            var verifiedTotal = approvedCount + rejectedCount;
            var duplicateBlockedCount = auditTrail
                .GetByProject(projectId)
                .Count(entry => entry.Action == "DUPLICATE_BLOCKED");

            var salesByState = filteredSales
                .GroupBy(sale => sale.State)
                .Select(grouping => new SalesByStateItem(grouping.Key, grouping.Count()))
                .OrderBy(item => item.State)
                .ToArray();

            var salesByAgent = filteredSales
                .GroupBy(sale => sale.CreatedByUserId)
                .Select(grouping => new SalesByAgentItem(grouping.Key, grouping.Count()))
                .OrderByDescending(item => item.Count)
                .ThenBy(item => item.AgentUserId)
                .ToArray();

            var approvalRate = verifiedTotal == 0 ? 0m : decimal.Round((decimal)approvedCount / verifiedTotal, 4);
            var rejectionRate = verifiedTotal == 0 ? 0m : decimal.Round((decimal)rejectedCount / verifiedTotal, 4);

            return Results.Ok(new DashboardSummaryResponse(
                projectId,
                fromDate,
                toDate,
                totalSales,
                approvedCount,
                rejectedCount,
                duplicateBlockedCount,
                approvalRate,
                rejectionRate,
                salesByState,
                salesByAgent));
        });

        return app;
    }
}

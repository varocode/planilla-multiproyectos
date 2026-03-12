using System;
using System.Linq;
using System.Security.Claims;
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

namespace PlanillaVentas.Api.Modules.Reports;

public static class ReportEndpoints
{
    public static IEndpointRouteBuilder MapReportEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/reports")
            .WithTags("Reports")
            .RequireAuthorization(PolicyNames.CanExportSensitiveReport);

        group.MapGet("/{projectId:guid}", async (
            Guid projectId,
            int page,
            int pageSize,
            DateOnly? fromDate,
            DateOnly? toDate,
            string? state,
            HttpContext context,
            IAuthorizationService authorizationService,
            ISalesService salesService,
            CancellationToken ct) =>
        {
            var forbiddenResult = await ProjectScopeAuthorizer.AuthorizeAsync(context, authorizationService, projectId, ct);
            if (forbiddenResult is not null)
            {
                return forbiddenResult;
            }

            if (page <= 0 || pageSize <= 0)
            {
                return Results.BadRequest(new ApiError(ErrorCodes.InvalidPayload, "Page and pageSize must be positive integers."));
            }

            if (fromDate.HasValue && toDate.HasValue && fromDate > toDate)
            {
                return Results.BadRequest(new ApiError(ErrorCodes.InvalidPayload, "fromDate cannot be greater than toDate."));
            }

            SaleState? parsedState = null;
            if (!string.IsNullOrWhiteSpace(state))
            {
                if (!Enum.TryParse<SaleState>(state, ignoreCase: true, out var value))
                {
                    return Results.BadRequest(new ApiError(ErrorCodes.InvalidPayload, "state filter is invalid."));
                }

                parsedState = value;
            }

            var effectivePageSize = Math.Min(pageSize, 200);

            var filteredSales = salesService
                .GetByProject(projectId)
                .Where(sale => !fromDate.HasValue || sale.SaleDate >= fromDate.Value)
                .Where(sale => !toDate.HasValue || sale.SaleDate <= toDate.Value)
                .Where(sale => !parsedState.HasValue || sale.State == parsedState.Value)
                .ToArray();

            var totalCount = filteredSales.Length;
            var items = filteredSales
                .Skip((page - 1) * effectivePageSize)
                .Take(effectivePageSize)
                .ToArray();

            return Results.Ok(new PagedResponse<SaleResponse>(
                items,
                page,
                effectivePageSize,
                totalCount));
        });

        group.MapGet("/{projectId:guid}/export", async (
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

            var exportRows = salesService
                .GetByProject(projectId)
                .Where(sale => !fromDate.HasValue || sale.SaleDate >= fromDate.Value)
                .Where(sale => !toDate.HasValue || sale.SaleDate <= toDate.Value)
                .Count();

            var actorUserId = Guid.Parse(context.User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            auditTrail.Append(new AuditEventEntry(
                Guid.NewGuid(),
                DateTimeOffset.UtcNow,
                actorUserId,
                "REPORT_EXPORT_GENERATED",
                "REPORT",
                Guid.NewGuid(),
                projectId,
                null,
                AuditSnapshot.FromPairs(
                    ("format", "xlsx"),
                    ("rows", exportRows),
                    ("from", fromDate),
                    ("to", toDate))));

            return Results.Ok(new
            {
                projectId,
                format = "xlsx",
                rows = exportRows,
                fromDate,
                toDate,
                generatedAt = DateTimeOffset.UtcNow
            });
        });

        return app;
    }
}

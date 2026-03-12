using System;
using System.Security.Claims;
using System.Threading;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PlanillaVentas.Api.Modules.Audit;
using PlanillaVentas.Api.Modules.Projects;
using PlanillaVentas.Api.Shared.Contracts;
using PlanillaVentas.Api.Shared.Rbac;
using PlanillaVentas.Domain.Common.Enums;

namespace PlanillaVentas.Api.Modules.Sales;

public static class SalesEndpoints
{
    public static IEndpointRouteBuilder MapSalesEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/sales")
            .WithTags("Sales")
            .RequireAuthorization(PolicyNames.CanCreateSale);

        group.MapGet("/{projectId:guid}", async (
            Guid projectId,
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

            return Results.Ok(salesService.GetByProject(projectId));
        });

        group.MapPost("/", async (
            CreateSaleRequest request,
            HttpContext context,
            IAuthorizationService authorizationService,
            IProjectCatalogService projects,
            ISalesService salesService,
            IAuditTrailService auditTrail,
            CancellationToken ct) =>
        {
            var forbiddenResult = await ProjectScopeAuthorizer.AuthorizeAsync(context, authorizationService, request.ProjectId, ct);
            if (forbiddenResult is not null)
            {
                return forbiddenResult;
            }

            var project = projects.GetRequired(request.ProjectId);
            if (!project.IsActive)
            {
                return Results.BadRequest(new ApiError(ErrorCodes.InvalidState, "Project must be active before creating sales."));
            }

            if (!projects.IsAllowedDuplicateRule(project.DuplicateRule))
            {
                return Results.BadRequest(new ApiError(ErrorCodes.InvalidPayload, "Project duplicate rule is not part of allowed catalog."));
            }

            var actorUserId = Guid.Parse(context.User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var creation = salesService.Create(request, actorUserId, project.DuplicateRule);

            if (!creation.Success)
            {
                if (creation.Error?.Code == ErrorCodes.DuplicateDetected)
                {
                    auditTrail.Append(new AuditEventEntry(
                        Guid.NewGuid(),
                        DateTimeOffset.UtcNow,
                        actorUserId,
                        "DUPLICATE_BLOCKED",
                        "SALE",
                        Guid.Empty,
                        request.ProjectId,
                        null,
                        AuditSnapshot.FromPairs(
                            ("duplicateRule", project.DuplicateRule),
                            ("documentId", request.DocumentId.Trim()),
                            ("phone", request.Phone.Trim()))));
                }

                return creation.Error?.Code == ErrorCodes.DuplicateDetected
                    ? Results.Conflict(creation.Error)
                    : Results.BadRequest(creation.Error);
            }

            var sale = creation.Sale!;
            auditTrail.Append(new AuditEventEntry(
                Guid.NewGuid(),
                DateTimeOffset.UtcNow,
                actorUserId,
                "SALE_CREATED",
                "SALE",
                sale.SaleId,
                sale.ProjectId,
                null,
                AuditSnapshot.FromPairs(
                    ("state", sale.State),
                    ("fullName", sale.FullName),
                    ("documentId", sale.DocumentId),
                    ("phone", sale.Phone),
                    ("saleDate", sale.SaleDate))));

            return Results.Created($"/api/sales/{sale.ProjectId}", sale);
        });

        group.MapPut("/{saleId:guid}/correct", async (
            Guid saleId,
            CorrectSaleRequest request,
            HttpContext context,
            IAuthorizationService authorizationService,
            IProjectCatalogService projects,
            ISalesService salesService,
            IAuditTrailService auditTrail,
            CancellationToken ct) =>
        {
            var existing = salesService.GetById(saleId);
            if (existing is null)
            {
                return Results.BadRequest(new ApiError(ErrorCodes.InvalidPayload, "Sale not found."));
            }

            var forbiddenResult = await ProjectScopeAuthorizer.AuthorizeAsync(context, authorizationService, existing.ProjectId, ct);
            if (forbiddenResult is not null)
            {
                return forbiddenResult;
            }

            if (!projects.TryGet(existing.ProjectId, out var project) || !project.IsActive)
            {
                return Results.BadRequest(new ApiError(ErrorCodes.InvalidState, "Project must be active before correcting sales."));
            }

            if (!projects.IsAllowedDuplicateRule(project.DuplicateRule))
            {
                return Results.BadRequest(new ApiError(ErrorCodes.InvalidPayload, "Project duplicate rule is not part of allowed catalog."));
            }

            var actorUserId = Guid.Parse(context.User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var correction = salesService.Correct(saleId, request, project.DuplicateRule);
            if (!correction.Success)
            {
                if (correction.Error?.Code == ErrorCodes.DuplicateDetected)
                {
                    auditTrail.Append(new AuditEventEntry(
                        Guid.NewGuid(),
                        DateTimeOffset.UtcNow,
                        actorUserId,
                        "DUPLICATE_BLOCKED",
                        "SALE",
                        saleId,
                        existing.ProjectId,
                        AuditSnapshot.FromPairs(
                            ("state", SaleState.Rejected),
                            ("documentId", existing.DocumentId),
                            ("phone", existing.Phone)),
                        AuditSnapshot.FromPairs(
                            ("state", SaleState.Corrected),
                            ("duplicateRule", project.DuplicateRule),
                            ("documentId", request.DocumentId.Trim()),
                            ("phone", request.Phone.Trim()))));
                }

                return correction.Error?.Code == ErrorCodes.DuplicateDetected
                    ? Results.Conflict(correction.Error)
                    : Results.BadRequest(correction.Error);
            }

            var correctedSale = correction.Sale!;
            auditTrail.Append(new AuditEventEntry(
                Guid.NewGuid(),
                DateTimeOffset.UtcNow,
                actorUserId,
                "SALE_UPDATED",
                "SALE",
                correctedSale.SaleId,
                correctedSale.ProjectId,
                AuditSnapshot.FromPairs(
                    ("state", SaleState.Rejected),
                    ("fullName", existing.FullName),
                    ("documentId", existing.DocumentId),
                    ("phone", existing.Phone),
                    ("saleDate", existing.SaleDate)),
                AuditSnapshot.FromPairs(
                    ("state", SaleState.Corrected),
                    ("fullName", correctedSale.FullName),
                    ("documentId", correctedSale.DocumentId),
                    ("phone", correctedSale.Phone),
                    ("saleDate", correctedSale.SaleDate))));

            auditTrail.Append(new AuditEventEntry(
                Guid.NewGuid(),
                DateTimeOffset.UtcNow,
                actorUserId,
                "SALE_STATE_CHANGED",
                "SALE",
                correctedSale.SaleId,
                correctedSale.ProjectId,
                AuditSnapshot.FromPairs(("state", SaleState.Corrected)),
                AuditSnapshot.FromPairs(("state", SaleState.PendingVerification))));

            return Results.Ok(correctedSale);
        });

        return app;
    }
}

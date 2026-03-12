using System;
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

namespace PlanillaVentas.Api.Modules.Verification;

public static class VerificationEndpoints
{
    public static IEndpointRouteBuilder MapVerificationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/verification")
            .WithTags("Verification")
            .RequireAuthorization(PolicyNames.CanVerifySale);

        group.MapPut("/{saleId:guid}/approve", async (
            Guid saleId,
            ISalesService sales,
            IAuditTrailService audit,
            HttpContext context,
            IAuthorizationService authorizationService,
            CancellationToken ct) =>
        {
            var current = sales.GetById(saleId);
            if (current is null)
            {
                return Results.BadRequest(new ApiError(ErrorCodes.InvalidPayload, "Sale not found."));
            }

            var forbiddenResult = await ProjectScopeAuthorizer.AuthorizeAsync(context, authorizationService, current.ProjectId, ct);
            if (forbiddenResult is not null)
            {
                return forbiddenResult;
            }

            var actorUserId = Guid.Parse(context.User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var transition = sales.ChangeState(saleId, SaleState.Approved);
            if (!transition.Success)
            {
                return Results.BadRequest(transition.Error);
            }

            var sale = transition.Sale!;
            audit.Append(new AuditEventEntry(
                Guid.NewGuid(),
                DateTimeOffset.UtcNow,
                actorUserId,
                "SALE_STATE_CHANGED",
                "SALE",
                sale.SaleId,
                sale.ProjectId,
                AuditSnapshot.FromPairs(("state", current.State)),
                AuditSnapshot.FromPairs(("state", SaleState.Approved))));

            return Results.Ok(sale);
        });

        group.MapPut("/{saleId:guid}/reject", async (
            Guid saleId,
            RejectSaleRequest request,
            ISalesService sales,
            IAuditTrailService audit,
            HttpContext context,
            IAuthorizationService authorizationService,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.Reason))
            {
                return Results.BadRequest(new ApiError(ErrorCodes.InvalidPayload, "Reject reason is required."));
            }

            var current = sales.GetById(saleId);
            if (current is null)
            {
                return Results.BadRequest(new ApiError(ErrorCodes.InvalidPayload, "Sale not found."));
            }

            var forbiddenResult = await ProjectScopeAuthorizer.AuthorizeAsync(context, authorizationService, current.ProjectId, ct);
            if (forbiddenResult is not null)
            {
                return forbiddenResult;
            }

            var actorUserId = Guid.Parse(context.User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var transition = sales.ChangeState(saleId, SaleState.Rejected);
            if (!transition.Success)
            {
                return Results.BadRequest(transition.Error);
            }

            var sale = transition.Sale!;
            audit.Append(new AuditEventEntry(
                Guid.NewGuid(),
                DateTimeOffset.UtcNow,
                actorUserId,
                "SALE_STATE_CHANGED",
                "SALE",
                sale.SaleId,
                sale.ProjectId,
                AuditSnapshot.FromPairs(("state", current.State)),
                AuditSnapshot.FromPairs(
                    ("state", SaleState.Rejected),
                    ("reason", request.Reason.Trim()))));

            return Results.Ok(sale);
        });

        return app;
    }
}

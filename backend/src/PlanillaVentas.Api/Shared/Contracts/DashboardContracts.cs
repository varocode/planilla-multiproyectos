using System;
using System.Collections.Generic;
using PlanillaVentas.Domain.Common.Enums;

namespace PlanillaVentas.Api.Shared.Contracts;

public sealed record DashboardSummaryResponse(
    Guid ProjectId,
    DateOnly? FromDate,
    DateOnly? ToDate,
    int TotalSales,
    int ApprovedCount,
    int RejectedCount,
    int DuplicateBlockedCount,
    decimal ApprovalRate,
    decimal RejectionRate,
    IReadOnlyCollection<SalesByStateItem> SalesByState,
    IReadOnlyCollection<SalesByAgentItem> SalesByAgent);

public sealed record SalesByStateItem(SaleState State, int Count);

public sealed record SalesByAgentItem(Guid AgentUserId, int Count);

using System;
using PlanillaVentas.Domain.Common.Enums;

namespace PlanillaVentas.Api.Shared.Contracts;

public sealed record CreateSaleRequest(
    Guid ProjectId,
    string FullName,
    string DocumentId,
    string Phone,
    string? Email,
    DateOnly SaleDate,
    string? AgentNotes);

public sealed record SaleResponse(
    Guid SaleId,
    Guid ProjectId,
    string FullName,
    string DocumentId,
    string Phone,
    string? Email,
    DateOnly SaleDate,
    SaleState State,
    Guid CreatedByUserId,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

public sealed record RejectSaleRequest(string Reason);

public sealed record CorrectSaleRequest(
    string FullName,
    string DocumentId,
    string Phone,
    string? Email,
    DateOnly SaleDate,
    string? AgentNotes);

public sealed record ProjectConfigurationResponse(
    Guid ProjectId,
    string Name,
    bool IsActive,
    DuplicateRule? DuplicateRule);

using System;

namespace PlanillaVentas.Infrastructure.Persistence.Models;

public sealed class SaleRecord
{
    public Guid SaleId { get; set; }
    public Guid ProjectId { get; set; }
    public Guid CreatedByUserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string DocumentId { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public DateOnly SaleDate { get; set; }
    public string State { get; set; } = string.Empty;
    public string? AgentNotes { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
}

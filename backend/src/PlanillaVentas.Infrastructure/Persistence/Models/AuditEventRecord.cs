using System;

namespace PlanillaVentas.Infrastructure.Persistence.Models;

public sealed class AuditEventRecord
{
    public Guid EventId { get; set; }
    public Guid? ProjectId { get; set; }
    public Guid ActorUserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
    public string? BeforeJson { get; set; }
    public string? AfterJson { get; set; }
    public DateTimeOffset OccurredAtUtc { get; set; }
}

using System;

namespace PlanillaVentas.Infrastructure.Persistence.Models;

public sealed class ProjectRecord
{
    public Guid ProjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string? DuplicateRule { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
}

using System;

namespace PlanillaVentas.Infrastructure.Persistence.Models;

public sealed class UserProjectAssignmentRecord
{
    public Guid UserId { get; set; }
    public Guid ProjectId { get; set; }
    public DateTimeOffset AssignedAtUtc { get; set; }
}

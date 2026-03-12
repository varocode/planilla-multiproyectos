using System;

namespace PlanillaVentas.Domain.Common.Primitives;

public readonly record struct ProjectScope(Guid ProjectId)
{
    public static ProjectScope From(Guid projectId)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(projectId, Guid.Empty);
        return new ProjectScope(projectId);
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace PlanillaVentas.Api.Modules.Audit;

public sealed record AuditEventEntry(
    Guid EventId,
    DateTimeOffset OccurredAtUtc,
    Guid ActorUserId,
    string Action,
    string EntityType,
    Guid EntityId,
    Guid? ProjectId,
    string? Before,
    string? After);

public interface IAuditTrailService
{
    void Append(AuditEventEntry entry);
    IReadOnlyCollection<AuditEventEntry> GetByProject(Guid projectId);
}

public sealed class AuditTrailService : IAuditTrailService
{
    private readonly List<AuditEventEntry> _events = [];
    private readonly object _syncLock = new();

    public void Append(AuditEventEntry entry)
    {
        lock (_syncLock)
        {
            _events.Add(entry);
        }
    }

    public IReadOnlyCollection<AuditEventEntry> GetByProject(Guid projectId)
    {
        lock (_syncLock)
        {
            return _events
                .Where(auditEvent => auditEvent.ProjectId == projectId)
                .OrderByDescending(auditEvent => auditEvent.OccurredAtUtc)
                .ThenByDescending(auditEvent => auditEvent.EventId)
                .ToArray();
        }
    }
}

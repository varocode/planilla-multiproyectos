using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PlanillaVentas.Infrastructure.Persistence.Models;

namespace PlanillaVentas.Infrastructure.Persistence.Configurations;

public sealed class AuditEventRecordConfiguration : IEntityTypeConfiguration<AuditEventRecord>
{
    public void Configure(EntityTypeBuilder<AuditEventRecord> builder)
    {
        builder.ToTable("audit_events");
        builder.HasKey(auditEvent => auditEvent.EventId);

        builder.Property(auditEvent => auditEvent.EventId).HasColumnName("event_id");
        builder.Property(auditEvent => auditEvent.ProjectId).HasColumnName("project_id");
        builder.Property(auditEvent => auditEvent.ActorUserId).HasColumnName("actor_user_id").IsRequired();
        builder.Property(auditEvent => auditEvent.Action).HasColumnName("action").HasMaxLength(80).IsRequired();
        builder.Property(auditEvent => auditEvent.EntityType).HasColumnName("entity_type").HasMaxLength(80).IsRequired();
        builder.Property(auditEvent => auditEvent.EntityId).HasColumnName("entity_id").IsRequired();
        builder.Property(auditEvent => auditEvent.BeforeJson).HasColumnName("before_json");
        builder.Property(auditEvent => auditEvent.AfterJson).HasColumnName("after_json");
        builder.Property(auditEvent => auditEvent.OccurredAtUtc).HasColumnName("occurred_at_utc").IsRequired();

        builder.HasIndex(auditEvent => new { auditEvent.ProjectId, auditEvent.OccurredAtUtc });
        builder.HasIndex(auditEvent => new { auditEvent.ActorUserId, auditEvent.OccurredAtUtc });
    }
}

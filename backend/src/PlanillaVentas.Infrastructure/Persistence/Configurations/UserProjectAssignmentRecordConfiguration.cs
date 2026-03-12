using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PlanillaVentas.Infrastructure.Persistence.Models;

namespace PlanillaVentas.Infrastructure.Persistence.Configurations;

public sealed class UserProjectAssignmentRecordConfiguration : IEntityTypeConfiguration<UserProjectAssignmentRecord>
{
    public void Configure(EntityTypeBuilder<UserProjectAssignmentRecord> builder)
    {
        builder.ToTable("user_project_assignments");
        builder.HasKey(assignment => new { assignment.UserId, assignment.ProjectId });

        builder.Property(assignment => assignment.UserId).HasColumnName("user_id");
        builder.Property(assignment => assignment.ProjectId).HasColumnName("project_id");
        builder.Property(assignment => assignment.AssignedAtUtc).HasColumnName("assigned_at_utc").IsRequired();
    }
}

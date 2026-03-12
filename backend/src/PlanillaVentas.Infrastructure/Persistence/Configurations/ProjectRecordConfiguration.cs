using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PlanillaVentas.Infrastructure.Persistence.Models;

namespace PlanillaVentas.Infrastructure.Persistence.Configurations;

public sealed class ProjectRecordConfiguration : IEntityTypeConfiguration<ProjectRecord>
{
    public void Configure(EntityTypeBuilder<ProjectRecord> builder)
    {
        builder.ToTable("projects");
        builder.HasKey(project => project.ProjectId);

        builder.Property(project => project.ProjectId).HasColumnName("project_id");
        builder.Property(project => project.Name).HasColumnName("name").HasMaxLength(160).IsRequired();
        builder.Property(project => project.IsActive).HasColumnName("is_active").IsRequired();
        builder.Property(project => project.DuplicateRule).HasColumnName("duplicate_rule").HasMaxLength(40);
        builder.Property(project => project.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
    }
}

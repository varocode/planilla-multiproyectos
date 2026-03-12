using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PlanillaVentas.Infrastructure.Persistence.Models;

namespace PlanillaVentas.Infrastructure.Persistence.Configurations;

public sealed class SaleRecordConfiguration : IEntityTypeConfiguration<SaleRecord>
{
    public void Configure(EntityTypeBuilder<SaleRecord> builder)
    {
        builder.ToTable("sales");
        builder.HasKey(sale => sale.SaleId);

        builder.Property(sale => sale.SaleId).HasColumnName("sale_id");
        builder.Property(sale => sale.ProjectId).HasColumnName("project_id").IsRequired();
        builder.Property(sale => sale.CreatedByUserId).HasColumnName("created_by_user_id").IsRequired();
        builder.Property(sale => sale.FullName).HasColumnName("full_name").HasMaxLength(180).IsRequired();
        builder.Property(sale => sale.DocumentId).HasColumnName("document_id").HasMaxLength(64).IsRequired();
        builder.Property(sale => sale.Phone).HasColumnName("phone").HasMaxLength(32).IsRequired();
        builder.Property(sale => sale.Email).HasColumnName("email").HasMaxLength(180);
        builder.Property(sale => sale.SaleDate).HasColumnName("sale_date").IsRequired();
        builder.Property(sale => sale.State).HasColumnName("state").HasMaxLength(40).IsRequired();
        builder.Property(sale => sale.AgentNotes).HasColumnName("agent_notes").HasMaxLength(1200);
        builder.Property(sale => sale.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(sale => sale.UpdatedAtUtc).HasColumnName("updated_at_utc").IsRequired();

        builder.HasIndex(sale => new { sale.ProjectId, sale.DocumentId });
        builder.HasIndex(sale => new { sale.ProjectId, sale.DocumentId, sale.Phone });
        builder.HasIndex(sale => new { sale.ProjectId, sale.Phone, sale.FullName });
        builder.HasIndex(sale => new { sale.ProjectId, sale.SaleDate });
        builder.HasIndex(sale => new { sale.ProjectId, sale.State });
    }
}

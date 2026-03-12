using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PlanillaVentas.Infrastructure.Persistence.Models;

namespace PlanillaVentas.Infrastructure.Persistence.Configurations;

public sealed class UserRecordConfiguration : IEntityTypeConfiguration<UserRecord>
{
    public void Configure(EntityTypeBuilder<UserRecord> builder)
    {
        builder.ToTable("users");
        builder.HasKey(user => user.UserId);

        builder.Property(user => user.UserId).HasColumnName("user_id");
        builder.Property(user => user.Username).HasColumnName("username").HasMaxLength(120).IsRequired();
        builder.Property(user => user.Role).HasColumnName("role").HasMaxLength(40).IsRequired();
        builder.Property(user => user.IsActive).HasColumnName("is_active").IsRequired();
        builder.Property(user => user.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();

        builder.HasIndex(user => user.Username).IsUnique();
    }
}

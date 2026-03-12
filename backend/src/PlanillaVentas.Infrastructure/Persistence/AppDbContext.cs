using Microsoft.EntityFrameworkCore;
using PlanillaVentas.Infrastructure.Persistence.Models;

namespace PlanillaVentas.Infrastructure.Persistence;

public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<UserRecord> Users => Set<UserRecord>();
    public DbSet<ProjectRecord> Projects => Set<ProjectRecord>();
    public DbSet<UserProjectAssignmentRecord> UserProjectAssignments => Set<UserProjectAssignmentRecord>();
    public DbSet<SaleRecord> Sales => Set<SaleRecord>();
    public DbSet<AuditEventRecord> AuditEvents => Set<AuditEventRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}

namespace PlanillaVentas.Infrastructure;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    public string Provider { get; init; } = "postgresql";
    public string ConnectionString { get; init; } = string.Empty;
}

using System;

namespace PlanillaVentas.Infrastructure.Persistence.Models;

public sealed class UserRecord
{
    public Guid UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
}

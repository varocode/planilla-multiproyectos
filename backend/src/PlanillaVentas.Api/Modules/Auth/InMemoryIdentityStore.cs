using System;
using System.Collections.Generic;
using PlanillaVentas.Domain.Common.Enums;

namespace PlanillaVentas.Api.Modules.Auth;

public interface IIdentityStore
{
    AuthenticatedUser? ValidateCredentials(string username, string password);
}

public sealed class InMemoryIdentityStore : IIdentityStore
{
    private static readonly IReadOnlyDictionary<string, (Guid UserId, string Password, AppRole Role, IReadOnlyList<Guid> Projects)> Users
        = new Dictionary<string, (Guid, string, AppRole, IReadOnlyList<Guid>)>(StringComparer.OrdinalIgnoreCase)
        {
            ["admin"] = (Guid.Parse("11111111-1111-1111-1111-111111111111"), "admin123", AppRole.Admin, []),
            ["supervisor-alpha"] = (Guid.Parse("22222222-2222-2222-2222-222222222222"), "super123", AppRole.Supervisor, [Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")]),
            ["agent-alpha"] = (Guid.Parse("33333333-3333-3333-3333-333333333333"), "agent123", AppRole.Agent, [Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")]),
            ["verifier-alpha"] = (Guid.Parse("44444444-4444-4444-4444-444444444444"), "verify123", AppRole.Verifier, [Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")])
        };

    public AuthenticatedUser? ValidateCredentials(string username, string password)
    {
        if (!Users.TryGetValue(username, out var user))
        {
            return null;
        }

        if (!string.Equals(user.Password, password, StringComparison.Ordinal))
        {
            return null;
        }

        return new AuthenticatedUser(user.UserId, username, user.Role, user.Projects);
    }
}

using System;
using System.Collections.Generic;
using PlanillaVentas.Domain.Common.Enums;

namespace PlanillaVentas.Api.Shared.Contracts;

public sealed record LoginRequest(string Username, string Password);

public sealed record AuthTokenResponse(
    string AccessToken,
    Guid UserId,
    AppRole Role,
    IReadOnlyList<Guid> ProjectIds,
    DateTimeOffset ExpiresAtUtc);

using System;
using System.Collections.Generic;
using PlanillaVentas.Domain.Common.Enums;

namespace PlanillaVentas.Api.Modules.Auth;

public sealed record AuthenticatedUser(
    Guid UserId,
    string Username,
    AppRole Role,
    IReadOnlyList<Guid> ProjectIds);

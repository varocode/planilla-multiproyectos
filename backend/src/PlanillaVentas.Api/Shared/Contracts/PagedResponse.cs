using System;
using System.Collections.Generic;

namespace PlanillaVentas.Api.Shared.Contracts;

public sealed record PagedResponse<T>(
    IReadOnlyCollection<T> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public int TotalPages { get; } = PageSize <= 0 ? 0 : (int)Math.Ceiling((double)TotalCount / PageSize);
}

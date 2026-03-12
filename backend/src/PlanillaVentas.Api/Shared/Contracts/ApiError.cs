namespace PlanillaVentas.Api.Shared.Contracts;

public sealed record ApiError(string Code, string Message, string? Detail = null);

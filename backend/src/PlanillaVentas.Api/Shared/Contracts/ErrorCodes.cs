namespace PlanillaVentas.Api.Shared.Contracts;

public static class ErrorCodes
{
    public const string Forbidden = "AUTH.FORBIDDEN";
    public const string Unauthorized = "AUTH.UNAUTHORIZED";
    public const string InvalidCredentials = "AUTH.INVALID_CREDENTIALS";
    public const string InvalidState = "SALES.INVALID_STATE";
    public const string DuplicateDetected = "SALES.DUPLICATE_DETECTED";
    public const string InvalidPayload = "COMMON.INVALID_PAYLOAD";
}

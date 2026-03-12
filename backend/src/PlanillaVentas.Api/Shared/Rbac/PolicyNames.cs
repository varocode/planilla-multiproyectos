namespace PlanillaVentas.Api.Shared.Rbac;

public static class PolicyNames
{
    public const string AnyAuthenticated = "AnyAuthenticated";
    public const string CanExportSensitiveReport = "CanExportSensitiveReport";
    public const string CanViewDashboard = "CanViewDashboard";
    public const string CanViewAuditTrail = "CanViewAuditTrail";
    public const string CanCreateSale = "CanCreateSale";
    public const string CanVerifySale = "CanVerifySale";
    public const string ProjectScopeAccess = "ProjectScopeAccess";
}

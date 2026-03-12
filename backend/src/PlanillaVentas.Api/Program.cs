using PlanillaVentas.Application;
using PlanillaVentas.Api.Modules.Audit;
using PlanillaVentas.Api.Modules.Auth;
using PlanillaVentas.Api.Modules.Dashboard;
using PlanillaVentas.Api.Modules.Projects;
using PlanillaVentas.Api.Modules.Reports;
using PlanillaVentas.Api.Modules.Sales;
using PlanillaVentas.Api.Modules.Users;
using PlanillaVentas.Api.Modules.Verification;
using PlanillaVentas.Api.Shared.Rbac;
using PlanillaVentas.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

builder.Services
    .AddAuthModule(builder.Configuration)
    .AddApplicationRbac();

builder.Services.AddSingleton<IProjectCatalogService, ProjectCatalogService>();
builder.Services.AddSingleton<ISalesService, SalesService>();
builder.Services.AddSingleton<IAuditTrailService, AuditTrailService>();

builder.Services.AddEndpointsApiExplorer();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => Results.Ok(new
{
    service = "PlanillaVentas.Api",
    status = "running"
}));

app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy"
}));

app.MapAuthEndpoints();
app.MapUserEndpoints();
app.MapProjectEndpoints();
app.MapSalesEndpoints();
app.MapVerificationEndpoints();
app.MapReportEndpoints();
app.MapDashboardEndpoints();
app.MapAuditEndpoints();

app.Run();

public partial class Program;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PlanillaVentas.Api.Modules.Audit;
using PlanillaVentas.Api.Modules.Projects;
using PlanillaVentas.Api.Modules.Reports;
using PlanillaVentas.Api.Modules.Sales;
using PlanillaVentas.Api.Modules.Verification;
using PlanillaVentas.Api.Shared.Contracts;
using PlanillaVentas.Api.Shared.Rbac;
using PlanillaVentas.Domain.Common.Enums;

namespace PlanillaVentas.Api.Tests;

public sealed class AuditGateETests
{
    private static readonly Guid ProjectAlpha = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid ProjectBeta = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    [Fact]
    public async Task GetByProject_WhenRoleIsAgent_ReturnsForbiddenWithStandardContract()
    {
        await using var host = await TestApiHost.StartAsync();
        var agentId = Guid.NewGuid();

        var response = await host.SendAsync(
            HttpMethod.Get,
            $"/api/audit/{ProjectAlpha}",
            AppRole.Agent.ToString(),
            agentId,
            ProjectAlpha);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ApiError>();
        Assert.NotNull(error);
        Assert.Equal(ErrorCodes.Forbidden, error.Code);
    }

    [Fact]
    public async Task GetByProject_WhenOutOfProjectScope_ReturnsForbiddenWithStandardContract()
    {
        await using var host = await TestApiHost.StartAsync();
        var supervisorId = Guid.NewGuid();

        var response = await host.SendAsync(
            HttpMethod.Get,
            $"/api/audit/{ProjectAlpha}",
            AppRole.Supervisor.ToString(),
            supervisorId,
            ProjectBeta);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ApiError>();
        Assert.NotNull(error);
        Assert.Equal(ErrorCodes.Forbidden, error.Code);
    }

    [Fact]
    public async Task GetByProject_WhenAuthorized_ReturnsAllowlistedSnapshots()
    {
        await using var host = await TestApiHost.StartAsync();
        var agentId = Guid.NewGuid();
        var verifierId = Guid.NewGuid();
        var supervisorId = Guid.NewGuid();

        var sale = await host.CreateSaleAsync("Ada Lovelace", "DOC-900", "555-900", "ada@example.com", agentId, ProjectAlpha);

        var rejectResponse = await host.SendJsonAsync(
            HttpMethod.Put,
            $"/api/verification/{sale.SaleId}/reject",
            new RejectSaleRequest("Missing legal consent"),
            AppRole.Verifier.ToString(),
            verifierId,
            ProjectAlpha);
        Assert.Equal(HttpStatusCode.OK, rejectResponse.StatusCode);

        var exportResponse = await host.SendAsync(
            HttpMethod.Get,
            $"/api/reports/{ProjectAlpha}/export?fromDate=2026-01-01&toDate=2026-01-31",
            AppRole.Supervisor.ToString(),
            supervisorId,
            ProjectAlpha);
        Assert.Equal(HttpStatusCode.OK, exportResponse.StatusCode);

        var response = await host.SendAsync(
            HttpMethod.Get,
            $"/api/audit/{ProjectAlpha}",
            AppRole.Supervisor.ToString(),
            supervisorId,
            ProjectAlpha);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var events = await response.Content.ReadFromJsonAsync<List<AuditEventEntry>>();
        Assert.NotNull(events);
        Assert.NotEmpty(events);

        var saleCreated = events.Single(entry => entry.Action == "SALE_CREATED" && entry.EntityId == sale.SaleId);
        Assert.NotNull(saleCreated.After);
        Assert.Contains("state=PendingVerification", saleCreated.After, StringComparison.Ordinal);
        Assert.DoesNotContain("email", saleCreated.After, StringComparison.OrdinalIgnoreCase);

        var stateChanged = events.First(entry => entry.Action == "SALE_STATE_CHANGED" && entry.EntityId == sale.SaleId);
        Assert.NotNull(stateChanged.After);
        Assert.Contains("state=Rejected", stateChanged.After, StringComparison.Ordinal);
        Assert.Contains("reason=Missing legal consent", stateChanged.After, StringComparison.Ordinal);

        var exported = events.First(entry => entry.Action == "REPORT_EXPORT_GENERATED");
        Assert.NotNull(exported.After);
        Assert.Contains("format=xlsx", exported.After, StringComparison.Ordinal);
        Assert.Contains("rows=", exported.After, StringComparison.Ordinal);
        Assert.Contains("from=2026-01-01", exported.After, StringComparison.Ordinal);
        Assert.Contains("to=2026-01-31", exported.After, StringComparison.Ordinal);
    }

    private sealed class TestApiHost : IAsyncDisposable
    {
        private readonly WebApplication _app;

        private TestApiHost(WebApplication app)
        {
            _app = app;
            Client = app.GetTestClient();
        }

        public HttpClient Client { get; }

        public static async Task<TestApiHost> StartAsync()
        {
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseTestServer();

            builder.Services
                .AddAuthentication(TestAuthHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });

            builder.Services.AddApplicationRbac();
            builder.Services.AddSingleton<IProjectCatalogService, ProjectCatalogService>();
            builder.Services.AddSingleton<ISalesService, SalesService>();
            builder.Services.AddSingleton<IAuditTrailService, AuditTrailService>();

            var app = builder.Build();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapSalesEndpoints();
            app.MapVerificationEndpoints();
            app.MapReportEndpoints();
            app.MapAuditEndpoints();

            await app.StartAsync();

            return new TestApiHost(app);
        }

        public async Task<SaleResponse> CreateSaleAsync(
            string fullName,
            string documentId,
            string phone,
            string? email,
            Guid userId,
            params Guid[] projectScope)
        {
            var createResponse = await SendJsonAsync(
                HttpMethod.Post,
                "/api/sales/",
                new CreateSaleRequest(ProjectAlpha, fullName, documentId, phone, email, new DateOnly(2026, 1, 10), null),
                AppRole.Agent.ToString(),
                userId,
                projectScope);

            Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

            var sale = await createResponse.Content.ReadFromJsonAsync<SaleResponse>();
            Assert.NotNull(sale);
            return sale;
        }

        public async Task<HttpResponseMessage> SendAsync(
            HttpMethod method,
            string path,
            string role,
            Guid userId,
            params Guid[] projectScope)
        {
            using var request = new HttpRequestMessage(method, path);
            request.Headers.Add(TestAuthHandler.UserIdHeader, userId.ToString());
            request.Headers.Add(TestAuthHandler.RoleHeader, role);
            if (projectScope.Length > 0)
            {
                request.Headers.Add(TestAuthHandler.ProjectScopeHeader, string.Join(',', projectScope.Select(id => id.ToString())));
            }

            return await Client.SendAsync(request);
        }

        public async Task<HttpResponseMessage> SendJsonAsync(
            HttpMethod method,
            string path,
            object? payload,
            string role,
            Guid userId,
            params Guid[] projectScope)
        {
            using var request = new HttpRequestMessage(method, path);
            request.Headers.Add(TestAuthHandler.UserIdHeader, userId.ToString());
            request.Headers.Add(TestAuthHandler.RoleHeader, role);
            if (projectScope.Length > 0)
            {
                request.Headers.Add(TestAuthHandler.ProjectScopeHeader, string.Join(',', projectScope.Select(id => id.ToString())));
            }

            if (payload is not null)
            {
                request.Content = JsonContent.Create(payload);
            }

            return await Client.SendAsync(request);
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await _app.StopAsync();
            await _app.DisposeAsync();
        }
    }

    private sealed class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SchemeName = "TestAuth";
        public const string UserIdHeader = "X-Test-UserId";
        public const string RoleHeader = "X-Test-Role";
        public const string ProjectScopeHeader = "X-Test-Projects";

        public TestAuthHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder)
            : base(options, logger, encoder)
        {
        }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue(UserIdHeader, out var userIdValues)
                || !Guid.TryParse(userIdValues.ToString(), out var userId))
            {
                return Task.FromResult(AuthenticateResult.Fail("Missing test user id."));
            }

            if (!Request.Headers.TryGetValue(RoleHeader, out var roleValues))
            {
                return Task.FromResult(AuthenticateResult.Fail("Missing test role."));
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, userId.ToString()),
                new(ClaimTypes.Name, "test-user"),
                new(ClaimTypes.Role, roleValues.ToString())
            };

            if (Request.Headers.TryGetValue(ProjectScopeHeader, out var projectScopeValues))
            {
                foreach (var rawProjectId in projectScopeValues.ToString().Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    claims.Add(new Claim("project", rawProjectId));
                }
            }

            var identity = new ClaimsIdentity(claims, SchemeName);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, SchemeName);

            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}

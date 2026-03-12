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
using PlanillaVentas.Api.Modules.Dashboard;
using PlanillaVentas.Api.Modules.Projects;
using PlanillaVentas.Api.Modules.Sales;
using PlanillaVentas.Api.Modules.Verification;
using PlanillaVentas.Api.Shared.Contracts;
using PlanillaVentas.Api.Shared.Rbac;
using PlanillaVentas.Domain.Common.Enums;

namespace PlanillaVentas.Api.Tests;

public sealed class DashboardGateDTests
{
    private static readonly Guid ProjectAlpha = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid ProjectBeta = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    [Fact]
    public async Task Summary_WhenRoleIsAgent_ReturnsForbiddenWithStandardContract()
    {
        await using var host = await TestApiHost.StartAsync();

        var response = await host.SendAsync(
            HttpMethod.Get,
            $"/api/dashboard/{ProjectAlpha}",
            AppRole.Agent.ToString(),
            Guid.NewGuid(),
            ProjectAlpha);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ApiError>();
        Assert.NotNull(error);
        Assert.Equal(ErrorCodes.Forbidden, error.Code);
    }

    [Fact]
    public async Task Summary_WhenOutOfProjectScope_ReturnsForbiddenWithStandardContract()
    {
        await using var host = await TestApiHost.StartAsync();

        var response = await host.SendAsync(
            HttpMethod.Get,
            $"/api/dashboard/{ProjectAlpha}",
            AppRole.Supervisor.ToString(),
            Guid.NewGuid(),
            ProjectBeta);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ApiError>();
        Assert.NotNull(error);
        Assert.Equal(ErrorCodes.Forbidden, error.Code);
    }

    [Fact]
    public async Task Summary_WhenDateRangeIsInvalid_ReturnsBadRequestWithStandardContract()
    {
        await using var host = await TestApiHost.StartAsync();

        var response = await host.SendAsync(
            HttpMethod.Get,
            $"/api/dashboard/{ProjectAlpha}?fromDate=2026-02-15&toDate=2026-02-01",
            AppRole.Supervisor.ToString(),
            Guid.NewGuid(),
            ProjectAlpha);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ApiError>();
        Assert.NotNull(error);
        Assert.Equal(ErrorCodes.InvalidPayload, error.Code);
    }

    [Fact]
    public async Task Summary_WhenValidScope_ReturnsKpisWithConsistentContract()
    {
        await using var host = await TestApiHost.StartAsync();
        var agentA = Guid.NewGuid();
        var agentB = Guid.NewGuid();
        var verifier = Guid.NewGuid();
        var supervisor = Guid.NewGuid();

        var approvedSale = await host.CreateSaleAsync("Ada", "DOC-801", "555-801", AppRole.Agent.ToString(), agentA, ProjectAlpha);
        var rejectedSale = await host.CreateSaleAsync("Grace", "DOC-802", "555-802", AppRole.Agent.ToString(), agentB, ProjectAlpha);
        _ = await host.CreateSaleAsync("Linus", "DOC-803", "555-803", AppRole.Agent.ToString(), agentA, ProjectAlpha);

        var duplicateAttempt = await host.SendJsonAsync(
            HttpMethod.Post,
            "/api/sales/",
            new CreateSaleRequest(ProjectAlpha, "Ada", "DOC-801", "555-801", null, new DateOnly(2026, 1, 2), null),
            AppRole.Agent.ToString(),
            agentA,
            ProjectAlpha);
        Assert.Equal(HttpStatusCode.Conflict, duplicateAttempt.StatusCode);

        var approve = await host.SendJsonAsync(
            HttpMethod.Put,
            $"/api/verification/{approvedSale.SaleId}/approve",
            payload: null,
            AppRole.Verifier.ToString(),
            verifier,
            ProjectAlpha);
        Assert.Equal(HttpStatusCode.OK, approve.StatusCode);

        var reject = await host.SendJsonAsync(
            HttpMethod.Put,
            $"/api/verification/{rejectedSale.SaleId}/reject",
            new RejectSaleRequest("needs correction"),
            AppRole.Verifier.ToString(),
            verifier,
            ProjectAlpha);
        Assert.Equal(HttpStatusCode.OK, reject.StatusCode);

        var response = await host.SendAsync(
            HttpMethod.Get,
            $"/api/dashboard/{ProjectAlpha}?fromDate=2026-01-01&toDate=2026-01-31",
            AppRole.Supervisor.ToString(),
            supervisor,
            ProjectAlpha);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var summary = await response.Content.ReadFromJsonAsync<DashboardSummaryResponse>();
        Assert.NotNull(summary);
        Assert.Equal(ProjectAlpha, summary.ProjectId);
        Assert.Equal(3, summary.TotalSales);
        Assert.Equal(1, summary.ApprovedCount);
        Assert.Equal(1, summary.RejectedCount);
        Assert.Equal(1, summary.DuplicateBlockedCount);
        Assert.Equal(0.5m, summary.ApprovalRate);
        Assert.Equal(0.5m, summary.RejectionRate);

        Assert.Contains(summary.SalesByState, row => row.State == SaleState.PendingVerification && row.Count == 1);
        Assert.Contains(summary.SalesByState, row => row.State == SaleState.Approved && row.Count == 1);
        Assert.Contains(summary.SalesByState, row => row.State == SaleState.Rejected && row.Count == 1);

        Assert.Contains(summary.SalesByAgent, row => row.AgentUserId == agentA && row.Count == 2);
        Assert.Contains(summary.SalesByAgent, row => row.AgentUserId == agentB && row.Count == 1);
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
            app.MapDashboardEndpoints();

            await app.StartAsync();

            return new TestApiHost(app);
        }

        public async Task<SaleResponse> CreateSaleAsync(
            string fullName,
            string documentId,
            string phone,
            string role,
            Guid userId,
            params Guid[] projectScope)
        {
            var createResponse = await SendJsonAsync(
                HttpMethod.Post,
                "/api/sales/",
                new CreateSaleRequest(ProjectAlpha, fullName, documentId, phone, null, new DateOnly(2026, 1, 1), null),
                role,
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

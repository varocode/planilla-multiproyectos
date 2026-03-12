using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PlanillaVentas.Api.Modules.Audit;
using PlanillaVentas.Api.Modules.Projects;
using PlanillaVentas.Api.Modules.Sales;
using PlanillaVentas.Api.Modules.Verification;
using PlanillaVentas.Api.Shared.Contracts;
using PlanillaVentas.Api.Shared.Rbac;
using PlanillaVentas.Domain.Common.Enums;

namespace PlanillaVentas.Api.Tests;

public sealed class SalesWorkflowGateBTests
{
    private static readonly Guid ProjectAlpha = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid ProjectBeta = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    [Fact]
    public async Task Create_WhenDuplicateDetected_ReturnsConflictWithDuplicateContract()
    {
        await using var host = await TestApiHost.StartAsync();
        var agentId = Guid.NewGuid();

        var create = new CreateSaleRequest(
            ProjectAlpha,
            "Ada Lovelace",
            "DOC-100",
            "555-100",
            "ada@example.com",
            new DateOnly(2026, 1, 15),
            null);

        var firstResponse = await host.SendJsonAsync(HttpMethod.Post, "/api/sales/", create, AppRole.Agent.ToString(), agentId, ProjectAlpha);
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);

        var duplicateResponse = await host.SendJsonAsync(HttpMethod.Post, "/api/sales/", create, AppRole.Agent.ToString(), agentId, ProjectAlpha);
        Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);

        var duplicateError = await duplicateResponse.Content.ReadFromJsonAsync<ApiError>();
        Assert.NotNull(duplicateError);
        Assert.Equal(ErrorCodes.DuplicateDetected, duplicateError.Code);

        var duplicateAudit = host.Audit.GetByProject(ProjectAlpha)
            .SingleOrDefault(entry => entry.Action == "DUPLICATE_BLOCKED" && entry.EntityId == Guid.Empty);

        Assert.NotNull(duplicateAudit);
    }

    [Fact]
    public async Task Correct_WhenDuplicateDetected_ReturnsConflictWithDuplicateContract()
    {
        await using var host = await TestApiHost.StartAsync();
        var agentId = Guid.NewGuid();
        var verifierId = Guid.NewGuid();

        var existing = await host.CreateSaleAsync("Grace Hopper", "DOC-200", "555-200", AppRole.Agent.ToString(), agentId, ProjectAlpha);
        var toCorrect = await host.CreateSaleAsync("Katherine Johnson", "DOC-300", "555-300", AppRole.Agent.ToString(), agentId, ProjectAlpha);

        var rejectResponse = await host.SendJsonAsync(
            HttpMethod.Put,
            $"/api/verification/{toCorrect.SaleId}/reject",
            new RejectSaleRequest("Incorrect data"),
            AppRole.Verifier.ToString(),
            verifierId,
            ProjectAlpha);
        Assert.Equal(HttpStatusCode.OK, rejectResponse.StatusCode);

        var duplicateCorrection = new CorrectSaleRequest(
            toCorrect.FullName,
            existing.DocumentId,
            existing.Phone,
            toCorrect.Email,
            new DateOnly(2026, 2, 20),
            null);

        var correctionResponse = await host.SendJsonAsync(
            HttpMethod.Put,
            $"/api/sales/{toCorrect.SaleId}/correct",
            duplicateCorrection,
            AppRole.Agent.ToString(),
            agentId,
            ProjectAlpha);

        Assert.Equal(HttpStatusCode.Conflict, correctionResponse.StatusCode);

        var duplicateError = await correctionResponse.Content.ReadFromJsonAsync<ApiError>();
        Assert.NotNull(duplicateError);
        Assert.Equal(ErrorCodes.DuplicateDetected, duplicateError.Code);

        var duplicateAudit = host.Audit.GetByProject(ProjectAlpha)
            .SingleOrDefault(entry =>
                entry.Action == "DUPLICATE_BLOCKED"
                && entry.EntityId == toCorrect.SaleId
                && entry.Before is not null
                && entry.Before.Contains("state=Rejected", StringComparison.Ordinal)
                && entry.After is not null
                && entry.After.Contains("state=Corrected", StringComparison.Ordinal));

        Assert.NotNull(duplicateAudit);
    }

    [Fact]
    public async Task Approve_WhenTransitionIsInvalid_ReturnsInvalidStateContract()
    {
        await using var host = await TestApiHost.StartAsync();
        var agentId = Guid.NewGuid();
        var verifierId = Guid.NewGuid();

        var sale = await host.CreateSaleAsync("Barbara Liskov", "DOC-400", "555-400", AppRole.Agent.ToString(), agentId, ProjectAlpha);

        var firstApprove = await host.SendJsonAsync(HttpMethod.Put, $"/api/verification/{sale.SaleId}/approve", payload: null, AppRole.Verifier.ToString(), verifierId, ProjectAlpha);
        Assert.Equal(HttpStatusCode.OK, firstApprove.StatusCode);

        var secondApprove = await host.SendJsonAsync(HttpMethod.Put, $"/api/verification/{sale.SaleId}/approve", payload: null, AppRole.Verifier.ToString(), verifierId, ProjectAlpha);
        Assert.Equal(HttpStatusCode.BadRequest, secondApprove.StatusCode);

        var error = await secondApprove.Content.ReadFromJsonAsync<ApiError>();
        Assert.NotNull(error);
        Assert.Equal(ErrorCodes.InvalidState, error.Code);
    }

    [Fact]
    public async Task Approve_WhenUserOutOfProjectScope_ReturnsForbiddenContract()
    {
        await using var host = await TestApiHost.StartAsync();
        var agentId = Guid.NewGuid();
        var verifierId = Guid.NewGuid();

        var sale = await host.CreateSaleAsync("Donald Knuth", "DOC-500", "555-500", AppRole.Agent.ToString(), agentId, ProjectAlpha);

        var forbiddenApprove = await host.SendJsonAsync(
            HttpMethod.Put,
            $"/api/verification/{sale.SaleId}/approve",
            payload: null,
            AppRole.Verifier.ToString(),
            verifierId,
            ProjectBeta);

        Assert.Equal(HttpStatusCode.Forbidden, forbiddenApprove.StatusCode);

        var error = await forbiddenApprove.Content.ReadFromJsonAsync<ApiError>();
        Assert.NotNull(error);
        Assert.Equal(ErrorCodes.Forbidden, error.Code);
    }

    [Fact]
    public async Task Correct_WhenRejected_ResubmitsToPendingAndWritesAuditEvents()
    {
        await using var host = await TestApiHost.StartAsync();
        var agentId = Guid.NewGuid();
        var verifierId = Guid.NewGuid();

        var sale = await host.CreateSaleAsync("Edsger Dijkstra", "DOC-600", "555-600", AppRole.Agent.ToString(), agentId, ProjectAlpha);

        var rejectResponse = await host.SendJsonAsync(
            HttpMethod.Put,
            $"/api/verification/{sale.SaleId}/reject",
            new RejectSaleRequest("Missing contact validation"),
            AppRole.Verifier.ToString(),
            verifierId,
            ProjectAlpha);
        Assert.Equal(HttpStatusCode.OK, rejectResponse.StatusCode);

        var correctionResponse = await host.SendJsonAsync(
            HttpMethod.Put,
            $"/api/sales/{sale.SaleId}/correct",
            new CorrectSaleRequest("Edsger Dijkstra", "DOC-600", "555-601", "edsger@example.com", new DateOnly(2026, 3, 4), null),
            AppRole.Agent.ToString(),
            agentId,
            ProjectAlpha);
        Assert.Equal(HttpStatusCode.OK, correctionResponse.StatusCode);

        var correctedSale = await correctionResponse.Content.ReadFromJsonAsync<SaleResponse>();
        Assert.NotNull(correctedSale);
        Assert.Equal(SaleState.PendingVerification, correctedSale.State);

        var saleAudit = host.Audit.GetByProject(ProjectAlpha).Where(entry => entry.EntityId == sale.SaleId).ToArray();

        Assert.Contains(saleAudit, entry =>
            entry.Action == "SALE_UPDATED"
            && entry.Before is not null
            && entry.Before.Contains("state=Rejected", StringComparison.Ordinal)
            && entry.After is not null
            && entry.After.Contains("state=Corrected", StringComparison.Ordinal));

        Assert.Contains(saleAudit, entry =>
            entry.Action == "SALE_STATE_CHANGED"
            && entry.Before is not null
            && entry.Before.Contains("state=Corrected", StringComparison.Ordinal)
            && entry.After is not null
            && entry.After.Contains("state=PendingVerification", StringComparison.Ordinal));
    }

    private sealed class TestApiHost : IAsyncDisposable
    {
        private readonly WebApplication _app;

        private TestApiHost(WebApplication app)
        {
            _app = app;
            Client = app.GetTestClient();
            Audit = app.Services.GetRequiredService<IAuditTrailService>();
        }

        public HttpClient Client { get; }

        public IAuditTrailService Audit { get; }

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

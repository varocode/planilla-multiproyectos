using System;
using System.Diagnostics;
using System.Linq;
using PlanillaVentas.Api.Modules.Sales;
using PlanillaVentas.Api.Shared.Contracts;
using PlanillaVentas.Domain.Common.Enums;

namespace PlanillaVentas.Api.Tests;

public sealed class PerformanceGateFReadinessTests
{
    private static readonly Guid ProjectAlpha = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    [Fact]
    public void DuplicateCheck_WithSeededDataset_CompletesUnderNominalThreshold()
    {
        var salesService = BuildSeededService(10_000);

        var probe = new CreateSaleRequest(
            ProjectAlpha,
            "Probe User",
            "DOC-000500",
            "555-0500",
            null,
            new DateOnly(2026, 2, 1),
            null);

        var elapsed = Measure(() => salesService.Create(probe, Guid.NewGuid(), DuplicateRule.DocumentPhone));

        Assert.False(elapsed.Result.Success);
        Assert.Equal(ErrorCodes.DuplicateDetected, elapsed.Result.Error?.Code);
        Assert.True(elapsed.ElapsedMilliseconds < 500, $"Duplicate check exceeded threshold: {elapsed.ElapsedMilliseconds}ms");
    }

    [Fact]
    public void ReportExportProjection_WithSeededDataset_CompletesUnderNominalThreshold()
    {
        var salesService = BuildSeededService(10_000);
        var fromDate = new DateOnly(2026, 1, 1);
        var toDate = new DateOnly(2026, 12, 31);

        var elapsed = Measure(() => salesService
            .GetByProject(ProjectAlpha)
            .Where(sale => sale.SaleDate >= fromDate)
            .Where(sale => sale.SaleDate <= toDate)
            .Count());

        Assert.Equal(10_000, elapsed.Result);
        Assert.True(elapsed.ElapsedMilliseconds < 5_000, $"Export projection exceeded threshold: {elapsed.ElapsedMilliseconds}ms");
    }

    private static SalesService BuildSeededService(int rows)
    {
        var service = new SalesService();
        var actor = Guid.NewGuid();

        for (var i = 0; i < rows; i++)
        {
            var request = new CreateSaleRequest(
                ProjectAlpha,
                $"Seller {i}",
                $"DOC-{i:D6}",
                $"555-{i:D4}",
                null,
                new DateOnly(2026, 1, 1),
                null);

            var creation = service.Create(request, actor, DuplicateRule.DocumentPhone);
            Assert.True(creation.Success, $"Seed creation failed at row {i}: {creation.Error?.Code}");
        }

        return service;
    }

    private static (T Result, long ElapsedMilliseconds) Measure<T>(Func<T> operation)
    {
        var stopwatch = Stopwatch.StartNew();
        var result = operation();
        stopwatch.Stop();
        return (result, stopwatch.ElapsedMilliseconds);
    }
}

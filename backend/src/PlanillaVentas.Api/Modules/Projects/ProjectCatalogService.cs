using System;
using System.Collections.Generic;
using System.Linq;
using PlanillaVentas.Domain.Common.Enums;

namespace PlanillaVentas.Api.Modules.Projects;

public sealed record ProjectConfiguration(Guid ProjectId, string Name, bool IsActive, DuplicateRule DuplicateRule);

public interface IProjectCatalogService
{
    ProjectConfiguration GetRequired(Guid projectId);
    bool TryGet(Guid projectId, out ProjectConfiguration configuration);
    IReadOnlyCollection<ProjectConfiguration> GetByIds(IEnumerable<Guid> projectIds);
    bool IsAllowedDuplicateRule(DuplicateRule duplicateRule);
}

public sealed class ProjectCatalogService : IProjectCatalogService
{
    private static readonly IReadOnlySet<DuplicateRule> AllowedDuplicateRules = new HashSet<DuplicateRule>
    {
        DuplicateRule.Document,
        DuplicateRule.DocumentPhone,
        DuplicateRule.PhoneName
    };

    private static readonly IReadOnlyDictionary<Guid, ProjectConfiguration> Projects = new Dictionary<Guid, ProjectConfiguration>
    {
        [Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")] = new(
            Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            "Proyecto Alpha",
            true,
            DuplicateRule.DocumentPhone),
        [Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb")] = new(
            Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            "Proyecto Beta",
            true,
            DuplicateRule.Document)
    };

    public ProjectConfiguration GetRequired(Guid projectId)
    {
        if (!Projects.TryGetValue(projectId, out var config))
        {
            throw new KeyNotFoundException($"Project {projectId} was not found.");
        }

        return config;
    }

    public bool TryGet(Guid projectId, out ProjectConfiguration configuration)
    {
        return Projects.TryGetValue(projectId, out configuration!);
    }

    public IReadOnlyCollection<ProjectConfiguration> GetByIds(IEnumerable<Guid> projectIds)
    {
        var ids = projectIds.ToHashSet();
        return Projects.Values.Where(project => ids.Contains(project.ProjectId)).ToArray();
    }

    public bool IsAllowedDuplicateRule(DuplicateRule duplicateRule)
    {
        return AllowedDuplicateRules.Contains(duplicateRule);
    }
}

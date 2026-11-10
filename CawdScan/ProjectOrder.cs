namespace CSharpV.Cawd.Scan;

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

/// <summary>
/// Sets the order in which the projects of a solution are checked.
/// </summary>
internal static class ProjectOrder
{
    /// <summary>
    /// Lists the C# projects of a solution so that each project comes after all the projects it depends on.
    /// </summary>
    /// <param name="solution">The solution.</param>
    /// <returns>First the projects that depend on no other project, then those whose dependencies are all listed, step by step, each step in the order of the solution.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="solution"/> is <see langword="null"/>.</exception>
    public static List<Project> Sort(Solution solution)
    {
        ArgumentNullException.ThrowIfNull(solution);

        List<Project> RemainingList = [.. solution.Projects.Where(p => p.Language == LanguageNames.CSharp)];
        HashSet<ProjectId> ListedIdSet = [];
        List<Project> SortedList = [];

        // A solution has no circular reference, so each step lists at least one project until all of them are listed.
        List<Project> StepList = GetNextStep(RemainingList, ListedIdSet);

        while (StepList.Count > 0)
        {
            SortedList.AddRange(StepList);
            ListedIdSet.UnionWith(StepList.Select(p => p.Id));
            _ = RemainingList.RemoveAll(p => ListedIdSet.Contains(p.Id));
            StepList = GetNextStep(RemainingList, ListedIdSet);
        }

        return SortedList;
    }

    /// <summary>
    /// Gets the C# projects that a project depends on directly.
    /// </summary>
    /// <param name="project">The project.</param>
    /// <returns>The identifiers of the projects.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="project"/> is <see langword="null"/>.</exception>
    public static HashSet<ProjectId> GetDirectDependencies(Project project)
    {
        ArgumentNullException.ThrowIfNull(project);

        Solution Solution = project.Solution;
        return [.. project.ProjectReferences.Select(p => p.ProjectId).Where(p => Solution.GetProject(p) is Project Dependency && Dependency.Language == LanguageNames.CSharp)];
    }

    private static List<Project> GetNextStep(List<Project> remainingList, HashSet<ProjectId> listedIdSet)
        => [.. remainingList.Where(p => GetDirectDependencies(p).IsSubsetOf(listedIdSet))];
}

namespace CSharpV.Cawd.Scan;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using CSharpV.Cawd.Translation;
using Microsoft.CodeAnalysis;

/// <summary>
/// Checks whether a project is supported by the CAWD toolchain.
/// </summary>
internal static class ProjectChecker
{
    /// <summary>
    /// Checks a project, after the projects it depends on.
    /// </summary>
    /// <param name="project">The project.</param>
    /// <param name="sortedList">All the projects, in the order of checks.</param>
    /// <param name="compilationTable">The compilation of each project.</param>
    /// <param name="resultTable">The result of each project already checked.</param>
    /// <param name="labelTable">The label of each project.</param>
    /// <param name="heartbeat">The callback that receives the progress of the translation, as a percentage from 0 to 100.</param>
    /// <returns>The result of the check.</returns>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    public static CheckResult Check(Project project,
                                    IReadOnlyList<Project> sortedList,
                                    IReadOnlyDictionary<ProjectId, Compilation> compilationTable,
                                    IReadOnlyDictionary<ProjectId, CheckResult> resultTable,
                                    IReadOnlyDictionary<ProjectId, ProjectLabel> labelTable,
                                    Action<int> heartbeat)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(sortedList);
        ArgumentNullException.ThrowIfNull(compilationTable);
        ArgumentNullException.ThrowIfNull(resultTable);
        ArgumentNullException.ThrowIfNull(labelTable);
        ArgumentNullException.ThrowIfNull(heartbeat);

        Compilation ProjectCompilation = compilationTable[project.Id];

        if (SymbolCollector.HasTopLevelStatements(ProjectCompilation))
            return CheckResult.TopLevelStatements;

        HashSet<ProjectId> TransitiveIdSet = [.. project.Solution.GetProjectDependencyGraph().GetProjectsThatThisProjectTransitivelyDependsOn(project.Id)];
        Compilation[] CompilationList = [ProjectCompilation, .. sortedList.Where(p => TransitiveIdSet.Contains(p.Id)).Select(p => compilationTable[p.Id])];
        ISymbol[] SymbolList = [.. SymbolCollector.GetDeclaredTypes(ProjectCompilation)];

        if (Translate(CompilationList, SymbolList, heartbeat, out string ExceptionText) is not TranslationResult Result)
            return CheckResult.CreateException(ExceptionText);

        Debug.Assert(ExceptionText.Length == 0);

        if (Result.Status != TranslationStatus.Success)
            return CheckResult.CreateUnsupported(Result.UnsupportedFeatures);

        HashSet<ProjectId> DirectIdSet = ProjectOrder.GetDirectDependencies(project);

        return sortedList.FirstOrDefault(p => DirectIdSet.Contains(p.Id) && resultTable[p.Id].Status != CheckStatus.Supported) is Project UnsupportedDependency
            ? CheckResult.CreateUnsupportedDependency(labelTable[UnsupportedDependency.Id].Text)
            : CheckResult.CreateSupported(Result.UnverifiedSymbols);
    }

    // The specification requires every exception thrown by the library to be caught and reported.
    // An OutOfMemoryException is not a failure of the check: it propagates.
    private static TranslationResult? Translate(Compilation[] compilationList, ISymbol[] symbolList, Action<int> heartbeat, out string exceptionText)
    {
        exceptionText = string.Empty;

        try
        {
            Translator Translator = TranslatorFactory.Create(new TranslatorOptions() { Heartbeat = heartbeat });
            return Translator.Translate(compilationList, symbolList);
        }
        catch (Exception args) when (args is not OutOfMemoryException)
        {
            exceptionText = args.ToString();
            return null;
        }
    }
}

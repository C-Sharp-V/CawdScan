namespace CSharpV.Cawd.Scan;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;

/// <summary>
/// Scans the projects of a loaded solution.
/// </summary>
internal static class Scanner
{
    /// <summary>
    /// Compiles and checks the C# projects of a solution, then displays the results.
    /// </summary>
    /// <param name="solution">The solution.</param>
    /// <param name="rootDirectory">The directory that the displayed paths are relative to.</param>
    /// <param name="output">The writer that receives the results.</param>
    /// <param name="error">The writer that receives the compilation errors.</param>
    /// <param name="progressBar">The bar that displays the progress of the checks.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns><see cref="ExitCode.CannotCompileProject"/> if a project could not be compiled; otherwise, <see cref="ExitCode.Success"/>.</returns>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException">Cancellation is requested.</exception>
    public static async Task<ExitCode> ScanAsync(Solution solution, string rootDirectory, TextWriter output, TextWriter error, ProgressBar progressBar, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(solution);
        ArgumentNullException.ThrowIfNull(rootDirectory);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);
        ArgumentNullException.ThrowIfNull(progressBar);

        List<Project> SortedList = ProjectOrder.Sort(solution);
        Dictionary<ProjectId, ProjectLabel> LabelTable = ProjectLabel.CreateTable(SortedList, rootDirectory);
        Dictionary<ProjectId, Compilation> CompilationTable = [];
        bool HasErrors = false;

        foreach (Project Item in SortedList)
        {
            if (await CompileAsync(Item, LabelTable[Item.Id], error, cancellationToken).ConfigureAwait(false) is Compilation ItemCompilation)
                CompilationTable.Add(Item.Id, ItemCompilation);
            else
                HasErrors = true;
        }

        if (HasErrors)
            return ExitCode.CannotCompileProject;

        Dictionary<ProjectId, CheckResult> ResultTable = CheckAll(SortedList, CompilationTable, LabelTable, progressBar);

        ResultPrinter.Print(output, SortedList, ResultTable, LabelTable, rootDirectory);
        return ExitCode.Success;
    }

    // The bar is erased before the results are displayed.
    private static Dictionary<ProjectId, CheckResult> CheckAll(List<Project> sortedList,
                                                               Dictionary<ProjectId, Compilation> compilationTable,
                                                               Dictionary<ProjectId, ProjectLabel> labelTable,
                                                               ProgressBar progressBar)
    {
        Dictionary<ProjectId, CheckResult> ResultTable = [];

        for (int i = 0; i < sortedList.Count; i++)
        {
            Project Item = sortedList[i];
            Action<int> Heartbeat = progressBar.CreateHeartbeat(i, sortedList.Count);

            ResultTable.Add(Item.Id, ProjectChecker.Check(Item, sortedList, compilationTable, ResultTable, labelTable, Heartbeat));
        }

        progressBar.Clear();
        return ResultTable;
    }

    private static async Task<Compilation?> CompileAsync(Project project, ProjectLabel label, TextWriter error, CancellationToken cancellationToken)
    {
        // The workspace always provides a compilation for a C# project.
        Compilation? ProjectCompilation = await project.GetCompilationAsync(cancellationToken).ConfigureAwait(false);
        Debug.Assert(ProjectCompilation is not null);

        List<Diagnostic> ErrorList = [.. ProjectCompilation.GetDiagnostics(cancellationToken).Where(p => p.Severity == DiagnosticSeverity.Error)];

        foreach (Diagnostic Item in ErrorList)
            await error.WriteLineAsync($"{label.Text}: {Item}").ConfigureAwait(false);

        return ErrorList.Count == 0 ? ProjectCompilation : null;
    }
}

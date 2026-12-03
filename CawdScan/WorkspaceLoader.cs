namespace CSharpV.Cawd.Scan;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.MSBuild;

/// <summary>
/// Loads a project or a solution in an MSBuild workspace.
/// </summary>
internal static class WorkspaceLoader
{
    /// <summary>
    /// The name of the MSBuild property that gives a targets file imported at the end of the common targets of a project.
    /// </summary>
    public const string CustomTargetsProperty = "CustomAfterMicrosoftCommonTargets";

    /// <summary>
    /// The name of the targets file that generates the strongly typed classes of .resx files, in the directory of the application.
    /// </summary>
    public const string ResourceTargetsFileName = "GenerateResources.targets";

    /// <summary>
    /// Creates the global MSBuild properties of the workspace.
    /// </summary>
    /// <param name="isGeneratingResources"><see langword="true"/> to generate the strongly typed classes of .resx files when projects are loaded.</param>
    /// <returns>The properties.</returns>
    public static Dictionary<string, string> CreateProperties(bool isGeneratingResources)
        => isGeneratingResources
            ? new() { [CustomTargetsProperty] = Path.Combine(AppContext.BaseDirectory, ResourceTargetsFileName) }
            : [];

    /// <summary>
    /// Loads a project, with the projects it depends on, or a solution, and reports the errors.
    /// </summary>
    /// <param name="workspace">The workspace.</param>
    /// <param name="input">The project or solution file.</param>
    /// <param name="error">The writer that receives the error messages.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The loaded solution, or <see langword="null"/> if loading failed.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="workspace"/>, <paramref name="input"/> or <paramref name="error"/> is <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException">Cancellation is requested.</exception>
    public static async Task<Solution?> LoadAsync(MSBuildWorkspace workspace, InputFile input, TextWriter error, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(error);

        Solution LoadedSolution;

        try
        {
            LoadedSolution = input.IsProject
                ? (await workspace.OpenProjectAsync(input.FullPath, cancellationToken: cancellationToken).ConfigureAwait(false)).Solution
                : await workspace.OpenSolutionAsync(input.FullPath, cancellationToken: cancellationToken).ConfigureAwait(false);
        }
        catch (Exception args) when (args is not OperationCanceledException and not OutOfMemoryException)
        {
            await error.WriteLineAsync(args.Message).ConfigureAwait(false);
            return null;
        }

        List<WorkspaceDiagnostic> FailureList = [.. workspace.Diagnostics.Where(IsLoadFailure)];

        foreach (WorkspaceDiagnostic Failure in FailureList)
            await error.WriteLineAsync(Failure.Message).ConfigureAwait(false);

        return FailureList.Count == 0 ? LoadedSolution : null;
    }

    /// <summary>
    /// Checks whether a diagnostic reported by the workspace makes loading fail.
    /// </summary>
    /// <param name="diagnostic">The diagnostic.</param>
    /// <returns><see langword="true"/> if the diagnostic is a failure that doesn't concern a skipped project; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="diagnostic"/> is <see langword="null"/>.</exception>
    public static bool IsLoadFailure(WorkspaceDiagnostic diagnostic)
    {
        ArgumentNullException.ThrowIfNull(diagnostic);

        return diagnostic.Kind == WorkspaceDiagnosticKind.Failure && !IsSkippedProjectFailure(diagnostic.Message);
    }

    /// <summary>
    /// Checks whether a failure reported by the workspace concerns a project that is not a C# project, which the workspace skips.
    /// </summary>
    /// <param name="message">The message of the failure.</param>
    /// <returns><see langword="true"/> if the first path quoted in the message is a project file other than a C# project file; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="message"/> is <see langword="null"/>.</exception>
    // The workspace diagnostic has no property that gives the project, so the path is read from the message,
    // such as: Cannot open project 'Fs.fsproj' because the file extension '.fsproj' is not associated with a language.
    public static bool IsSkippedProjectFailure(string message)
    {
        ArgumentNullException.ThrowIfNull(message);

        string[] PartList = message.Split('\'');

        if (PartList.Length < 3)
            return false;

        string Extension = Path.GetExtension(PartList[1]);

        return Extension.EndsWith("proj", StringComparison.OrdinalIgnoreCase) &&
               !Extension.Equals(InputFile.ProjectExtension, StringComparison.OrdinalIgnoreCase);
    }
}

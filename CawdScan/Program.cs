namespace CSharpV.Cawd.Scan;

using System.Threading;
using System.Threading.Tasks;
using McMaster.Extensions.CommandLineUtils;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.MSBuild;

/// <content>
/// Contains the execution of the application.
/// </content>
internal partial class Program
{
    /// <summary>
    /// Executes the application after the command line has been parsed.
    /// </summary>
    /// <param name="console">The console that receives the output of the application.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The exit code: zero if no error occurred; otherwise, the code of the error.</returns>
    internal async Task<int> OnExecuteAsync(IConsole console, CancellationToken cancellationToken)
        => (int)await ExecuteAsync(console, cancellationToken).ConfigureAwait(false);

    private async Task<ExitCode> ExecuteAsync(IConsole console, CancellationToken cancellationToken)
    {
        if (!InputFile.TryCheck(InputPath, console.Error, out InputFile Input))
            return ExitCode.CannotLoadProject;

        // The workspace stays alive during the whole scan, since compilations are computed from its solution.
        using MSBuildWorkspace Workspace = MSBuildWorkspace.Create(WorkspaceLoader.CreateProperties(IsGeneratingResources));
        Solution? LoadedSolution = await WorkspaceLoader.LoadAsync(Workspace, Input, console.Error, cancellationToken).ConfigureAwait(false);

        return LoadedSolution is null
            ? ExitCode.CannotLoadProject
            : await Scanner.ScanAsync(LoadedSolution, Input.Directory, console.Out, console.Error, new ProgressBar(console), cancellationToken).ConfigureAwait(false);
    }
}

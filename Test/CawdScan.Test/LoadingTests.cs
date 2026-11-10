namespace CSharpV.Cawd.Scan.Test;

using System;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.MSBuild;
using NUnit.Framework;

[TestFixture]
internal sealed class LoadingTests
{
    [Test]
    public async Task TestMissingFile()
    {
        using TestFolder Folder = new();
        string FilePath = Folder.GetPath("Missing.csproj");

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [FilePath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.CannotLoadProject));
        Assert.That(Output.ErrorLines, Is.EqualTo([$"File '{FilePath}' does not exist."]));
        Assert.That(Output.OutText, Is.Empty);
    }

    [Test]
    public async Task TestWrongExtension()
    {
        using TestFolder Folder = new();
        string FilePath = Folder.WriteText("Project.vbproj", Sample.MinimalProject);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [FilePath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.CannotLoadProject));
        Assert.That(Output.ErrorLines, Is.EqualTo([$"File '{FilePath}' is not a .csproj, .sln or .slnx file."]));
    }

    [TestCase("A.csproj", true)]
    [TestCase("A.CSPROJ", true)]
    [TestCase("A.sln", false)]
    [TestCase("A.Slnx", false)]
    public void TestValidInput(string fileName, bool isProject)
    {
        using TestFolder Folder = new();
        string FilePath = Folder.WriteText(Path.Combine("Sub", fileName), string.Empty);
        using StringWriter Error = new(CultureInfo.InvariantCulture);

        bool IsValid = InputFile.TryCheck(FilePath, Error, out InputFile Input);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(IsValid, Is.True);
        Assert.That(Input.FullPath, Is.EqualTo(FilePath));
        Assert.That(Input.Directory, Is.EqualTo(Folder.GetPath("Sub")));
        Assert.That(Input.IsProject, Is.EqualTo(isProject));
        Assert.That(Error.ToString(), Is.Empty);
    }

    [Test]
    public async Task TestInvalidProject()
    {
        using TestFolder Folder = new();
        string FilePath = Folder.WriteText("Invalid.csproj", "<Project");

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [FilePath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.CannotLoadProject));
        Assert.That(Output.ErrorLines, Is.Not.Empty);
        Assert.That(Output.OutText, Is.Empty);
    }

    [Test]
    public async Task TestInvalidSolution()
    {
        using TestFolder Folder = new();
        string FilePath = Folder.WriteText("Invalid.slnx", "This is not a solution.");

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [FilePath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.CannotLoadProject));
        Assert.That(Output.ErrorLines, Is.Not.Empty);
        Assert.That(Output.OutText, Is.Empty);
    }

    // A cancellation is not a load failure: it propagates.
    [Test]
    public async Task TestCanceledLoad()
    {
        using TestFolder Folder = new();
        string FilePath = Folder.WriteText("Project.csproj", Sample.MinimalProject);
        using StringWriter Error = new(CultureInfo.InvariantCulture);
        Assert.That(InputFile.TryCheck(FilePath, Error, out InputFile Input), Is.True);

        using MSBuildWorkspace Workspace = MSBuildWorkspace.Create();
        using CancellationTokenSource Source = new();
        await Source.CancelAsync().ConfigureAwait(false);

        await Assert.ThatAsync(() => WorkspaceLoader.LoadAsync(Workspace, Input, Error, Source.Token), Throws.InstanceOf<OperationCanceledException>()).ConfigureAwait(false);
        Assert.That(Error.ToString(), Is.Empty);
    }

    [TestCase("Cannot open project 'C:\\S\\Fs\\Fs.fsproj' because the file extension '.fsproj' is not associated with a language.", true)]
    [TestCase("Cannot open project 'C:\\S\\Vb\\Vb.VBPROJ' because the file extension '.vbproj' is not associated with a language.", true)]
    [TestCase("Cannot open project 'C:\\S\\Fs\\Fs.fsproj'.", true)]
    [TestCase("Msbuild failed when processing the file 'C:\\S\\Cs\\Cs.csproj' with message: The project file could not be loaded.", false)]
    [TestCase("Msbuild failed when processing the file 'C:\\S\\S.slnx'.", false)]
    [TestCase("Msbuild failed when processing the file 'C:\\S\\Cs\\Cs.csproj", false)]
    [TestCase("A failure without a path.", false)]
    public void TestSkippedProjectFailure(string message, bool expected)
        => Assert.That(WorkspaceLoader.IsSkippedProjectFailure(message), Is.EqualTo(expected));

    // Only a failure that doesn't concern a skipped project makes loading fail: each operand of the condition is tested alone.
    [TestCase(WorkspaceDiagnosticKind.Failure, CSharpProjectFailure, true)]
    [TestCase(WorkspaceDiagnosticKind.Failure, FSharpProjectFailure, false)]
    [TestCase(WorkspaceDiagnosticKind.Warning, CSharpProjectFailure, false)]
    [TestCase(WorkspaceDiagnosticKind.Warning, FSharpProjectFailure, false)]
    public void TestLoadFailure(WorkspaceDiagnosticKind kind, string message, bool expected)
        => Assert.That(WorkspaceLoader.IsLoadFailure(new WorkspaceDiagnostic(kind, message)), Is.EqualTo(expected));

    // The workspace reports a failure for the F# project, and skips it.
    [Test]
    public async Task TestSolutionWithFSharpProject()
    {
        const string Solution = """<Solution><Project Path="Cs/Cs.csproj" /><Project Path="Fs/Fs.fsproj" /></Solution>""";

        using TestFolder Folder = new();
        string ProjectPath = Folder.WriteText(Path.Combine("Cs", "Cs.csproj"), Sample.MinimalProject);
        _ = Folder.WriteText(Path.Combine("Fs", "Fs.fsproj"), Sample.MinimalProject);
        string SolutionPath = Folder.WriteText("Mixed.slnx", Solution);
        Sample.Restore(ProjectPath);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [SolutionPath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.OutLines, Is.EqualTo(["Cs/Cs.csproj:", "  Supported."]));
        Assert.That(Output.ErrorText, Is.Empty);
    }

    private const string CSharpProjectFailure = "Msbuild failed when processing the file 'C:\\S\\Cs\\Cs.csproj' with message: The project file could not be loaded.";
    private const string FSharpProjectFailure = "Cannot open project 'C:\\S\\Fs\\Fs.fsproj' because the file extension '.fsproj' is not associated with a language.";
}

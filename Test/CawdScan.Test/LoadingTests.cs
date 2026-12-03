namespace CSharpV.Cawd.Scan.Test;

using System;
using System.Collections.Generic;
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

    // Without the option, the workspace doesn't generate the class of the .resx file, and the project doesn't compile.
    [Test]
    public async Task TestResourcesNotGenerated()
    {
        using TestFolder Folder = new();
        string ProjectPath = WriteResourceProject(Folder);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [ProjectPath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.CannotCompileProject));
        Assert.That(Output.ErrorLines, Has.Length.EqualTo(1));
        Assert.That(Output.ErrorLines[0], Does.StartWith($"{ResourceProjectName}: "));
        Assert.That(FindGeneratedResources(Folder), Is.Empty);
    }

    [Test]
    public async Task TestResourcesGenerated()
    {
        using TestFolder Folder = new();
        string ProjectPath = WriteResourceProject(Folder);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [ProjectPath, "--generate-resources"]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Output.OutLines[0], Is.EqualTo($"{ResourceProjectName}:"));
        Assert.That(FindGeneratedResources(Folder), Has.Length.EqualTo(1));
    }

    [Test]
    public void TestPropertiesWithoutResources()
        => Assert.That(WorkspaceLoader.CreateProperties(isGeneratingResources: false), Is.Empty);

    [Test]
    public void TestPropertiesWithResources()
    {
        string ExpectedPath = Path.Combine(AppContext.BaseDirectory, WorkspaceLoader.ResourceTargetsFileName);

        Dictionary<string, string> PropertyTable = WorkspaceLoader.CreateProperties(isGeneratingResources: true);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(PropertyTable, Is.EqualTo(new Dictionary<string, string>() { [WorkspaceLoader.CustomTargetsProperty] = ExpectedPath }));
        Assert.That(File.Exists(ExpectedPath), Is.True);
    }

    private static string WriteResourceProject(TestFolder folder)
    {
        const string Project = """
            <Project Sdk="Microsoft.NET.Sdk">
                <PropertyGroup>
                    <TargetFramework>net10.0</TargetFramework>
                </PropertyGroup>
                <ItemGroup>
                    <EmbeddedResource Update="Resources.resx">
                        <Generator>MSBuild:Compile</Generator>
                        <StronglyTypedLanguage>CSharp</StronglyTypedLanguage>
                        <StronglyTypedNamespace>Sample</StronglyTypedNamespace>
                        <StronglyTypedClassName>Resources</StronglyTypedClassName>
                        <StronglyTypedFileName>$(IntermediateOutputPath)Resources.Designer.cs</StronglyTypedFileName>
                    </EmbeddedResource>
                </ItemGroup>
            </Project>
            """;
        const string Resx = """
            <?xml version="1.0" encoding="utf-8"?>
            <root>
                <resheader name="resmimetype"><value>text/microsoft-resx</value></resheader>
                <resheader name="version"><value>2.0</value></resheader>
                <resheader name="reader"><value>System.Resources.ResXResourceReader, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value></resheader>
                <resheader name="writer"><value>System.Resources.ResXResourceWriter, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value></resheader>
                <data name="Hello" xml:space="preserve"><value>Hello</value></data>
            </root>
            """;
        const string Source = "namespace Sample; public static class Greeting { public static string Text => Resources.Hello; }";

        string ProjectPath = folder.WriteText(ResourceProjectName, Project);
        _ = folder.WriteText("Resources.resx", Resx);
        _ = folder.WriteText("Greeting.cs", Source);
        Sample.Restore(ProjectPath);

        return ProjectPath;
    }

    // The intermediate folder depends on the Platform and Configuration properties, which MSBuild also reads from environment variables.
    private static string[] FindGeneratedResources(TestFolder folder)
        => Directory.GetFiles(folder.GetPath("obj"), GeneratedResourceFileName, SearchOption.AllDirectories);

    private const string ResourceProjectName = "Resource.csproj";
    private const string GeneratedResourceFileName = "Resources.Designer.cs";
    private const string CSharpProjectFailure = "Msbuild failed when processing the file 'C:\\S\\Cs\\Cs.csproj' with message: The project file could not be loaded.";
    private const string FSharpProjectFailure = "Cannot open project 'C:\\S\\Fs\\Fs.fsproj' because the file extension '.fsproj' is not associated with a language.";
}

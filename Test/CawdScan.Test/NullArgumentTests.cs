namespace CSharpV.Cawd.Scan.Test;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using CSharpV.Cawd.Translation;
using McMaster.Extensions.CommandLineUtils;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.MSBuild;
using NUnit.Framework;

// Each method is called with null for one parameter and all the parameters after it, so that the parameter
// named by the exception shows that the arguments are checked in the order of the parameters.
[TestFixture]
internal sealed class NullArgumentTests
{
    [Test]
    public void TestInputFile()
    {
        string NullString = Sample.CreateNull<string>();
        using TextWriter NullWriter = Sample.CreateNull<TextWriter>();
        using StringWriter Writer = new(CultureInfo.InvariantCulture);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(() => InputFile.TryCheck(NullString, NullWriter, out _), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("path"));
        Assert.That(() => InputFile.TryCheck("A.csproj", NullWriter, out _), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("error"));
    }

    [Test]
    public async Task TestWorkspaceLoader()
    {
        string NullString = Sample.CreateNull<string>();
        using MSBuildWorkspace NullWorkspace = Sample.CreateNull<MSBuildWorkspace>();
        InputFile NullInput = Sample.CreateNull<InputFile>();
        using TextWriter NullWriter = Sample.CreateNull<TextWriter>();
        WorkspaceDiagnostic NullDiagnostic = Sample.CreateNull<WorkspaceDiagnostic>();
        using MSBuildWorkspace Workspace = MSBuildWorkspace.Create();

        using IDisposable Scope = Assert.EnterMultipleScope();
        await Assert.ThatAsync(() => WorkspaceLoader.LoadAsync(NullWorkspace, NullInput, NullWriter, CancellationToken.None), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("workspace")).ConfigureAwait(false);
        await Assert.ThatAsync(() => WorkspaceLoader.LoadAsync(Workspace, NullInput, NullWriter, CancellationToken.None), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("input")).ConfigureAwait(false);
        await Assert.ThatAsync(() => WorkspaceLoader.LoadAsync(Workspace, InputFile.Empty, NullWriter, CancellationToken.None), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("error")).ConfigureAwait(false);
        Assert.That(() => WorkspaceLoader.IsLoadFailure(NullDiagnostic), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("diagnostic"));
        Assert.That(() => WorkspaceLoader.IsSkippedProjectFailure(NullString), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("message"));
    }

    [Test]
    public async Task TestScanner()
    {
        Solution NullSolution = Sample.CreateNull<Solution>();
        string NullString = Sample.CreateNull<string>();
        using TextWriter NullWriter = Sample.CreateNull<TextWriter>();
        ProgressBar NullProgressBar = Sample.CreateNull<ProgressBar>();
        using AdhocSolution Builder = new();
        using StringWriter Writer = new(CultureInfo.InvariantCulture);
        Solution ValidSolution = Builder.Solution;

        using IDisposable Scope = Assert.EnterMultipleScope();
        await Assert.ThatAsync(() => Scanner.ScanAsync(NullSolution, NullString, NullWriter, NullWriter, NullProgressBar, CancellationToken.None), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("solution")).ConfigureAwait(false);
        await Assert.ThatAsync(() => Scanner.ScanAsync(ValidSolution, NullString, NullWriter, NullWriter, NullProgressBar, CancellationToken.None), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("rootDirectory")).ConfigureAwait(false);
        await Assert.ThatAsync(() => Scanner.ScanAsync(ValidSolution, AdhocSolution.RootDirectory, NullWriter, NullWriter, NullProgressBar, CancellationToken.None), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("output")).ConfigureAwait(false);
        await Assert.ThatAsync(() => Scanner.ScanAsync(ValidSolution, AdhocSolution.RootDirectory, Writer, NullWriter, NullProgressBar, CancellationToken.None), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("error")).ConfigureAwait(false);
        await Assert.ThatAsync(() => Scanner.ScanAsync(ValidSolution, AdhocSolution.RootDirectory, Writer, Writer, NullProgressBar, CancellationToken.None), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("progressBar")).ConfigureAwait(false);
    }

    [Test]
    public void TestProgressBar()
    {
        IConsole NullConsole = Sample.CreateNull<IConsole>();

        Assert.That(() => new ProgressBar(NullConsole), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("console"));
    }

    [Test]
    public async Task TestProjectChecker()
    {
        Project NullProject = Sample.CreateNull<Project>();
        IReadOnlyList<Project> NullList = Sample.CreateNull<IReadOnlyList<Project>>();
        IReadOnlyDictionary<ProjectId, Compilation> NullCompilationTable = Sample.CreateNull<IReadOnlyDictionary<ProjectId, Compilation>>();
        IReadOnlyDictionary<ProjectId, CheckResult> NullResultTable = Sample.CreateNull<IReadOnlyDictionary<ProjectId, CheckResult>>();
        IReadOnlyDictionary<ProjectId, ProjectLabel> NullLabelTable = Sample.CreateNull<IReadOnlyDictionary<ProjectId, ProjectLabel>>();
        Action<int> NullHeartbeat = Sample.CreateNull<Action<int>>();

        using AdhocSolution Builder = new();
        ProjectId Id = Builder.AddProject("A", string.Empty);
        Project ValidProject = Builder.Solution.GetProject(Id) ?? throw new InvalidOperationException("No project.");
        List<Project> SortedList = [ValidProject];
        Dictionary<ProjectId, Compilation> CompilationTable = new() { [Id] = await ValidProject.GetCompilationAsync().ConfigureAwait(false) ?? throw new InvalidOperationException("No compilation.") };
        Dictionary<ProjectId, CheckResult> ResultTable = [];
        Dictionary<ProjectId, ProjectLabel> LabelTable = [];

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(() => ProjectChecker.Check(NullProject, NullList, NullCompilationTable, NullResultTable, NullLabelTable, NullHeartbeat), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("project"));
        Assert.That(() => ProjectChecker.Check(ValidProject, NullList, NullCompilationTable, NullResultTable, NullLabelTable, NullHeartbeat), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("sortedList"));
        Assert.That(() => ProjectChecker.Check(ValidProject, SortedList, NullCompilationTable, NullResultTable, NullLabelTable, NullHeartbeat), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("compilationTable"));
        Assert.That(() => ProjectChecker.Check(ValidProject, SortedList, CompilationTable, NullResultTable, NullLabelTable, NullHeartbeat), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("resultTable"));
        Assert.That(() => ProjectChecker.Check(ValidProject, SortedList, CompilationTable, ResultTable, NullLabelTable, NullHeartbeat), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("labelTable"));
        Assert.That(() => ProjectChecker.Check(ValidProject, SortedList, CompilationTable, ResultTable, LabelTable, NullHeartbeat), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("heartbeat"));
    }

    [Test]
    public void TestResultPrinter()
    {
        using TextWriter NullWriter = Sample.CreateNull<TextWriter>();
        IReadOnlyList<Project> NullList = Sample.CreateNull<IReadOnlyList<Project>>();
        IReadOnlyDictionary<ProjectId, CheckResult> NullResultTable = Sample.CreateNull<IReadOnlyDictionary<ProjectId, CheckResult>>();
        IReadOnlyDictionary<ProjectId, ProjectLabel> NullLabelTable = Sample.CreateNull<IReadOnlyDictionary<ProjectId, ProjectLabel>>();
        string NullString = Sample.CreateNull<string>();
        using StringWriter Writer = new(CultureInfo.InvariantCulture);
        List<Project> SortedList = [];
        Dictionary<ProjectId, CheckResult> ResultTable = [];
        Dictionary<ProjectId, ProjectLabel> LabelTable = [];

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(() => ResultPrinter.Print(NullWriter, NullList, NullResultTable, NullLabelTable, NullString), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("output"));
        Assert.That(() => ResultPrinter.Print(Writer, NullList, NullResultTable, NullLabelTable, NullString), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("sortedList"));
        Assert.That(() => ResultPrinter.Print(Writer, SortedList, NullResultTable, NullLabelTable, NullString), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("resultTable"));
        Assert.That(() => ResultPrinter.Print(Writer, SortedList, ResultTable, NullLabelTable, NullString), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("labelTable"));
        Assert.That(() => ResultPrinter.Print(Writer, SortedList, ResultTable, LabelTable, NullString), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("rootDirectory"));
    }

    [Test]
    public void TestProjectLabel()
    {
        IReadOnlyList<Project> NullList = Sample.CreateNull<IReadOnlyList<Project>>();
        string NullString = Sample.CreateNull<string>();
        List<Project> ProjectList = [];

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(() => ProjectLabel.CreateTable(NullList, NullString), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("projectList"));
        Assert.That(() => ProjectLabel.CreateTable(ProjectList, NullString), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("rootDirectory"));
    }

    [Test]
    public void TestProjectOrder()
    {
        Solution NullSolution = Sample.CreateNull<Solution>();
        Project NullProject = Sample.CreateNull<Project>();

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(() => ProjectOrder.Sort(NullSolution), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("solution"));
        Assert.That(() => ProjectOrder.GetDirectDependencies(NullProject), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("project"));
    }

    [Test]
    public void TestSymbolCollector()
    {
        Compilation NullCompilation = Sample.CreateNull<Compilation>();

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(() => SymbolCollector.GetDeclaredTypes(NullCompilation), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("compilation"));
        Assert.That(() => SymbolCollector.HasTopLevelStatements(NullCompilation), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("compilation"));
    }

    [Test]
    public void TestCheckResult()
    {
        string NullString = Sample.CreateNull<string>();
        IEnumerable<Unsupported> NullFeatureList = Sample.CreateNull<IEnumerable<Unsupported>>();
        IEnumerable<UnverifiedSymbol> NullUnverifiedList = Sample.CreateNull<IEnumerable<UnverifiedSymbol>>();

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(() => CheckResult.CreateSupported(NullUnverifiedList), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("unverifiedList"));
        Assert.That(() => CheckResult.CreateUnsupported(NullFeatureList), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("featureList"));
        Assert.That(() => CheckResult.CreateUnsupportedDependency(NullString), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("dependency"));
        Assert.That(() => CheckResult.CreateException(NullString), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("exceptionText"));
    }
}

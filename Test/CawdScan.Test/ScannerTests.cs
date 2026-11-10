namespace CSharpV.Cawd.Scan.Test;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using NUnit.Framework;

[TestFixture]
internal sealed class ScannerTests
{
    private const string SupportedClass = "namespace N; public class C { }";
    private const string UnsupportedStruct = "namespace N; public struct S { public int X; }";

    [Test]
    public async Task TestSupported()
    {
        using AdhocSolution Builder = new();
        _ = Builder.AddProject("A", SupportedClass);

        ScanOutput Result = await ScanAsync(Builder).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Result.Code, Is.EqualTo(ExitCode.Success));
        Assert.That(Result.OutLines, Is.EqualTo(["A/A.csproj:", "  Supported."]));
        Assert.That(Result.ErrorLines, Is.Empty);
    }

    [Test]
    public async Task TestUnsupported()
    {
        using AdhocSolution Builder = new();
        _ = Builder.AddProject("A", UnsupportedStruct);

        ScanOutput Result = await ScanAsync(Builder).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Result.Code, Is.EqualTo(ExitCode.Success));
        Assert.That(Result.OutLines, Has.Length.EqualTo(2));
        Assert.That(Result.OutLines[0], Is.EqualTo("A/A.csproj:"));
        Assert.That(Result.OutLines[1], Does.StartWith("  Not Supported: CAWD"));
    }

    [Test]
    public async Task TestNestedTypeIsChecked()
    {
        const string Source = "namespace N; public class C { public struct S { public int X; } }";

        using AdhocSolution Builder = new();
        _ = Builder.AddProject("A", Source);

        ScanOutput Result = await ScanAsync(Builder).ConfigureAwait(false);

        Assert.That(Result.OutLines[1], Does.StartWith("  Not Supported: CAWD"));
    }

    [Test]
    public async Task TestExtensionBlockIsNotListed()
    {
        const string Source = "namespace N; public static class E { extension(string s) { public bool IsLong => s.Length > 10; } }";

        using AdhocSolution Builder = new();
        _ = Builder.AddProject("A", Source);
        Compilation? ProjectCompilation = await Builder.Solution.Projects.Single().GetCompilationAsync().ConfigureAwait(false);

        Assert.That(ProjectCompilation, Is.Not.Null);
        List<ISymbol> SymbolList = SymbolCollector.GetDeclaredTypes(ProjectCompilation);

        Assert.That(SymbolList.Select(p => p.Name), Is.EqualTo(["E"]));
    }

    [Test]
    public async Task TestTopLevelStatements()
    {
        const string Source = "return;";

        using AdhocSolution Builder = new();
        _ = Builder.AddProject("A", "A", Source, OutputKind.ConsoleApplication);

        ScanOutput Result = await ScanAsync(Builder).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Result.Code, Is.EqualTo(ExitCode.Success));
        Assert.That(Result.OutLines, Is.EqualTo(["A/A.csproj:", "  Not Supported: top-level statements."]));
    }

    // Top-level statements are in one file of the project only, the other files declare types.
    [Test]
    public async Task TestTopLevelStatementsInOneFile()
    {
        const string Source = "return;";

        using AdhocSolution Builder = new();
        ProjectId Id = Builder.AddProject("A", "A", SupportedClass, OutputKind.ConsoleApplication);
        Builder.AddDocument(Id, "Program.cs", Source);

        ScanOutput Result = await ScanAsync(Builder).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Result.Code, Is.EqualTo(ExitCode.Success));
        Assert.That(Result.OutLines, Is.EqualTo(["A/A.csproj:", "  Not Supported: top-level statements."]));
    }

    [Test]
    public async Task TestCompilationError()
    {
        const string Source = "namespace N; public class C { int }";

        using AdhocSolution Builder = new();
        _ = Builder.AddProject("A", SupportedClass);
        _ = Builder.AddProject("B", Source);

        ScanOutput Result = await ScanAsync(Builder).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Result.Code, Is.EqualTo(ExitCode.CannotCompileProject));
        Assert.That(Result.OutLines, Is.Empty);
        Assert.That(Result.ErrorLines, Is.Not.Empty);
        Assert.That(Result.ErrorLines, Has.All.StartWith("B/B.csproj: "));
    }

    [Test]
    public void TestOrderOfChecks()
    {
        using AdhocSolution Builder = new();
        ProjectId IdA = Builder.AddProject("A", SupportedClass);
        ProjectId IdB = Builder.AddProject("B", SupportedClass, IdA);
        _ = Builder.AddProject("C", SupportedClass, IdB);
        _ = Builder.AddProject("D", SupportedClass);
        _ = Builder.AddProject("E", SupportedClass, IdA);

        List<Project> SortedList = ProjectOrder.Sort(Builder.Solution);

        Assert.That(SortedList.Select(p => p.Name), Is.EqualTo(["A", "D", "B", "E", "C"]));
    }

    [Test]
    public async Task TestOrderOfDisplay()
    {
        using AdhocSolution Builder = new();
        ProjectId IdB = Builder.AddProject("B", SupportedClass);
        _ = Builder.AddProject("A", SupportedClass, IdB);

        ScanOutput Result = await ScanAsync(Builder).ConfigureAwait(false);

        Assert.That(Result.OutLines, Is.EqualTo(["B/B.csproj:", "  Supported.", "A/A.csproj:", "  Supported."]));
    }

    [Test]
    public async Task TestUnsupportedDependency()
    {
        using AdhocSolution Builder = new();
        ProjectId IdA = Builder.AddProject("A", UnsupportedStruct);
        ProjectId IdB = Builder.AddProject("B", SupportedClass, IdA);
        _ = Builder.AddProject("C", SupportedClass, IdB);

        ScanOutput Result = await ScanAsync(Builder).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Result.Code, Is.EqualTo(ExitCode.Success));
        Assert.That(Result.OutLines, Has.Length.EqualTo(6));
        Assert.That(Result.OutLines.Skip(2), Is.EqualTo(["B/B.csproj:", "  Not Supported: depends on A/A.csproj.", "C/C.csproj:", "  Not Supported: depends on B/B.csproj."]));
    }

    [Test]
    public async Task TestFirstUnsupportedDependency()
    {
        using AdhocSolution Builder = new();
        ProjectId IdA = Builder.AddProject("A", SupportedClass);
        ProjectId IdB = Builder.AddProject("B", UnsupportedStruct);
        ProjectId IdC = Builder.AddProject("C", UnsupportedStruct);
        _ = Builder.AddProject("D", SupportedClass, IdC, IdA, IdB);

        ScanOutput Result = await ScanAsync(Builder).ConfigureAwait(false);

        Assert.That(Result.OutLines[^1], Is.EqualTo("  Not Supported: depends on B/B.csproj."));
    }

    [Test]
    public async Task TestUnsupportedProjectWithUnsupportedDependency()
    {
        using AdhocSolution Builder = new();
        ProjectId IdA = Builder.AddProject("A", UnsupportedStruct);
        _ = Builder.AddProject("B", UnsupportedStruct, IdA);

        ScanOutput Result = await ScanAsync(Builder).ConfigureAwait(false);

        Assert.That(Result.OutLines[^1], Does.StartWith("  Not Supported: CAWD"));
    }

    [Test]
    public async Task TestMultipleTargetFrameworks()
    {
        using AdhocSolution Builder = new();
        ProjectId IdM8 = Builder.AddProject("M(net8.0)", "M8", SupportedClass, OutputKind.DynamicallyLinkedLibrary);
        ProjectId IdM10 = Builder.AddProject("M(net10.0)", "M10", UnsupportedStruct, OutputKind.DynamicallyLinkedLibrary);
        _ = Builder.AddProject("A", SupportedClass, IdM8);
        _ = Builder.AddProject("B", SupportedClass, IdM10);

        ScanOutput Result = await ScanAsync(Builder).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Result.OutLines, Has.Length.EqualTo(7));
        Assert.That(Result.OutLines[0], Is.EqualTo("M/M.csproj:"));
        Assert.That(Result.OutLines[1], Is.EqualTo("  (net8.0) Supported."));
        Assert.That(Result.OutLines[2], Does.StartWith("  (net10.0) Not Supported: CAWD"));
        Assert.That(Result.OutLines.Skip(3), Is.EqualTo(["A/A.csproj:", "  Supported.", "B/B.csproj:", "  Not Supported: depends on M/M.csproj (net10.0)."]));
    }

    [Test]
    public void TestProjectWithoutFile()
    {
        const string Name = "A";

        using AdhocWorkspace Workspace = new();
        Project NewProject = Workspace.AddProject(Name, LanguageNames.CSharp);

        Dictionary<ProjectId, ProjectLabel> LabelTable = ProjectLabel.CreateTable([NewProject], AdhocSolution.RootDirectory);

        Assert.That(LabelTable[NewProject.Id].Text, Is.EqualTo(Name));
    }

    [Test]
    public async Task TestException()
    {
        const string ExceptionStart = "  Exception: System.ArgumentException: ";
        const string ContinuationStart = "      ";

        // The library throws when two compilations of the list have the same assembly name and version.
        using AdhocSolution Builder = new();
        ProjectId IdA = Builder.AddProject("A", "Same", SupportedClass, OutputKind.DynamicallyLinkedLibrary);
        _ = Builder.AddProject("B", "Same", SupportedClass, OutputKind.DynamicallyLinkedLibrary, IdA);

        ScanOutput Result = await ScanAsync(Builder).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Result.Code, Is.EqualTo(ExitCode.Success));
        Assert.That(Result.OutLines, Has.Length.GreaterThan(4));
        Assert.That(Result.OutLines[..3], Is.EqualTo(["A/A.csproj:", "  Supported.", "B/B.csproj:"]));
        Assert.That(Result.OutLines[3], Does.StartWith(ExceptionStart));
        Assert.That(Result.OutLines[4..], Has.All.StartWith(ContinuationStart));
    }

    // A project whose dependency threw an exception is translated, but is not supported.
    [Test]
    public async Task TestDependencyWithException()
    {
        using AdhocSolution Builder = new();
        ProjectId IdA = Builder.AddProject("A", SupportedClass);
        ProjectId IdB = Builder.AddProject("B", SupportedClass, IdA);
        Solution CurrentSolution = Builder.Solution;
        List<Project> SortedList = ProjectOrder.Sort(CurrentSolution);
        Dictionary<ProjectId, Compilation> CompilationTable = [];

        foreach (Project Item in SortedList)
            CompilationTable.Add(Item.Id, await Item.GetCompilationAsync().ConfigureAwait(false) ?? throw new InvalidOperationException("No compilation."));

        Dictionary<ProjectId, ProjectLabel> LabelTable = ProjectLabel.CreateTable(SortedList, AdhocSolution.RootDirectory);
        Dictionary<ProjectId, CheckResult> ResultTable = new() { [IdA] = CheckResult.CreateException("Some exception.") };

        CheckResult Result = ProjectChecker.Check(CurrentSolution.GetProject(IdB) ?? throw new InvalidOperationException("No project."), SortedList, CompilationTable, ResultTable, LabelTable);

        Assert.That(Result.Text, Is.EqualTo("Not Supported: depends on A/A.csproj."));
    }

    private static async Task<ScanOutput> ScanAsync(AdhocSolution builder)
    {
        using StringWriter Output = new(CultureInfo.InvariantCulture);
        using StringWriter Error = new(CultureInfo.InvariantCulture);
        ExitCode Code = await Scanner.ScanAsync(builder.Solution, AdhocSolution.RootDirectory, Output, Error, CancellationToken.None).ConfigureAwait(false);

        return new(Code, Sample.SplitLines(Output.ToString()), Sample.SplitLines(Error.ToString()));
    }

    private sealed record ScanOutput(ExitCode Code, string[] OutLines, string[] ErrorLines);
}

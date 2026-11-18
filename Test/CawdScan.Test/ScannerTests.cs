namespace CSharpV.Cawd.Scan.Test;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CSharpV.Cawd.Translation;
using Microsoft.CodeAnalysis;
using NUnit.Framework;

[TestFixture]
internal sealed class ScannerTests
{
    private const string SupportedClass = "namespace N; public class C { }";
    private const string UnsupportedStruct = "namespace N; public struct S { public int X; }";
    private const string NotReadonly = "CAWD1014: ";
    private const string UnsupportedStatement = "CAWD4001: ";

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
        Assert.That(Result.OutLines, Has.Length.EqualTo(5));
        Assert.That(Result.OutLines[..2], Is.EqualTo(["A/A.csproj:", "  Not Supported: 1 feature."]));
        Assert.That(Result.OutLines[2], Does.StartWith($"      A/A.cs(1,28): {NotReadonly}"));
        Assert.That(Result.OutLines[3..], Is.EqualTo(["Unsupported features:", "  1 CAWD1014"]));
    }

    [Test]
    public async Task TestSeveralFeatures()
    {
        const string Source = "namespace N;\npublic struct S { public int X; }\npublic struct T { public int Y; }";

        using AdhocSolution Builder = new();
        _ = Builder.AddProject("A", Source);

        ScanOutput Result = await ScanAsync(Builder).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Result.OutLines, Has.Length.EqualTo(6));
        Assert.That(Result.OutLines[..2], Is.EqualTo(["A/A.csproj:", "  Not Supported: 2 features."]));
        Assert.That(Result.OutLines[2], Does.StartWith($"      A/A.cs(2,15): {NotReadonly}"));
        Assert.That(Result.OutLines[3], Does.StartWith($"      A/A.cs(3,15): {NotReadonly}"));
        Assert.That(Result.OutLines[4..], Is.EqualTo(["Unsupported features:", "  2 CAWD1014"]));
    }

    [Test]
    public async Task TestNestedTypeIsChecked()
    {
        const string Source = "namespace N; public class C { public struct S { public int X; } }";

        using AdhocSolution Builder = new();
        _ = Builder.AddProject("A", Source);

        ScanOutput Result = await ScanAsync(Builder).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Result.OutLines[1], Is.EqualTo("  Not Supported: 1 feature."));
        Assert.That(Result.OutLines[2], Does.StartWith($"      A/A.cs(1,45): {NotReadonly}"));
    }

    [Test]
    public async Task TestUnverifiedType()
    {
        const string Description = "Only called by a framework.";
        const string Source = $"namespace N;\n/// <unverified>{Description}</unverified>\npublic class C {{ }}";

        using AdhocSolution Builder = new();
        _ = Builder.AddProject("A", Source);

        ScanOutput Result = await ScanAsync(Builder).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Result.Code, Is.EqualTo(ExitCode.Success));
        Assert.That(Result.OutLines, Is.EqualTo(["A/A.csproj:", "  Supported, 1 excluded.", $"      A/A.cs(3,14): N.C: {Description}"]));
        Assert.That(Result.ErrorLines, Is.Empty);
    }

    [Test]
    public async Task TestSeveralUnverifiedMembers()
    {
        const string FirstDescription = "First reason.";
        const string SecondDescription = "Second reason.";
        const string Source = $"namespace N;\npublic class C\n{{\n    /// <unverified>{FirstDescription}</unverified>\n    public void F() {{ }}\n\n    /// <unverified>{SecondDescription}</unverified>\n    public void G() {{ }}\n}}";

        using AdhocSolution Builder = new();
        _ = Builder.AddProject("A", Source);

        ScanOutput Result = await ScanAsync(Builder).ConfigureAwait(false);

        Assert.That(Result.OutLines, Is.EqualTo(["A/A.csproj:", "  Supported, 2 excluded.", $"      A/A.cs(5,17): N.C.F(): {FirstDescription}", $"      A/A.cs(8,17): N.C.G(): {SecondDescription}"]));
    }

    // A project whose dependency excludes code is still supported.
    [Test]
    public async Task TestDependencyWithUnverifiedType()
    {
        const string Source = "namespace N;\n/// <unverified>Reason.</unverified>\npublic class C { }";

        using AdhocSolution Builder = new();
        ProjectId IdA = Builder.AddProject("A", Source);
        _ = Builder.AddProject("B", "namespace M; public class D { }", IdA);

        ScanOutput Result = await ScanAsync(Builder).ConfigureAwait(false);

        Assert.That(Result.OutLines[^2..], Is.EqualTo(["B/B.csproj:", "  Supported."]));
    }

    // An excluded symbol without a location in a source file is displayed without location, and without description if it has none.
    [Test]
    public void TestUnverifiedWithoutLocation()
    {
        const string FirstName = "N.C";
        const string SecondName = "N.D";
        const string Description = "Some reason.";

        using AdhocSolution Builder = new();
        ProjectId Id = Builder.AddProject("A", SupportedClass);
        List<Project> SortedList = [.. Builder.Solution.Projects];
        Dictionary<ProjectId, ProjectLabel> LabelTable = ProjectLabel.CreateTable(SortedList, AdhocSolution.RootDirectory);
        Dictionary<ProjectId, CheckResult> ResultTable = new() { [Id] = CheckResult.CreateSupported([new UnverifiedSymbol() { Name = FirstName, Description = Description }, new UnverifiedSymbol() { Name = SecondName }]) };
        using StringWriter Output = new(CultureInfo.InvariantCulture);

        ResultPrinter.Print(Output, SortedList, ResultTable, LabelTable, AdhocSolution.RootDirectory);

        Assert.That(Sample.SplitLines(Output.ToString()), Is.EqualTo(["A/A.csproj:", "  Supported, 2 excluded.", $"      {FirstName}: {Description}", $"      {SecondName}"]));
    }

    [Test]
    public void TestCreateSupportedWithoutUnverified()
        => Assert.That(CheckResult.CreateSupported([]), Is.SameAs(CheckResult.Supported));

    // A feature without a location in a source file is displayed without location.
    [Test]
    public void TestFeatureWithoutLocation()
    {
        const string Message = "CAWD1005: Some message.";

        using AdhocSolution Builder = new();
        ProjectId Id = Builder.AddProject("A", SupportedClass);
        List<Project> SortedList = [.. Builder.Solution.Projects];
        Dictionary<ProjectId, ProjectLabel> LabelTable = ProjectLabel.CreateTable(SortedList, AdhocSolution.RootDirectory);
        Dictionary<ProjectId, CheckResult> ResultTable = new() { [Id] = CheckResult.CreateUnsupported([new Unsupported() { Code = UnsupportedCode.HashCollision, Message = Message }]) };
        using StringWriter Output = new(CultureInfo.InvariantCulture);

        ResultPrinter.Print(Output, SortedList, ResultTable, LabelTable, AdhocSolution.RootDirectory);

        Assert.That(Sample.SplitLines(Output.ToString()), Is.EqualTo(["A/A.csproj:", "  Not Supported: 1 feature.", $"      {Message}", "Unsupported features:", "  1 CAWD1005"]));
    }

    // The counts are right-aligned, sorted by decreasing count, then by code.
    [Test]
    public async Task TestSummaryOrder()
    {
        const string GotoClass = "namespace N; public class C { public int G() { goto L; L: return 0; } }";
        const string TenStructs = "namespace N; public struct S0 { } public struct S1 { } public struct S2 { } public struct S3 { } public struct S4 { } public struct S5 { } public struct S6 { } public struct S7 { } public struct S8 { } public struct S9 { }";
        const string TwoStructs = "namespace N; public struct S0 { } public struct S1 { }";

        using AdhocSolution Builder = new();
        _ = Builder.AddProject("A", GotoClass);
        _ = Builder.AddProject("B", TenStructs);
        _ = Builder.AddProject("C", TwoStructs);

        ScanOutput Result = await ScanAsync(Builder).ConfigureAwait(false);

        Assert.That(Result.OutLines[^3..], Is.EqualTo(["Unsupported features:", "  12 CAWD1014", "   2 CAWD4001"]));
    }

    // When two codes have the same count, the smaller code comes first, even if it is found last.
    [Test]
    public async Task TestSummaryOrderOfEqualCounts()
    {
        const string GotoClass = "namespace N; public class C { public int G() { goto L; L: return 0; } }";
        const string TwoStructs = "namespace N; public struct S0 { } public struct S1 { }";

        using AdhocSolution Builder = new();
        _ = Builder.AddProject("A", GotoClass);
        _ = Builder.AddProject("B", TwoStructs);

        ScanOutput Result = await ScanAsync(Builder).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Result.OutLines[2], Does.StartWith($"      A/A.cs(1,48): {UnsupportedStatement}"));
        Assert.That(Result.OutLines[^3..], Is.EqualTo(["Unsupported features:", "  2 CAWD1014", "  2 CAWD4001"]));
    }

    // A feature reported for several target frameworks of a project file is counted once.
    [Test]
    public async Task TestSummaryCountsFeatureOnce()
    {
        using AdhocSolution Builder = new();
        _ = Builder.AddProject("M(net8.0)", "M8", UnsupportedStruct, OutputKind.DynamicallyLinkedLibrary);
        _ = Builder.AddProject("M(net10.0)", "M10", UnsupportedStruct, OutputKind.DynamicallyLinkedLibrary);

        ScanOutput Result = await ScanAsync(Builder).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Result.OutLines, Has.Length.EqualTo(7));
        Assert.That(Result.OutLines[1], Is.EqualTo("  (net8.0) Not Supported: 1 feature."));
        Assert.That(Result.OutLines[3], Is.EqualTo("  (net10.0) Not Supported: 1 feature."));
        Assert.That(Result.OutLines[2], Is.EqualTo(Result.OutLines[4]));
        Assert.That(Result.OutLines[5..], Is.EqualTo(["Unsupported features:", "  1 CAWD1014"]));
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
        Assert.That(Result.OutLines, Has.Length.EqualTo(9));
        Assert.That(Result.OutLines[3..], Is.EqualTo(["B/B.csproj:", "  Not Supported: depends on A/A.csproj.", "C/C.csproj:", "  Not Supported: depends on B/B.csproj.", "Unsupported features:", "  1 CAWD1014"]));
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

        Assert.That(Result.OutLines[^3], Is.EqualTo("  Not Supported: depends on B/B.csproj."));
    }

    [Test]
    public async Task TestUnsupportedProjectWithUnsupportedDependency()
    {
        using AdhocSolution Builder = new();
        ProjectId IdA = Builder.AddProject("A", UnsupportedStruct);
        _ = Builder.AddProject("B", UnsupportedStruct, IdA);

        ScanOutput Result = await ScanAsync(Builder).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Result.OutLines[3..5], Is.EqualTo(["B/B.csproj:", "  Not Supported: 1 feature."]));
        Assert.That(Result.OutLines[5], Does.StartWith($"      B/B.cs(1,28): {NotReadonly}"));
        Assert.That(Result.OutLines[6..], Is.EqualTo(["Unsupported features:", "  2 CAWD1014"]));
    }

    [Test]
    public async Task TestMultipleTargetFrameworks()
    {
        // The targets of a project file share its source files, so the file that makes net10.0 unsupported is included only in that target.
        using AdhocSolution Builder = new();
        ProjectId IdM8 = Builder.AddProject("M(net8.0)", "M8", SupportedClass, OutputKind.DynamicallyLinkedLibrary);
        ProjectId IdM10 = Builder.AddProject("M(net10.0)", "M10", SupportedClass, OutputKind.DynamicallyLinkedLibrary);
        Builder.AddDocument(IdM10, "M10.cs", UnsupportedStruct);
        _ = Builder.AddProject("A", SupportedClass, IdM8);
        _ = Builder.AddProject("B", SupportedClass, IdM10);

        ScanOutput Result = await ScanAsync(Builder).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Result.OutLines, Has.Length.EqualTo(10));
        Assert.That(Result.OutLines[..3], Is.EqualTo(["M/M.csproj:", "  (net8.0) Supported.", "  (net10.0) Not Supported: 1 feature."]));
        Assert.That(Result.OutLines[3], Does.StartWith($"      M/M10.cs(1,28): {NotReadonly}"));
        Assert.That(Result.OutLines[4..], Is.EqualTo(["A/A.csproj:", "  Supported.", "B/B.csproj:", "  Not Supported: depends on M/M.csproj (net10.0).", "Unsupported features:", "  1 CAWD1014"]));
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

        CheckResult Result = ProjectChecker.Check(CurrentSolution.GetProject(IdB) ?? throw new InvalidOperationException("No project."), SortedList, CompilationTable, ResultTable, LabelTable, static _ => { });

        Assert.That(Result.Text, Is.EqualTo("Not Supported: depends on A/A.csproj."));
    }

    // The heartbeat is passed to the library, which calls it last with 100.
    [Test]
    public async Task TestHeartbeat()
    {
        using AdhocSolution Builder = new();
        ProjectId Id = Builder.AddProject("A", SupportedClass);
        Project ValidProject = Builder.Solution.GetProject(Id) ?? throw new InvalidOperationException("No project.");
        List<Project> SortedList = [ValidProject];
        Dictionary<ProjectId, Compilation> CompilationTable = new() { [Id] = await ValidProject.GetCompilationAsync().ConfigureAwait(false) ?? throw new InvalidOperationException("No compilation.") };
        Dictionary<ProjectId, ProjectLabel> LabelTable = ProjectLabel.CreateTable(SortedList, AdhocSolution.RootDirectory);
        Dictionary<ProjectId, CheckResult> ResultTable = [];
        List<int> PercentageList = [];

        CheckResult Result = ProjectChecker.Check(ValidProject, SortedList, CompilationTable, ResultTable, LabelTable, PercentageList.Add);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Result.Status, Is.EqualTo(CheckStatus.Supported));
        Assert.That(PercentageList, Is.Not.Empty);
        Assert.That(PercentageList[^1], Is.EqualTo(100));
    }

    // The bar and the results share the console output, as in the program: the bar is erased before the results are displayed.
    [Test]
    public async Task TestProgressBarErasedBeforeResults()
    {
        using AdhocSolution Builder = new();
        _ = Builder.AddProject("A", SupportedClass);
        using TestConsole Display = new() { IsOutputRedirected = false };

        ExitCode Code = await Scanner.ScanAsync(Builder.Solution, AdhocSolution.RootDirectory, Display.Out, Display.Error, new ProgressBar(Display), CancellationToken.None).ConfigureAwait(false);
        string Erase = $"\r{new string(' ', ProgressBar.Format(100, 0, 1).Length)}\r";

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo(ExitCode.Success));
        Assert.That(Display.OutText, Does.StartWith("\r["));
        Assert.That(Display.OutText, Does.Contain($"{Erase}A/A.csproj:"));
    }

    private static async Task<ScanOutput> ScanAsync(AdhocSolution builder)
    {
        using StringWriter Output = new(CultureInfo.InvariantCulture);
        using StringWriter Error = new(CultureInfo.InvariantCulture);
        using TestConsole Display = new();
        ExitCode Code = await Scanner.ScanAsync(builder.Solution, AdhocSolution.RootDirectory, Output, Error, new ProgressBar(Display), CancellationToken.None).ConfigureAwait(false);

        return new(Code, Sample.SplitLines(Output.ToString()), Sample.SplitLines(Error.ToString()));
    }

    private sealed record ScanOutput(ExitCode Code, string[] OutLines, string[] ErrorLines);
}

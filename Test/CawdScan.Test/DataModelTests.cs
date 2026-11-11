namespace CSharpV.Cawd.Scan.Test;

using System;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NUnit.Framework;

// End-to-end tests on a copy of the DataModel solution, in which DataModel.Models is supported and DataModel is not.
// The number of unsupported features and their messages come from the library, so only the format of the lines is checked.
[TestFixture]
internal sealed partial class DataModelTests
{
    [OneTimeSetUp]
    public void CopyAndRestore()
    {
        Folder.CopyFrom(Path.Combine(Sample.TestDataDirectory, Sample.DataModelFolder));
        Sample.Restore(Folder.GetPath(Sample.DataModelSolution));
    }

    [OneTimeTearDown]
    public void Delete()
        => Folder.Dispose();

    [Test]
    public async Task TestSolution()
    {
        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [Folder.GetPath(Sample.DataModelSolution)]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Output.OutLines[..4], Is.EqualTo([
            "DataModel.Models/DataModel.Models.csproj:",
            "  (net10.0) Supported.",
            "  (netstandard2.0) Supported.",
            "DataModel/DataModel.csproj:",
        ]));

        int Index = CheckFeatures(Output.OutLines, 4, "(net10.0) ");
        Index = CheckFeatures(Output.OutLines, Index, "(netstandard2.0) ");
        Assert.That(Output.OutLines[Index], Is.EqualTo("Test/DataModel.Test/DataModel.Test.csproj:"));
        Index = CheckFeatures(Output.OutLines, Index + 1, string.Empty);
        CheckSummary(Output.OutLines, Index);
    }

    [Test]
    public async Task TestProject()
    {
        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [Folder.GetPath(Path.Combine("DataModel", "DataModel.csproj"))]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Output.OutLines[..4], Is.EqualTo(["../DataModel.Models/DataModel.Models.csproj:", "  (net10.0) Supported.", "  (netstandard2.0) Supported.", "DataModel.csproj:"]));

        int Index = CheckFeatures(Output.OutLines, 4, "(net10.0) ");
        Index = CheckFeatures(Output.OutLines, Index, "(netstandard2.0) ");
        CheckSummary(Output.OutLines, Index);
    }

    // Checks the line of a project that is not supported because of features, and the lines of these features, then returns the index of the line that follows them.
    // The caller asserts in a multiple-assertion scope, which doesn't stop at a failure: a line that doesn't match gives a count of zero, which fails too.
    private static int CheckFeatures(string[] lineList, int index, string prefix)
    {
        Match CountMatch = FeatureCountRegex().Match(lineList[index]);
        _ = int.TryParse(CountMatch.Groups[2].Value, CultureInfo.InvariantCulture, out int Count);
        int End = index + 1 + Count;

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(CountMatch.Success, Is.True, lineList[index]);
        Assert.That(CountMatch.Groups[1].Value, Is.EqualTo(prefix));
        Assert.That(Count, Is.GreaterThan(0));
        Assert.That(lineList[(index + 1)..End], Has.All.Match(@"^      ([^ ]+\(\d+,\d+\): )?CAWD\d{4}: "));
        return End;
    }

    private static void CheckSummary(string[] lineList, int index)
    {
        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(lineList[index], Is.EqualTo("Unsupported features:"));
        Assert.That(lineList[(index + 1)..], Is.Not.Empty);
        Assert.That(lineList[(index + 1)..], Has.All.Match(@"^  +\d+ CAWD\d{4}$"));
    }

    [GeneratedRegex(@"^  (\([^)]+\) )?Not Supported: (\d+) features?\.$", RegexOptions.CultureInvariant)]
    private static partial Regex FeatureCountRegex();

    private readonly TestFolder Folder = new();
}

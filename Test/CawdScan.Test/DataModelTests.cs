namespace CSharpV.Cawd.Scan.Test;

using System;
using System.IO;
using System.Threading.Tasks;
using NUnit.Framework;

// End-to-end tests on a copy of the DataModel solution, in which DataModel.Models is supported and DataModel is not.
[TestFixture]
internal sealed class DataModelTests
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
        const string NotSupported = "Not Supported: CAWD";

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [Folder.GetPath(Sample.DataModelSolution)]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Output.OutLines, Has.Length.EqualTo(8));
        Assert.That(Output.OutLines[..6], Is.EqualTo([
            "DataModel.Models/DataModel.Models.csproj:",
            "  (net10.0) Supported.",
            "  (netstandard2.0) Supported.",
            "DataModel/DataModel.csproj:",
            Output.OutLines[4],
            Output.OutLines[5],
        ]));
        Assert.That(Output.OutLines[4], Does.StartWith($"  (net10.0) {NotSupported}"));
        Assert.That(Output.OutLines[5], Does.StartWith($"  (netstandard2.0) {NotSupported}"));
        Assert.That(Output.OutLines[6], Is.EqualTo("Test/DataModel.Test/DataModel.Test.csproj:"));
        Assert.That(Output.OutLines[7], Does.StartWith($"  {NotSupported}"));
    }

    [Test]
    public async Task TestProject()
    {
        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [Folder.GetPath(Path.Combine("DataModel", "DataModel.csproj"))]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Output.OutLines, Has.Length.EqualTo(6));
        Assert.That(Output.OutLines[..3], Is.EqualTo(["../DataModel.Models/DataModel.Models.csproj:", "  (net10.0) Supported.", "  (netstandard2.0) Supported."]));
        Assert.That(Output.OutLines[3], Is.EqualTo("DataModel.csproj:"));
    }

    private readonly TestFolder Folder = new();
}

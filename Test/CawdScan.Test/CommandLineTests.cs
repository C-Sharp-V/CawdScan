namespace CSharpV.Cawd.Scan.Test;

using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using NUnit.Framework;

[TestFixture]
internal sealed class CommandLineTests
{
    [Test]
    public async Task TestHelp()
    {
#if DEBUG
        const string ExpectedName = "cawdscan-debug";
#else
        const string ExpectedName = "cawdscan";
#endif

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, ["--help"]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.OutLines, Has.Member($"Usage: {ExpectedName} [options] <path>"));
        Assert.That(Output.ErrorText, Is.Empty);
    }

    [Test]
    public async Task TestNoArgument()
    {
        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, []).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.InvalidCommandLine));
        Assert.That(Output.ErrorText, Is.Not.Empty);
    }

    [Test]
    public async Task TestExtraArgument()
    {
        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, ["A.csproj", "B.csproj"]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.InvalidCommandLine));
        Assert.That(Output.ErrorText, Is.Not.Empty);
    }

    [Test]
    public async Task TestUnknownOption()
    {
        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, ["A.csproj", "--unknown"]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.InvalidCommandLine));
        Assert.That(Output.ErrorText, Is.Not.Empty);
    }

    // NonParallelizable is required because the test accesses the global console.
    [Test]
    [NonParallelizable]
    public async Task TestMain()
    {
        const string Description = "Checks whether the C# projects of a solution, or a project and the projects it depends on, are supported by the CAWD toolchain.";

        TextWriter OriginalOut = Console.Out;
        using StringWriter Out = new(CultureInfo.InvariantCulture);
        int Code;

        try
        {
            Console.SetOut(Out);
            Code = await Program.Main(["--help"]).ConfigureAwait(false);
        }
        finally
        {
            Console.SetOut(OriginalOut);
        }

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Out.ToString(), Does.StartWith(Description));
    }

    [TestCase(ExitCode.Success, 0)]
    [TestCase(ExitCode.InvalidCommandLine, 1)]
    [TestCase(ExitCode.CannotLoadProject, 2)]
    [TestCase(ExitCode.CannotCompileProject, 3)]
    public void TestExitCodeValue(ExitCode code, int expected)
        => Assert.That((int)code, Is.EqualTo(expected));
}

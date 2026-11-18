namespace CSharpV.Cawd.Scan.Test;

using System;
using System.Collections.Generic;
using NUnit.Framework;

[TestFixture]
internal sealed class ProgressBarTests
{
    private const string QuarterLine = "[██████████░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░]  25% | project 1/2";
    private const string FullLine = "[████████████████████████████████████████] 100% | project 2/2";

    [Test]
    public void TestFormat()
    {
        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(ProgressBar.Format(0, 0, 3), Is.EqualTo("[░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░]   0% | project 1/3"));
        Assert.That(ProgressBar.Format(25, 0, 2), Is.EqualTo(QuarterLine));
        Assert.That(ProgressBar.Format(100, 1, 2), Is.EqualTo(FullLine));
    }

    [Test]
    public void TestUpdateAndClear()
    {
        using TestConsole Display = new() { IsOutputRedirected = false };
        ProgressBar Bar = new(Display);

        Action<int> FirstHeartbeat = Bar.CreateHeartbeat(0, 2);
        FirstHeartbeat(50);
        FirstHeartbeat(51);
        Bar.CreateHeartbeat(1, 2)(100);
        Bar.Clear();
        Bar.Clear();

        List<(ConsoleColor Color, string Text)> ExpectedList =
        [
            (ConsoleColor.Yellow, $"\r{QuarterLine}"),
            (ConsoleColor.Yellow, $"\r{FullLine}"),
            (TestConsole.DefaultForegroundColor, $"\r{new string(' ', FullLine.Length)}\r"),
        ];

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Bar.IsEnabled, Is.True);
        Assert.That(Display.OutWriteList, Is.EqualTo(ExpectedList));
        Assert.That(Display.ForegroundColor, Is.EqualTo(TestConsole.DefaultForegroundColor));
    }

    [Test]
    public void TestPercentageIsClamped()
    {
        using TestConsole Display = new() { IsOutputRedirected = false };
        ProgressBar Bar = new(Display);

        Bar.CreateHeartbeat(1, 2)(150);

        Assert.That(Display.OutText, Is.EqualTo($"\r{FullLine}"));
    }

    // The first update is displayed whatever its percentage, including the lowest ones.
    [TestCase(0, "[░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░]   0% | project 1/1")]
    [TestCase(1, "[░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░]   1% | project 1/1")]
    public void TestFirstUpdate(int percentage, string expectedLine)
    {
        using TestConsole Display = new() { IsOutputRedirected = false };
        ProgressBar Bar = new(Display);

        Bar.CreateHeartbeat(0, 1)(percentage);

        Assert.That(Display.OutText, Is.EqualTo($"\r{expectedLine}"));
    }

    [Test]
    public void TestRedirectedOutput()
    {
        using TestConsole Display = new();
        ProgressBar Bar = new(Display);

        Bar.CreateHeartbeat(0, 1)(50);
        Bar.Clear();

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Bar.IsEnabled, Is.False);
        Assert.That(Display.OutText, Is.Empty);
    }

    [Test]
    public void TestInvalidProject()
    {
        using TestConsole Display = new();
        ProgressBar Bar = new(Display);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(() => Bar.CreateHeartbeat(-1, 1), Throws.TypeOf<ArgumentOutOfRangeException>().With.Property(nameof(ArgumentException.ParamName)).EqualTo("projectIndex"));
        Assert.That(() => Bar.CreateHeartbeat(1, 1), Throws.TypeOf<ArgumentOutOfRangeException>().With.Property(nameof(ArgumentException.ParamName)).EqualTo("projectCount"));
    }
}

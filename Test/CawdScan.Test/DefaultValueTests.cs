namespace CSharpV.Cawd.Scan.Test;

using System;
using NUnit.Framework;

[TestFixture]
internal sealed class DefaultValueTests
{
    [Test]
    public void TestCheckResult()
    {
        CheckResult Result = new();

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Result.Status, Is.EqualTo(CheckStatus.Supported));
        Assert.That(Result.Text, Is.EqualTo(string.Empty));
        Assert.That(Result.FeatureList, Is.Empty);
        Assert.That(Result.UnverifiedList, Is.Empty);
    }

    [Test]
    public void TestCheckResultDefaultFeatureList()
    {
        CheckResult Result = new() { FeatureList = default };

        Assert.That(Result.FeatureList.IsDefault, Is.False);
    }

    [Test]
    public void TestCheckResultDefaultUnverifiedList()
    {
        CheckResult Result = new() { UnverifiedList = default };

        Assert.That(Result.UnverifiedList.IsDefault, Is.False);
    }

    [Test]
    public void TestInputFile()
    {
        InputFile Input = new();

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Input.FullPath, Is.EqualTo(string.Empty));
        Assert.That(Input.Directory, Is.EqualTo(string.Empty));
        Assert.That(Input.IsProject, Is.False);
    }

    [Test]
    public void TestInputFileEmpty()
        => Assert.That(InputFile.Empty, Is.EqualTo(new InputFile()));

    [Test]
    public void TestProjectLabel()
    {
        ProjectLabel Label = new();

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Label.FilePath, Is.EqualTo(string.Empty));
        Assert.That(Label.RelativePath, Is.EqualTo(string.Empty));
        Assert.That(Label.TargetFramework, Is.EqualTo(string.Empty));
        Assert.That(Label.Text, Is.EqualTo(string.Empty));
    }
}

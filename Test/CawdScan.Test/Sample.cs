namespace CSharpV.Cawd.Scan.Test;

using System;
using System.Diagnostics;
using System.IO;

internal static class Sample
{
    public const string DataModelFolder = "DataModel";
    public const string DataModelSolution = "DataModel.slnx";
    public const string MinimalProject = """<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>""";

    public static string TestDataDirectory => Path.Combine(AppContext.BaseDirectory, "TestData");

    public static T CreateNull<T>()
        where T : class
    {
        T[] Holder = new T[1];
        return Holder[0];
    }

    public static string[] SplitLines(string text)
    {
        if (text.Length == 0)
            return [];

        string Trimmed = text.EndsWith(Environment.NewLine, StringComparison.Ordinal) ? text[..^Environment.NewLine.Length] : text;
        return Trimmed.Split(Environment.NewLine);
    }

    // The MSBuild workspace doesn't restore packages: a project must be restored before it is loaded.
    public static void Restore(string path)
    {
        ProcessStartInfo StartInfo = new("dotnet", ["restore", path])
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };

        using Process RestoreProcess = Process.Start(StartInfo) ?? throw new InvalidOperationException("Unable to start dotnet.");
        string Output = RestoreProcess.StandardOutput.ReadToEnd();
        string Error = RestoreProcess.StandardError.ReadToEnd();
        RestoreProcess.WaitForExit();

        if (RestoreProcess.ExitCode != 0)
            throw new InvalidOperationException($"Restoring '{path}' failed:{Environment.NewLine}{Output}{Error}");
    }
}

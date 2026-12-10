namespace CSharpV.Cawd.Scan;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using CSharpV.Cawd.Translation;
using Microsoft.CodeAnalysis;

/// <summary>
/// Displays the results of a scan.
/// </summary>
internal static class ResultPrinter
{
    /// <summary>
    /// Displays the results of all projects, grouped by project file, followed by the summary of the unsupported features.
    /// </summary>
    /// <param name="output">The writer that receives the results.</param>
    /// <param name="sortedList">The projects, in the order of checks.</param>
    /// <param name="resultTable">The result of each project.</param>
    /// <param name="labelTable">The label of each project.</param>
    /// <param name="rootDirectory">The directory that the displayed paths are relative to.</param>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    public static void Print(TextWriter output,
                             IReadOnlyList<Project> sortedList,
                             IReadOnlyDictionary<ProjectId, CheckResult> resultTable,
                             IReadOnlyDictionary<ProjectId, ProjectLabel> labelTable,
                             string rootDirectory)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(sortedList);
        ArgumentNullException.ThrowIfNull(resultTable);
        ArgumentNullException.ThrowIfNull(labelTable);
        ArgumentNullException.ThrowIfNull(rootDirectory);

        // GroupBy keeps the order in which each key first appears, and the order of the elements of each group.
        foreach (IGrouping<string, Project> FileGroup in sortedList.GroupBy(p => labelTable[p.Id].FilePath, StringComparer.OrdinalIgnoreCase))
        {
            output.WriteLine($"{labelTable[FileGroup.ToList()[0].Id].RelativePath}:");

            foreach (Project Item in FileGroup)
                PrintResult(output, labelTable[Item.Id], resultTable[Item.Id], rootDirectory);
        }

        PrintSummary(output, sortedList.Select(p => resultTable[p.Id]));
    }

    private static void PrintResult(TextWriter output, ProjectLabel label, CheckResult result, string rootDirectory)
    {
        const string Indentation = "  ";
        const string ContinuationIndentation = $"{Indentation}    ";

        string Prefix = label.TargetFramework.Length > 0 ? $"({label.TargetFramework}) " : string.Empty;
        string[] LineList = result.Text.ReplaceLineEndings("\n").Split('\n');

        output.WriteLine($"{Indentation}{Prefix}{LineList[0]}");

        foreach (string Line in LineList.Skip(1))
            output.WriteLine($"{ContinuationIndentation}{Line}");

        foreach (Unsupported Feature in result.FeatureList)
            output.WriteLine($"{ContinuationIndentation}{FormatLocated(Feature.Location, Feature.Message, rootDirectory)}");

        foreach (UnverifiedSymbol Symbol in result.UnverifiedList)
            output.WriteLine($"{ContinuationIndentation}{FormatLocated(Symbol.Location, FormatUnverified(Symbol), rootDirectory)}");
    }

    private static string FormatUnverified(UnverifiedSymbol symbol)
        => symbol.Description.Length > 0 ? $"{symbol.Name}: {symbol.Description}" : symbol.Name;

    private static string FormatLocated(Location location, string text, string rootDirectory)
    {
        FileLinePositionSpan Span = location.GetLineSpan();

        if (!Span.IsValid || Span.Path.Length == 0)
            return text;

        string Path = ProjectLabel.GetDisplayPath(rootDirectory, Span.Path);
        int Line = Span.StartLinePosition.Line + 1;
        int Column = Span.StartLinePosition.Character + 1;

        return string.Create(CultureInfo.InvariantCulture, $"{Path}({Line},{Column}): {text}");
    }

    // A feature found in several checks, such as in a project and in a project that depends on it, or for several target frameworks, is counted once.
    // Two checks have different syntax trees for the same file, so locations are compared by their file path and span.
    private static void PrintSummary(TextWriter output, IEnumerable<CheckResult> resultList)
    {
        HashSet<(UnsupportedCode Code, string Message, FileLinePositionSpan Span)> FeatureSet = [.. resultList.SelectMany(p => p.FeatureList).Select(p => (p.Code, p.Message, p.Location.GetLineSpan()))];

        if (FeatureSet.Count == 0)
            return;

        List<(UnsupportedCode Code, int Count)> CountList = [.. FeatureSet.GroupBy(p => p.Code).Select(p => (p.Key, p.Count())).OrderByDescending(p => p.Item2).ThenBy(p => p.Key)];
        int Width = CountList[0].Count.ToString(CultureInfo.InvariantCulture).Length;

        output.WriteLine("Unsupported features:");

        foreach ((UnsupportedCode Code, int Count) in CountList)
            output.WriteLine($"  {Count.ToString(CultureInfo.InvariantCulture).PadLeft(Width)} {GetIdentifier(Code)}");
    }

    // Stryker disable once String : all reported codes have 4 digits, the padding follows the spec.
    private static string GetIdentifier(UnsupportedCode code)
        => $"CAWD{((int)code).ToString("D4", CultureInfo.InvariantCulture)}";
}

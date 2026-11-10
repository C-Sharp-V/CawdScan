namespace CSharpV.Cawd.Scan;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;

/// <summary>
/// Displays the results of a scan.
/// </summary>
internal static class ResultPrinter
{
    /// <summary>
    /// Displays the results of all projects, grouped by project file.
    /// </summary>
    /// <param name="output">The writer that receives the results.</param>
    /// <param name="sortedList">The projects, in the order of checks.</param>
    /// <param name="resultTable">The result of each project.</param>
    /// <param name="labelTable">The label of each project.</param>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    public static void Print(TextWriter output,
                             IReadOnlyList<Project> sortedList,
                             IReadOnlyDictionary<ProjectId, CheckResult> resultTable,
                             IReadOnlyDictionary<ProjectId, ProjectLabel> labelTable)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(sortedList);
        ArgumentNullException.ThrowIfNull(resultTable);
        ArgumentNullException.ThrowIfNull(labelTable);

        // GroupBy keeps the order in which each key first appears, and the order of the elements of each group.
        foreach (IGrouping<string, Project> FileGroup in sortedList.GroupBy(p => labelTable[p.Id].FilePath, StringComparer.OrdinalIgnoreCase))
        {
            output.WriteLine($"{labelTable[FileGroup.ToList()[0].Id].RelativePath}:");

            foreach (Project Item in FileGroup)
                PrintResult(output, labelTable[Item.Id], resultTable[Item.Id]);
        }
    }

    private static void PrintResult(TextWriter output, ProjectLabel label, CheckResult result)
    {
        const string Indentation = "  ";
        const string ContinuationIndentation = $"{Indentation}    ";

        string Prefix = label.TargetFramework.Length > 0 ? $"({label.TargetFramework}) " : string.Empty;
        string[] LineList = result.Text.ReplaceLineEndings("\n").Split('\n');

        output.WriteLine($"{Indentation}{Prefix}{LineList[0]}");

        foreach (string Line in LineList.Skip(1))
            output.WriteLine($"{ContinuationIndentation}{Line}");
    }
}

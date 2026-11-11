namespace CSharpV.Cawd.Scan;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;

/// <summary>
/// Represents how a project is displayed: the path to its file, and its target framework if the file targets several frameworks.
/// </summary>
[DebuggerDisplay("{Text,nq}")]
internal sealed partial record ProjectLabel
{
    #region Init
    /// <summary>
    /// Creates the labels of a list of projects.
    /// </summary>
    /// <param name="projectList">The projects.</param>
    /// <param name="rootDirectory">The directory that paths are relative to.</param>
    /// <returns>The label of each project.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="projectList"/> or <paramref name="rootDirectory"/> is <see langword="null"/>.</exception>
    public static Dictionary<ProjectId, ProjectLabel> CreateTable(IReadOnlyList<Project> projectList, string rootDirectory)
    {
        ArgumentNullException.ThrowIfNull(projectList);
        ArgumentNullException.ThrowIfNull(rootDirectory);

        // A project file that targets several frameworks is loaded as one project per target framework.
        Dictionary<string, int> FileCountTable = projectList.GroupBy(p => GetFilePath(p, rootDirectory), StringComparer.OrdinalIgnoreCase).ToDictionary(p => p.Key, p => p.Count(), StringComparer.OrdinalIgnoreCase);

        return projectList.ToDictionary(p => p.Id, p => Create(p, rootDirectory));
    }

    private static ProjectLabel Create(Project project, string rootDirectory)
    {
        string FilePath = GetFilePath(project, rootDirectory);
        string RelativePath = GetDisplayPath(rootDirectory, FilePath);

        ProjectLabel Result = new() { FilePath = FilePath, RelativePath = RelativePath, TargetFramework = GetTargetFramework(project.Name) };

        return Result;
    }

    /// <summary>
    /// Gets the path to a file as it is displayed: relative to the root directory, with <c>/</c> as directory separator.
    /// </summary>
    /// <param name="rootDirectory">The directory that paths are relative to.</param>
    /// <param name="path">The full path to the file.</param>
    /// <returns>The displayed path.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="rootDirectory"/> or <paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="rootDirectory"/> or <paramref name="path"/> is empty.</exception>
    public static string GetDisplayPath(string rootDirectory, string path)
        => Path.GetRelativePath(rootDirectory, path).Replace(Path.DirectorySeparatorChar, '/');

    // A project loaded by MSBuild always has a file. Another project is shown by its name.
    private static string GetFilePath(Project project, string rootDirectory)
        => project.FilePath ?? Path.Combine(rootDirectory, project.Name);

    // The workspace names a project that targets several frameworks after its file, followed by the target framework in parentheses, such as Models(net10.0).
    // A name without this suffix doesn't match, and its group value is an empty string.
    private static string GetTargetFramework(string projectName)
        => TargetFrameworkRegex().Match(projectName).Groups[1].Value;

    [GeneratedRegex(@"\(([^()]*)\)$", RegexOptions.CultureInvariant)]
    private static partial Regex TargetFrameworkRegex();
    #endregion

    #region Properties
    /// <summary>
    /// Gets the full path to the project file.
    /// </summary>
    public string FilePath { get; init; } = string.Empty;

    /// <summary>
    /// Gets the path to the project file relative to the root directory, with <c>/</c> as directory separator.
    /// </summary>
    public string RelativePath { get; init; } = string.Empty;

    /// <summary>
    /// Gets the target framework of the project, or an empty string if its file targets only one framework.
    /// </summary>
    public string TargetFramework { get; init; } = string.Empty;

    /// <summary>
    /// Gets the text that designates the project in a message: its relative path, followed by its target framework in parentheses if any.
    /// </summary>
    public string Text => TargetFramework.Length > 0 ? $"{RelativePath} ({TargetFramework})" : RelativePath;
    #endregion
}

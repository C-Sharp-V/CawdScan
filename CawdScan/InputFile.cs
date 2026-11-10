namespace CSharpV.Cawd.Scan;

using System;
using System.Diagnostics;
using System.IO;

/// <summary>
/// Represents the project or solution file given on the command line.
/// </summary>
[DebuggerDisplay("{FullPath,nq}")]
internal sealed record InputFile
{
    /// <summary>
    /// The extension of C# project files.
    /// </summary>
    public const string ProjectExtension = ".csproj";

    #region Init
    /// <summary>
    /// Gets the empty instance.
    /// </summary>
    public static InputFile Empty { get; } = new();

    /// <summary>
    /// Checks that a path is the path of an existing project or solution file, and reports an error otherwise.
    /// </summary>
    /// <param name="path">The path given on the command line.</param>
    /// <param name="error">The writer that receives the error message.</param>
    /// <param name="input">The input file if the path is valid; otherwise, <see cref="Empty"/>.</param>
    /// <returns><see langword="true"/> if the path is the path of an existing project or solution file; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> or <paramref name="error"/> is <see langword="null"/>.</exception>
    public static bool TryCheck(string path, TextWriter error, out InputFile input)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(error);

        input = Empty;

        if (!File.Exists(path))
        {
            error.WriteLine($"File '{path}' does not exist.");
            return false;
        }

        string Extension = Path.GetExtension(path);
        bool IsProjectFile = Extension.Equals(ProjectExtension, StringComparison.OrdinalIgnoreCase);

        if (!IsProjectFile &&
            !Extension.Equals(".sln", StringComparison.OrdinalIgnoreCase) &&
            !Extension.Equals(".slnx", StringComparison.OrdinalIgnoreCase))
        {
            error.WriteLine($"File '{path}' is not a .csproj, .sln or .slnx file.");
            return false;
        }

        string FullPath = Path.GetFullPath(path);

        // The base path of GetFullPath is a directory, so ".." gives the directory that contains the file.
        input = new() { FullPath = FullPath, Directory = Path.GetFullPath("..", FullPath), IsProject = IsProjectFile };
        return true;
    }
    #endregion

    #region Properties
    /// <summary>
    /// Gets the full path to the file.
    /// </summary>
    public string FullPath { get; init; } = string.Empty;

    /// <summary>
    /// Gets the full path to the directory that contains the file.
    /// </summary>
    public string Directory { get; init; } = string.Empty;

    /// <summary>
    /// Gets a value indicating whether the file is a project file rather than a solution file. The default is <see langword="false"/>.
    /// </summary>
    public bool IsProject { get; init; }
    #endregion
}

namespace CSharpV.Cawd.Scan;

using System;
using System.Diagnostics;

/// <summary>
/// Represents the result of the check of a project.
/// </summary>
[DebuggerDisplay("{Text,nq}")]
internal sealed record CheckResult
{
    #region Init
    /// <summary>
    /// Gets the result of a supported project.
    /// </summary>
    public static CheckResult Supported { get; } = new() { Text = "Supported." };

    /// <summary>
    /// Gets the result of a project with top-level statements.
    /// </summary>
    public static CheckResult TopLevelStatements { get; } = new() { Status = CheckStatus.TopLevelStatements, Text = "Not Supported: top-level statements." };

    /// <summary>
    /// Creates the result of a project with a feature that the library doesn't support.
    /// </summary>
    /// <param name="message">The message of the library.</param>
    /// <returns>The result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="message"/> is <see langword="null"/>.</exception>
    public static CheckResult CreateUnsupported(string message)
    {
        ArgumentNullException.ThrowIfNull(message);

        return new() { Status = CheckStatus.Unsupported, Text = $"Not Supported: {message}" };
    }

    /// <summary>
    /// Creates the result of a project that depends on a project that is not supported.
    /// </summary>
    /// <param name="dependency">The text that designates the dependency.</param>
    /// <returns>The result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="dependency"/> is <see langword="null"/>.</exception>
    public static CheckResult CreateUnsupportedDependency(string dependency)
    {
        ArgumentNullException.ThrowIfNull(dependency);

        return new() { Status = CheckStatus.UnsupportedDependency, Text = $"Not Supported: depends on {dependency}." };
    }

    /// <summary>
    /// Creates the result of a check during which the library threw an exception.
    /// </summary>
    /// <param name="exceptionText">The text of the exception, with its stack trace.</param>
    /// <returns>The result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="exceptionText"/> is <see langword="null"/>.</exception>
    public static CheckResult CreateException(string exceptionText)
    {
        ArgumentNullException.ThrowIfNull(exceptionText);

        return new() { Status = CheckStatus.Exception, Text = $"Exception: {exceptionText}" };
    }
    #endregion

    #region Properties
    /// <summary>
    /// Gets the status of the check. The default is <see cref="CheckStatus.Supported"/>.
    /// </summary>
    public CheckStatus Status { get; init; }

    /// <summary>
    /// Gets the text that displays the result, which spans several lines for an exception.
    /// </summary>
    public string Text { get; init; } = string.Empty;
    #endregion
}

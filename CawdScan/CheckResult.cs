namespace CSharpV.Cawd.Scan;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using CSharpV.Cawd.Translation;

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
    /// Creates the result of a supported project, with the types and members excluded from the verification.
    /// </summary>
    /// <param name="unverifiedList">The types and members with an <c>&lt;unverified&gt;</c> tag returned by the library, in the order it returns them.</param>
    /// <returns><see cref="Supported"/> if <paramref name="unverifiedList"/> is empty; otherwise, the result that lists them.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="unverifiedList"/> is <see langword="null"/>.</exception>
    public static CheckResult CreateSupported(IEnumerable<UnverifiedSymbol> unverifiedList)
    {
        ArgumentNullException.ThrowIfNull(unverifiedList);

        ImmutableArray<UnverifiedSymbol> UnverifiedList = [.. unverifiedList];

        return UnverifiedList.IsEmpty
            ? Supported
            : new() { Text = $"Supported, {UnverifiedList.Length} excluded.", UnverifiedList = UnverifiedList };
    }

    /// <summary>
    /// Gets the result of a project with top-level statements.
    /// </summary>
    public static CheckResult TopLevelStatements { get; } = new() { Status = CheckStatus.TopLevelStatements, Text = "Not Supported: top-level statements." };

    /// <summary>
    /// Creates the result of a project with features that the library doesn't support.
    /// </summary>
    /// <param name="featureList">The unsupported features returned by the library, in the order it returns them.</param>
    /// <returns>The result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="featureList"/> is <see langword="null"/>.</exception>
    public static CheckResult CreateUnsupported(IEnumerable<Unsupported> featureList)
    {
        ArgumentNullException.ThrowIfNull(featureList);

        ImmutableArray<Unsupported> FeatureList = [.. featureList];
        string Noun = FeatureList.Length == 1 ? "feature" : "features";

        return new() { Status = CheckStatus.Unsupported, Text = $"Not Supported: {FeatureList.Length} {Noun}.", FeatureList = FeatureList };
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
    /// Gets the text that displays the result, which spans several lines for an exception. Unsupported features, or excluded types and members, are displayed after it.
    /// </summary>
    public string Text { get; init; } = string.Empty;

    /// <summary>
    /// Gets the unsupported features returned by the library, if <see cref="Status"/> is <see cref="CheckStatus.Unsupported"/>. The default is empty.
    /// </summary>
    public ImmutableArray<Unsupported> FeatureList { get; init => field = value.IsDefault ? [] : value; } = [];

    /// <summary>
    /// Gets the types and members excluded from the verification returned by the library, if <see cref="Status"/> is <see cref="CheckStatus.Supported"/>. The default is empty.
    /// </summary>
    public ImmutableArray<UnverifiedSymbol> UnverifiedList { get; init => field = value.IsDefault ? [] : value; } = [];
    #endregion
}

namespace CSharpV.Cawd.Scan;

using System;
using System.Globalization;
using McMaster.Extensions.CommandLineUtils;

/// <summary>
/// Displays the progress of the checks on a single console line, rewritten at each update and erased at the end.
/// </summary>
/// <param name="console">The console that displays the bar.</param>
internal sealed class ProgressBar(IConsole console)
{
    private const int BarWidth = 40;
    private const int FinalPercentage = 100;
    private const char FilledChar = '█';
    private const char EmptyChar = '░';

    private readonly IConsole OutputConsole = console ?? throw new ArgumentNullException(nameof(console));
    private int LastPercentage = -1;
    private int LineLength;

    #region Properties
    /// <summary>
    /// Gets a value indicating whether the bar is displayed. It is not when the output is redirected, so that it doesn't mix with the results.
    /// </summary>
    public bool IsEnabled => !OutputConsole.IsOutputRedirected;
    #endregion

    /// <summary>
    /// Creates the callback that receives the progress of the translation of a project, as a percentage from 0 to 100.
    /// </summary>
    /// <param name="projectIndex">The index of the project in the order of checks.</param>
    /// <param name="projectCount">The number of projects to check.</param>
    /// <returns>The callback, which updates the bar with the progress over all the projects.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="projectIndex"/> is negative, or <paramref name="projectCount"/> is not greater than <paramref name="projectIndex"/>.</exception>
    public Action<int> CreateHeartbeat(int projectIndex, int projectCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(projectIndex);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(projectCount, projectIndex);

        return percentage => Update(((projectIndex * FinalPercentage) + Math.Clamp(percentage, 0, FinalPercentage)) / projectCount, projectIndex, projectCount);
    }

    /// <summary>
    /// Erases the bar, if it is displayed.
    /// </summary>
    public void Clear()
    {
        if (LineLength == 0)
            return;

        OutputConsole.Out.Write($"\r{new string(' ', LineLength)}\r");
        LineLength = 0;
    }

    /// <summary>
    /// Formats the line of the bar.
    /// </summary>
    /// <param name="percentage">The progress over all the projects, as a percentage from 0 to 100.</param>
    /// <param name="projectIndex">The index of the project being checked.</param>
    /// <param name="projectCount">The number of projects to check.</param>
    /// <returns>The text of the line.</returns>
    internal static string Format(int percentage, int projectIndex, int projectCount)
    {
        int FilledWidth = percentage * BarWidth / FinalPercentage;
        string Bar = $"{new string(FilledChar, FilledWidth)}{new string(EmptyChar, BarWidth - FilledWidth)}";

        return string.Create(CultureInfo.InvariantCulture, $"[{Bar}] {percentage,3}% | project {projectIndex + 1}/{projectCount}");
    }

    private void Update(int percentage, int projectIndex, int projectCount)
    {
        if (!IsEnabled || percentage == LastPercentage)
            return;

        string Line = Format(percentage, projectIndex, projectCount);

        // The line only grows, since the percentage never decreases, so it always covers the previous one.
        OutputConsole.ForegroundColor = ConsoleColor.Yellow;
        OutputConsole.Out.Write($"\r{Line}");
        OutputConsole.ResetColor();

        LastPercentage = percentage;
        LineLength = Math.Max(LineLength, Line.Length);
    }
}

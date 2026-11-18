namespace CSharpV.Cawd.Scan.Test;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using McMaster.Extensions.CommandLineUtils;

internal sealed class TestConsole : IConsole, IDisposable
{
    #region Init
    public TestConsole()
    {
        OutWriter = new(() => ForegroundColor);
    }
    #endregion

    #region Properties
    public TextWriter Out => OutWriter;

    public TextWriter Error => ErrorWriter;

    public TextReader In => TextReader.Null;

    public bool IsInputRedirected => true;

    public bool IsOutputRedirected { get; init; } = true;

    public bool IsErrorRedirected => true;

    public ConsoleColor ForegroundColor { get; set; } = DefaultForegroundColor;

    public ConsoleColor BackgroundColor { get; set; } = DefaultBackgroundColor;

    public string OutText => OutWriter.ToString();

    public List<(ConsoleColor Color, string Text)> OutWriteList => OutWriter.WriteList;

    public string ErrorText => ErrorWriter.ToString();

    public string[] OutLines => Sample.SplitLines(OutText);

    public string[] ErrorLines => Sample.SplitLines(ErrorText);
    #endregion

    public event ConsoleCancelEventHandler? CancelKeyPress
    {
        add
        {
        }
        remove
        {
        }
    }

    public void ResetColor()
    {
        ForegroundColor = DefaultForegroundColor;
        BackgroundColor = DefaultBackgroundColor;
    }

    public void Dispose()
    {
        OutWriter.Dispose();
        ErrorWriter.Dispose();
    }

    public const ConsoleColor DefaultForegroundColor = ConsoleColor.Gray;
    public const ConsoleColor DefaultBackgroundColor = ConsoleColor.Black;

    private readonly ColorRecordingWriter OutWriter;
    private readonly StringWriter ErrorWriter = new(CultureInfo.InvariantCulture);
}

namespace CSharpV.Cawd.Scan.Test;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

// Records the color of the console at each write of a string, as a terminal would display it.
internal sealed class ColorRecordingWriter(Func<ConsoleColor> getColor) : StringWriter(CultureInfo.InvariantCulture)
{
    #region Properties
    public List<(ConsoleColor Color, string Text)> WriteList { get; } = [];
    #endregion

    public override void Write(string? value)
    {
        WriteList.Add((getColor(), value ?? string.Empty));
        base.Write(value);
    }
}

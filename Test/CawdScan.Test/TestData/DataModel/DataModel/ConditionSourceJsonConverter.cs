namespace CSharpV.Models;

using System;
using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>
/// Converts a <see cref="ConditionSource"/> value to or from the name of the value in JSON, and reads <see langword="null"/> as <see cref="ConditionSource.Manual"/>.
/// </summary>
internal sealed class ConditionSourceJsonConverter : JsonConverter<ConditionSource>
{
    #region Init
    private static readonly JsonConverter<ConditionSource> StringEnumConverter = CreateStringEnumConverter();
    #endregion

    /// <inheritdoc/>
    /// <exception cref="ArgumentNullException"><paramref name="typeToConvert"/> or <paramref name="options"/> is <see langword="null"/>.</exception>
    /// <exception cref="JsonException">The JSON value is not the name or the number of a value of <see cref="ConditionSource"/>.</exception>
    public override ConditionSource Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(typeToConvert);
        ArgumentNullException.ThrowIfNull(options);

        // The serializer passes null to converters of value types, and the standard converter rejects it.
        return reader.TokenType == JsonTokenType.Null
            ? ConditionSource.Manual
            : StringEnumConverter.Read(ref reader, typeToConvert, options);
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, ConditionSource value, JsonSerializerOptions options)
        => StringEnumConverter.Write(writer, value, options);

    // ! The factory always returns a converter of the type it converts.
    private static JsonConverter<ConditionSource> CreateStringEnumConverter()
        => (new JsonStringEnumConverter<ConditionSource>().CreateConverter(typeof(ConditionSource), new JsonSerializerOptions()) as JsonConverter<ConditionSource>)!;
}

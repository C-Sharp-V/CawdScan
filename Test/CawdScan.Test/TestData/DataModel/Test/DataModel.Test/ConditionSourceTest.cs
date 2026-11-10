namespace CSharpV.Models.Test;

using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using NUnit.Framework;

[TestFixture]
internal class ConditionSourceTest
{
    [TestCase(ConditionSource.Manual, 0)]
    [TestCase(ConditionSource.Declared, 1)]
    [TestCase(ConditionSource.Inferred, 2)]
    public void TestNumber(ConditionSource value, int expected)
        => Assert.That((int)value, Is.EqualTo(expected));

    [Test]
    public void TestConverterReadNullArguments()
    {
        Type NullType = Sample.CreateNull<Type>();
        JsonSerializerOptions NullOptions = Sample.CreateNull<JsonSerializerOptions>();

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(() => ReadNull(NullType, JsonSerializerOptions.Default), Throws.ArgumentNullException.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("typeToConvert"));
        Assert.That(() => ReadNull(typeof(ConditionSource), NullOptions), Throws.ArgumentNullException.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("options"));
    }

    private static ConditionSource ReadNull(Type typeToConvert, JsonSerializerOptions options)
    {
        JsonConverter<ConditionSource> Converter = GetConverter();
        Utf8JsonReader Reader = new("null"u8);
        _ = Reader.Read();

        return Converter.Read(ref Reader, typeToConvert, options);
    }

    private static JsonConverter<ConditionSource> GetConverter()
        => DataModelJsonContext.Default.Options.GetConverter(typeof(ConditionSource)) is JsonConverter<ConditionSource> Converter
            ? Converter
            : throw new InvalidOperationException("The converter of ConditionSource is not found.");
}

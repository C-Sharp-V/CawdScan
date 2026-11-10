namespace CSharpV.Models.Test;

using System;
using System.Text.Json;
using NUnit.Framework;

[TestFixture]
internal class PreconditionTest
{
    [Test]
    public void TestMembers()
    {
        const string Condition = "value is not null";
        const string Description = "The value is not null.";

        FullTypeName Exception = new("System", "ArgumentNullException");
        Precondition Instance = new(Condition, Exception, Description, ConditionSource.Inferred);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Condition, Is.EqualTo(Condition));
        Assert.That(Instance.Exception, Is.SameAs(Exception));
        Assert.That(Instance.Description, Is.EqualTo(Description));
        Assert.That(Instance.Source, Is.EqualTo(ConditionSource.Inferred));
    }

    [Test]
    public void TestNoValidation()
    {
        const ConditionSource UndefinedSource = (ConditionSource)7;

        Precondition Instance = new(string.Empty, new FullTypeName(string.Empty, string.Empty), string.Empty, UndefinedSource);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Condition, Is.Empty);
        Assert.That(Instance.Description, Is.Empty);
        Assert.That(Instance.Source, Is.EqualTo(UndefinedSource));
    }

    [Test]
    public void TestEqual()
    {
        Precondition First = Sample.CreatePrecondition();
        Precondition Second = Sample.CreatePrecondition();

        Assert.That(First, Is.EqualTo(Second));
    }

    [Test]
    public void TestHashCode()
    {
        Precondition First = Sample.CreatePrecondition();
        Precondition Second = Sample.CreatePrecondition();

        Assert.That(First.GetHashCode(), Is.EqualTo(Second.GetHashCode()));
    }

    [Test]
    public void TestNotEqual()
    {
        FullTypeName Exception = new("System", "ArgumentNullException");
        Precondition Instance = new("value is not null", Exception, "The value is not null.", ConditionSource.Declared);
        Precondition OtherCondition = new("value.Length > 0", Exception, "The value is not null.", ConditionSource.Declared);
        Precondition OtherException = new("value is not null", new FullTypeName("System", "ArgumentException"), "The value is not null.", ConditionSource.Declared);
        Precondition OtherDescription = new("value is not null", Exception, string.Empty, ConditionSource.Declared);
        Precondition OtherSource = new("value is not null", Exception, "The value is not null.", ConditionSource.Manual);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance, Is.Not.EqualTo(OtherCondition));
        Assert.That(Instance, Is.Not.EqualTo(OtherException));
        Assert.That(Instance, Is.Not.EqualTo(OtherDescription));
        Assert.That(Instance, Is.Not.EqualTo(OtherSource));
    }

    [Test]
    public void TestNotEqualToNullOrOtherType()
    {
        Precondition Instance = Sample.CreatePrecondition();
        object OtherType = Sample.CreatePostcondition();
        // NUnit does not call Equals when one side is null, so the method is called directly.
        bool IsEqualToNull = Instance.Equals(Sample.CreateNull<Precondition>());

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance, Is.Not.EqualTo(OtherType));
        Assert.That(IsEqualToNull, Is.False);
    }

    [Test]
    public void TestCopy()
    {
        Precondition Instance = Sample.CreatePrecondition();
        Precondition Copy = Instance with { Description = string.Empty };

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Copy.Condition, Is.EqualTo(Instance.Condition));
        Assert.That(Copy.Exception, Is.EqualTo(Instance.Exception));
        Assert.That(Copy.Description, Is.Empty);
        Assert.That(Copy.Source, Is.EqualTo(Instance.Source));
        Assert.That(Instance.Description, Is.EqualTo(Sample.PreconditionDescription));
    }

    [Test]
    public void TestDeserialize()
    {
        const string Condition = "value is not null";
        const string Namespace = "System";
        const string TypeName = "ArgumentNullException";
        const string Description = "The value is not null.";
        const string Source = nameof(ConditionSource.Declared);
        const string Json = $$"""{"Condition":"{{Condition}}","Exception":{"Namespace":"{{Namespace}}","TypeName":"{{TypeName}}"},"Description":"{{Description}}","Source":"{{Source}}"}""";

        Precondition Instance = Sample.Deserialize<Precondition>(Json);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Condition, Is.EqualTo(Condition));
        Assert.That(Instance.Exception, Is.EqualTo(new FullTypeName(Namespace, TypeName)));
        Assert.That(Instance.Description, Is.EqualTo(Description));
        Assert.That(Instance.Source, Is.EqualTo(ConditionSource.Declared));
    }

    [Test]
    public void TestDeserializeMissing()
    {
        Precondition Instance = Sample.Deserialize<Precondition>("{}");

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Condition, Is.Empty);
        Assert.That(Instance.Exception, Is.EqualTo(new FullTypeName(string.Empty, string.Empty)));
        Assert.That(Instance.Description, Is.Empty);
        Assert.That(Instance.Source, Is.EqualTo(ConditionSource.Manual));
    }

    [Test]
    public void TestDeserializeNull()
    {
        const string Null = "null";
        const string Json = $$"""{"Condition":{{Null}},"Exception":{{Null}},"Description":{{Null}},"Source":{{Null}}}""";

        Precondition Instance = Sample.Deserialize<Precondition>(Json);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Condition, Is.Empty);
        Assert.That(Instance.Exception, Is.EqualTo(new FullTypeName(string.Empty, string.Empty)));
        Assert.That(Instance.Description, Is.Empty);
        Assert.That(Instance.Source, Is.EqualTo(ConditionSource.Manual));
    }

    [TestCase("\"Inferred\"", ConditionSource.Inferred)]
    [TestCase("\"inferred\"", ConditionSource.Inferred)]
    [TestCase("1", ConditionSource.Declared)]
    [TestCase("\"1\"", ConditionSource.Declared)]
    [TestCase("7", (ConditionSource)7)]
    public void TestDeserializeSource(string value, ConditionSource expected)
    {
        string Json = $$"""{"Source":{{value}}}""";

        Precondition Instance = Sample.Deserialize<Precondition>(Json);

        Assert.That(Instance.Source, Is.EqualTo(expected));
    }

    [Test]
    public void TestDeserializeInvalidSource()
    {
        const string Source = "Unknown";
        const string Json = $$"""{"Source":"{{Source}}"}""";

        Assert.That(() => Sample.Deserialize<Precondition>(Json), Throws.TypeOf<JsonException>());
    }

    [Test]
    public void TestSerializeSource()
    {
        string Json = JsonSerializer.Serialize(Sample.CreatePrecondition(), Sample.ReflectionOptions);
        using JsonDocument Document = JsonDocument.Parse(Json);
        JsonElement Source = Document.RootElement.GetProperty(nameof(Precondition.Source));

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Source.ValueKind, Is.EqualTo(JsonValueKind.String));
        Assert.That(Source.GetString(), Is.EqualTo(nameof(ConditionSource.Declared)));
    }

    [Test]
    public void TestEmpty()
    {
        Precondition Instance = Precondition.Empty;

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Condition, Is.Empty);
        Assert.That(Instance.Exception, Is.EqualTo(FullTypeName.Empty));
        Assert.That(Instance.Description, Is.Empty);
        Assert.That(Instance.Source, Is.EqualTo(ConditionSource.Manual));
        Assert.That(Precondition.Empty, Is.SameAs(Instance));
    }

    [Test]
    public void TestEmptyEqualsDeserializedEmptyObject()
    {
        Precondition Instance = Sample.Deserialize<Precondition>("{}");

        Assert.That(Precondition.Empty, Is.EqualTo(Instance));
    }
}

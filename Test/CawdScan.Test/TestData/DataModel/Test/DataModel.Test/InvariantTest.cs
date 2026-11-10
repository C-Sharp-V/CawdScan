namespace CSharpV.Models.Test;

using System;
using System.Text.Json;
using NUnit.Framework;

[TestFixture]
internal class InvariantTest
{
    [Test]
    public void TestMembers()
    {
        const string Condition = "Count >= 0";
        const string Description = "The count is not negative.";

        Invariant Instance = new(Condition, Description, ConditionSource.Declared);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Condition, Is.EqualTo(Condition));
        Assert.That(Instance.Description, Is.EqualTo(Description));
        Assert.That(Instance.Source, Is.EqualTo(ConditionSource.Declared));
    }

    [Test]
    public void TestNoValidation()
    {
        Invariant Instance = new(string.Empty, string.Empty, ConditionSource.Inferred);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Condition, Is.Empty);
        Assert.That(Instance.Description, Is.Empty);
        Assert.That(Instance.Source, Is.EqualTo(ConditionSource.Inferred));
    }

    [Test]
    public void TestEqual()
    {
        Invariant First = Sample.CreateInvariant();
        Invariant Second = Sample.CreateInvariant();

        Assert.That(First, Is.EqualTo(Second));
    }

    [Test]
    public void TestHashCode()
    {
        Invariant First = Sample.CreateInvariant();
        Invariant Second = Sample.CreateInvariant();

        Assert.That(First.GetHashCode(), Is.EqualTo(Second.GetHashCode()));
    }

    [Test]
    public void TestNotEqual()
    {
        Invariant Instance = new("Count >= 0", "The count is not negative.", ConditionSource.Declared);
        Invariant OtherCondition = new("Count > 0", "The count is not negative.", ConditionSource.Declared);
        Invariant OtherDescription = new("Count >= 0", string.Empty, ConditionSource.Declared);
        Invariant OtherSource = new("Count >= 0", "The count is not negative.", ConditionSource.Manual);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance, Is.Not.EqualTo(OtherCondition));
        Assert.That(Instance, Is.Not.EqualTo(OtherDescription));
        Assert.That(Instance, Is.Not.EqualTo(OtherSource));
    }

    [Test]
    public void TestNotEqualToNullOrOtherType()
    {
        Invariant Instance = Sample.CreateInvariant();
        object OtherType = Sample.CreatePostcondition();
        // NUnit does not call Equals when one side is null, so the method is called directly.
        bool IsEqualToNull = Instance.Equals(Sample.CreateNull<Invariant>());

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance, Is.Not.EqualTo(OtherType));
        Assert.That(IsEqualToNull, Is.False);
    }

    [Test]
    public void TestCopy()
    {
        Invariant Instance = Sample.CreateInvariant();
        Invariant Copy = Instance with { Description = string.Empty };

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Copy.Condition, Is.EqualTo(Instance.Condition));
        Assert.That(Copy.Description, Is.Empty);
        Assert.That(Copy.Source, Is.EqualTo(Instance.Source));
        Assert.That(Instance.Description, Is.EqualTo(Sample.InvariantDescription));
    }

    [Test]
    public void TestDeserialize()
    {
        const string Condition = "Count >= 0";
        const string Description = "The count is not negative.";
        const string Source = nameof(ConditionSource.Declared);
        const string Json = $$"""{"Condition":"{{Condition}}","Description":"{{Description}}","Source":"{{Source}}"}""";

        Invariant Instance = Sample.Deserialize<Invariant>(Json);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Condition, Is.EqualTo(Condition));
        Assert.That(Instance.Description, Is.EqualTo(Description));
        Assert.That(Instance.Source, Is.EqualTo(ConditionSource.Declared));
    }

    [Test]
    public void TestDeserializeMissing()
    {
        Invariant Instance = Sample.Deserialize<Invariant>("{}");

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Condition, Is.Empty);
        Assert.That(Instance.Description, Is.Empty);
        Assert.That(Instance.Source, Is.EqualTo(ConditionSource.Manual));
    }

    [Test]
    public void TestDeserializeNull()
    {
        const string Null = "null";
        const string Json = $$"""{"Condition":{{Null}},"Description":{{Null}},"Source":{{Null}}}""";

        Invariant Instance = Sample.Deserialize<Invariant>(Json);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Condition, Is.Empty);
        Assert.That(Instance.Description, Is.Empty);
        Assert.That(Instance.Source, Is.EqualTo(ConditionSource.Manual));
    }

    [Test]
    public void TestSerializeSource()
    {
        string Json = JsonSerializer.Serialize(Sample.CreateInvariant(), Sample.ReflectionOptions);
        using JsonDocument Document = JsonDocument.Parse(Json);
        JsonElement Source = Document.RootElement.GetProperty(nameof(Invariant.Source));

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Source.ValueKind, Is.EqualTo(JsonValueKind.String));
        Assert.That(Source.GetString(), Is.EqualTo(nameof(ConditionSource.Declared)));
    }

    [Test]
    public void TestEmpty()
    {
        Invariant Instance = Invariant.Empty;

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Condition, Is.Empty);
        Assert.That(Instance.Description, Is.Empty);
        Assert.That(Instance.Source, Is.EqualTo(ConditionSource.Manual));
        Assert.That(Invariant.Empty, Is.SameAs(Instance));
    }

    [Test]
    public void TestEmptyEqualsDeserializedEmptyObject()
    {
        Invariant Instance = Sample.Deserialize<Invariant>("{}");

        Assert.That(Invariant.Empty, Is.EqualTo(Instance));
    }
}

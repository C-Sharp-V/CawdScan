namespace CSharpV.Models.Test;

using System;
using NUnit.Framework;

[TestFixture]
internal class FullTypeNameTest
{
    [Test]
    public void TestMembers()
    {
        const string Namespace = "System.Collections.Generic";
        const string TypeName = "List`1";

        FullTypeName Instance = new(Namespace, TypeName);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Namespace, Is.EqualTo(Namespace));
        Assert.That(Instance.TypeName, Is.EqualTo(TypeName));
    }

    [Test]
    public void TestNoValidation()
    {
        const string TypeName = "not a valid name";
        FullTypeName Instance = new(string.Empty, TypeName);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Namespace, Is.Empty);
        Assert.That(Instance.TypeName, Is.EqualTo(TypeName));
    }

    [Test]
    public void TestEqual()
    {
        FullTypeName First = new("System", "String");
        FullTypeName Second = new("System", "String");

        Assert.That(First, Is.EqualTo(Second));
    }

    [Test]
    public void TestHashCode()
    {
        FullTypeName First = new("System", "String");
        FullTypeName Second = new("System", "String");

        Assert.That(First.GetHashCode(), Is.EqualTo(Second.GetHashCode()));
    }

    [Test]
    public void TestNotEqual()
    {
        FullTypeName Instance = new("System", "String");
        FullTypeName OtherNamespace = new("System.Text", "String");
        FullTypeName OtherTypeName = new("System", "Int32");

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance, Is.Not.EqualTo(OtherNamespace));
        Assert.That(Instance, Is.Not.EqualTo(OtherTypeName));
    }

    [Test]
    public void TestNotEqualToNullOrOtherType()
    {
        FullTypeName Instance = new("System", "String");
        object OtherType = "System.String";
        // NUnit does not call Equals when one side is null, so the method is called directly.
        bool IsEqualToNull = Instance.Equals(Sample.CreateNull<FullTypeName>());

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance, Is.Not.EqualTo(OtherType));
        Assert.That(IsEqualToNull, Is.False);
    }

    [Test]
    public void TestCopy()
    {
        const string Namespace = "System";
        const string TypeName = "String";
        const string OtherTypeName = "Int32";

        FullTypeName Instance = new(Namespace, TypeName);
        FullTypeName Copy = Instance with { TypeName = OtherTypeName };

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Copy, Is.EqualTo(new FullTypeName(Namespace, OtherTypeName)));
        Assert.That(Instance.TypeName, Is.EqualTo(TypeName));
    }

    [Test]
    public void TestDeserialize()
    {
        const string Namespace = "System.Collections.Generic";
        const string TypeName = "List`1";
        const string Json = $$"""{"Namespace":"{{Namespace}}","TypeName":"{{TypeName}}"}""";

        FullTypeName Instance = Sample.Deserialize<FullTypeName>(Json);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Namespace, Is.EqualTo(Namespace));
        Assert.That(Instance.TypeName, Is.EqualTo(TypeName));
    }

    [Test]
    public void TestDeserializeMissing()
    {
        FullTypeName Instance = Sample.Deserialize<FullTypeName>("{}");

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Namespace, Is.Empty);
        Assert.That(Instance.TypeName, Is.Empty);
    }

    [Test]
    public void TestDeserializeNull()
    {
        const string Null = "null";
        const string Json = $$"""{"Namespace":{{Null}},"TypeName":{{Null}}}""";

        FullTypeName Instance = Sample.Deserialize<FullTypeName>(Json);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Namespace, Is.Empty);
        Assert.That(Instance.TypeName, Is.Empty);
    }

    [Test]
    public void TestEmpty()
    {
        FullTypeName Instance = FullTypeName.Empty;

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Namespace, Is.Empty);
        Assert.That(Instance.TypeName, Is.Empty);
        Assert.That(FullTypeName.Empty, Is.SameAs(Instance));
    }

    [Test]
    public void TestEmptyEqualsDeserializedEmptyObject()
    {
        FullTypeName Instance = Sample.Deserialize<FullTypeName>("{}");

        Assert.That(FullTypeName.Empty, Is.EqualTo(Instance));
    }
}

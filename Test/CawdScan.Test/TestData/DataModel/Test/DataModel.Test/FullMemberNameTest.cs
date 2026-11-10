namespace CSharpV.Models.Test;

using System;
using NUnit.Framework;

[TestFixture]
internal class FullMemberNameTest
{
    [Test]
    public void TestMembers()
    {
        const string Namespace = "System.Collections.Generic";
        const string TypeName = "List`1";
        const string Signature = "Add(`0)";

        FullMemberName Instance = new(Namespace, TypeName, Signature);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Namespace, Is.EqualTo(Namespace));
        Assert.That(Instance.TypeName, Is.EqualTo(TypeName));
        Assert.That(Instance.Signature, Is.EqualTo(Signature));
    }

    [Test]
    public void TestPropertyMembers()
    {
        const string Namespace = "System.Collections.Generic";
        const string TypeName = "List`1";
        const string Signature = "Item(System.Int32)";

        FullMemberName Instance = new(Namespace, TypeName, Signature);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Namespace, Is.EqualTo(Namespace));
        Assert.That(Instance.TypeName, Is.EqualTo(TypeName));
        Assert.That(Instance.Signature, Is.EqualTo(Signature));
    }

    [Test]
    public void TestNoValidation()
    {
        const string Signature = "not a valid signature";
        FullMemberName Instance = new(string.Empty, string.Empty, Signature);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Namespace, Is.Empty);
        Assert.That(Instance.TypeName, Is.Empty);
        Assert.That(Instance.Signature, Is.EqualTo(Signature));
    }

    [Test]
    public void TestEqual()
    {
        FullMemberName First = new("System", "String", "Clone");
        FullMemberName Second = new("System", "String", "Clone");

        Assert.That(First, Is.EqualTo(Second));
    }

    [Test]
    public void TestHashCode()
    {
        FullMemberName First = new("System", "String", "Clone");
        FullMemberName Second = new("System", "String", "Clone");

        Assert.That(First.GetHashCode(), Is.EqualTo(Second.GetHashCode()));
    }

    [Test]
    public void TestNotEqual()
    {
        FullMemberName Instance = new("System", "String", "Clone");
        FullMemberName OtherNamespace = new("System.Text", "String", "Clone");
        FullMemberName OtherTypeName = new("System", "Int32", "Clone");
        FullMemberName OtherSignature = new("System", "String", "#ctor");

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance, Is.Not.EqualTo(OtherNamespace));
        Assert.That(Instance, Is.Not.EqualTo(OtherTypeName));
        Assert.That(Instance, Is.Not.EqualTo(OtherSignature));
    }

    [Test]
    public void TestNotEqualToNullOrOtherType()
    {
        FullMemberName Instance = new("System", "String", "Clone");
        object OtherType = new FullTypeName("System", "String");
        // NUnit does not call Equals when one side is null, so the method is called directly.
        bool IsEqualToNull = Instance.Equals(Sample.CreateNull<FullMemberName>());

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance, Is.Not.EqualTo(OtherType));
        Assert.That(IsEqualToNull, Is.False);
    }

    [Test]
    public void TestCopy()
    {
        const string Namespace = "System";
        const string TypeName = "String";
        const string Signature = "Clone";
        const string OtherSignature = "#ctor";

        FullMemberName Instance = new(Namespace, TypeName, Signature);
        FullMemberName Copy = Instance with { Signature = OtherSignature };

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Copy, Is.EqualTo(new FullMemberName(Namespace, TypeName, OtherSignature)));
        Assert.That(Instance.Signature, Is.EqualTo(Signature));
    }

    [Test]
    public void TestDeserialize()
    {
        const string Namespace = "System";
        const string TypeName = "Int32";
        const string Signature = "Parse(System.String)";
        const string Json = $$"""{"Namespace":"{{Namespace}}","TypeName":"{{TypeName}}","Signature":"{{Signature}}"}""";

        FullMemberName Instance = Sample.Deserialize<FullMemberName>(Json);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Namespace, Is.EqualTo(Namespace));
        Assert.That(Instance.TypeName, Is.EqualTo(TypeName));
        Assert.That(Instance.Signature, Is.EqualTo(Signature));
    }

    [Test]
    public void TestDeserializeMissing()
    {
        FullMemberName Instance = Sample.Deserialize<FullMemberName>("{}");

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Namespace, Is.Empty);
        Assert.That(Instance.TypeName, Is.Empty);
        Assert.That(Instance.Signature, Is.Empty);
    }

    [Test]
    public void TestDeserializeNull()
    {
        const string Null = "null";
        const string Json = $$"""{"Namespace":{{Null}},"TypeName":{{Null}},"Signature":{{Null}}}""";

        FullMemberName Instance = Sample.Deserialize<FullMemberName>(Json);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Namespace, Is.Empty);
        Assert.That(Instance.TypeName, Is.Empty);
        Assert.That(Instance.Signature, Is.Empty);
    }

    [Test]
    public void TestEmpty()
    {
        FullMemberName Instance = FullMemberName.Empty;

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Namespace, Is.Empty);
        Assert.That(Instance.TypeName, Is.Empty);
        Assert.That(Instance.Signature, Is.Empty);
        Assert.That(FullMemberName.Empty, Is.SameAs(Instance));
    }

    [Test]
    public void TestEmptyEqualsDeserializedEmptyObject()
    {
        FullMemberName Instance = Sample.Deserialize<FullMemberName>("{}");

        Assert.That(FullMemberName.Empty, Is.EqualTo(Instance));
    }
}

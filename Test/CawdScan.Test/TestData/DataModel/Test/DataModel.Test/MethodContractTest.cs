namespace CSharpV.Models.Test;

using System;
using NUnit.Framework;

[TestFixture]
internal class MethodContractTest
{
    [Test]
    public void TestMembers()
    {
        const string Signature = "Parse(System.String)";
        MemberContract Contract = Sample.CreateMemberContract();
        MethodContract Instance = new(Signature, InheritDoc: null, Contract);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Signature, Is.EqualTo(Signature));
        Assert.That(Instance.InheritDoc, Is.Null);
        Assert.That(Instance.Contract, Is.SameAs(Contract));
    }

    [Test]
    public void TestInheritDoc()
    {
        FullMemberName InheritDoc = Sample.CreateFullMemberName();
        MethodContract Instance = new("Parse(System.String)", InheritDoc, MemberContract.Empty);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.InheritDoc, Is.SameAs(InheritDoc));
        Assert.That(Instance.Contract, Is.SameAs(MemberContract.Empty));
    }

    [Test]
    public void TestUnnamedInheritDoc()
    {
        MethodContract Instance = new("Parse(System.String)", FullMemberName.Empty, MemberContract.Empty);
        MethodContract Named = Instance with { InheritDoc = Sample.CreateFullMemberName() };
        MethodContract NotInherited = Instance with { InheritDoc = null };

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.InheritDoc, Is.SameAs(FullMemberName.Empty));
        Assert.That(Instance, Is.EqualTo(Instance with { InheritDoc = new FullMemberName(string.Empty, string.Empty, string.Empty) }));
        Assert.That(Instance, Is.Not.EqualTo(Named));
        Assert.That(Instance, Is.Not.EqualTo(NotInherited));
        Assert.That(NotInherited, Is.Not.EqualTo(Instance));
    }

    [Test]
    public void TestNoValidation()
    {
        FullMemberName InheritDoc = Sample.CreateFullMemberName();
        MemberContract Contract = Sample.CreateMemberContract() with { NoThrow = true };
        MethodContract Instance = new(string.Empty, InheritDoc, Contract);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Signature, Is.Empty);
        Assert.That(Instance.InheritDoc, Is.SameAs(InheritDoc));
        Assert.That(Instance.Contract, Is.SameAs(Contract));
    }

    [Test]
    public void TestNullContract()
    {
        MemberContract NullContract = Sample.CreateNull<MemberContract>();
        MethodContract Instance = new("Parse(System.String)", InheritDoc: null, NullContract);

        Assert.That(Instance.Contract, Is.SameAs(MemberContract.Empty));
    }

    [Test]
    public void TestEqual()
    {
        MethodContract First = Sample.CreateMethodContract();
        MethodContract Second = Sample.CreateMethodContract();

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(First, Is.EqualTo(Second));
        Assert.That(First.Contract, Is.Not.SameAs(Second.Contract));
    }

    [Test]
    public void TestEqualWithInheritDoc()
    {
        MethodContract First = new("Parse(System.String)", Sample.CreateFullMemberName(), MemberContract.Empty);
        MethodContract Second = new("Parse(System.String)", Sample.CreateFullMemberName(), MemberContract.Empty);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(First, Is.EqualTo(Second));
        Assert.That(First.GetHashCode(), Is.EqualTo(Second.GetHashCode()));
    }

    [Test]
    public void TestHashCode()
    {
        MethodContract First = Sample.CreateMethodContract();
        MethodContract Second = Sample.CreateMethodContract();

        Assert.That(First.GetHashCode(), Is.EqualTo(Second.GetHashCode()));
    }

    [Test]
    public void TestHashCodeOfDifferentContracts()
    {
        MethodContract Instance = Sample.CreateMethodContract() with { Contract = Sample.CreateMemberContract("value is not null") };
        MethodContract Other = Instance with { Contract = Sample.CreateMemberContract("value.Length > 0") };

        Assert.That(Instance.GetHashCode(), Is.Not.EqualTo(Other.GetHashCode()));
    }

    [Test]
    public void TestNotEqual()
    {
        MethodContract Instance = Sample.CreateMethodContract();
        MethodContract OtherSignature = Instance with { Signature = "#ctor" };
        MethodContract OtherInheritDoc = Instance with { InheritDoc = Sample.CreateFullMemberName() };
        MethodContract OtherContract = Instance with { Contract = Sample.CreateMemberContract("value.Length > 0") };

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance, Is.Not.EqualTo(OtherSignature));
        Assert.That(Instance, Is.Not.EqualTo(OtherInheritDoc));
        Assert.That(OtherInheritDoc, Is.Not.EqualTo(Instance));
        Assert.That(OtherInheritDoc, Is.Not.EqualTo(OtherInheritDoc with { InheritDoc = Sample.CreateFullMemberName("#ctor") }));
        Assert.That(Instance, Is.Not.EqualTo(OtherContract));
    }

    [Test]
    public void TestNotEqualToNullOrOtherType()
    {
        MethodContract Instance = Sample.CreateMethodContract();
        object OtherType = Sample.CreatePropertyContract();
        // NUnit does not call Equals when one side is null, so the method is called directly.
        bool IsEqualToNull = Instance.Equals(Sample.CreateNull<MethodContract>());

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance, Is.Not.EqualTo(OtherType));
        Assert.That(IsEqualToNull, Is.False);
    }

    [Test]
    public void TestCopy()
    {
        const string OtherSignature = "#ctor";
        MethodContract Instance = Sample.CreateMethodContract();
        MethodContract Copy = Instance with { Signature = OtherSignature };

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Copy.Signature, Is.EqualTo(OtherSignature));
        Assert.That(Copy.Contract, Is.SameAs(Instance.Contract));
        Assert.That(Instance.Signature, Is.EqualTo(Sample.MethodSignature));
    }

    [Test]
    public void TestDeserialize()
    {
        const string Signature = "ToString";
        const string Namespace = "System";
        const string TypeName = "Object";
        const string EmptyObject = "{}";
        const string Json = $$"""
            {
                "Signature": "{{Signature}}",
                "InheritDoc": { "Namespace": "{{Namespace}}", "TypeName": "{{TypeName}}", "Signature": "{{Signature}}" },
                "Contract": {
                    "Preconditions": [{{EmptyObject}}],
                    "Postconditions": [{{EmptyObject}}, {{EmptyObject}}],
                    "Exceptions": [{{EmptyObject}}, {{EmptyObject}}, {{EmptyObject}}],
                    "NoThrow": true
                }
            }
            """;

        MethodContract Instance = Sample.Deserialize<MethodContract>(Json);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Signature, Is.EqualTo(Signature));
        Assert.That(Instance.InheritDoc, Is.EqualTo(new FullMemberName(Namespace, TypeName, Signature)));
        Assert.That(Instance.Contract.Preconditions, Has.Length.EqualTo(1));
        Assert.That(Instance.Contract.Postconditions, Has.Length.EqualTo(2));
        Assert.That(Instance.Contract.Exceptions, Has.Length.EqualTo(3));
        Assert.That(Instance.Contract.NoThrow, Is.True);
    }

    [Test]
    public void TestDeserializeVersion2Format()
    {
        const string EmptyObject = "{}";
        const string Json = $$"""{"Signature":"ToString","Preconditions":[{{EmptyObject}}],"Postconditions":[{{EmptyObject}}],"Exceptions":[{{EmptyObject}}],"NoThrow":true}""";

        MethodContract Instance = Sample.Deserialize<MethodContract>(Json);

        Assert.That(Instance.Contract, Is.EqualTo(MemberContract.Empty));
    }

    [Test]
    public void TestDeserializeUnnamedInheritDoc()
    {
        const string EmptyObject = "{}";
        const string EmptyObjectJson = $$"""{"InheritDoc":{{EmptyObject}}}""";
        const string EmptyMembersJson = $$$"""{"InheritDoc":{"{{{nameof(FullMemberName.Namespace)}}}":"","{{{nameof(FullMemberName.TypeName)}}}":"","{{{nameof(FullMemberName.Signature)}}}":""}}""";

        MethodContract FromEmptyObject = Sample.Deserialize<MethodContract>(EmptyObjectJson);
        MethodContract FromEmptyMembers = Sample.Deserialize<MethodContract>(EmptyMembersJson);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(FromEmptyObject.InheritDoc, Is.EqualTo(FullMemberName.Empty));
        Assert.That(FromEmptyMembers.InheritDoc, Is.EqualTo(FullMemberName.Empty));
    }

    [Test]
    public void TestDeserializeMissing()
    {
        MethodContract Instance = Sample.Deserialize<MethodContract>("{}");

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Signature, Is.Empty);
        Assert.That(Instance.InheritDoc, Is.Null);
        Assert.That(Instance.Contract, Is.EqualTo(MemberContract.Empty));
    }

    [Test]
    public void TestDeserializeNull()
    {
        const string Null = "null";
        const string Json = $$"""{"Signature":{{Null}},"InheritDoc":{{Null}},"Contract":{{Null}}}""";

        MethodContract Instance = Sample.Deserialize<MethodContract>(Json);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Signature, Is.Empty);
        Assert.That(Instance.InheritDoc, Is.Null);
        Assert.That(Instance.Contract, Is.EqualTo(MemberContract.Empty));
    }

    [Test]
    public void TestEmpty()
    {
        MethodContract Instance = MethodContract.Empty;

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Signature, Is.Empty);
        Assert.That(Instance.InheritDoc, Is.Null);
        Assert.That(Instance.Contract, Is.EqualTo(MemberContract.Empty));
        Assert.That(MethodContract.Empty, Is.SameAs(Instance));
    }

    [Test]
    public void TestEmptyEqualsDeserializedEmptyObject()
    {
        MethodContract Instance = Sample.Deserialize<MethodContract>("{}");

        Assert.That(MethodContract.Empty, Is.EqualTo(Instance));
    }
}

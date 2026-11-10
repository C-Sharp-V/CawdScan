namespace CSharpV.Models.Test;

using System;
using NUnit.Framework;

[TestFixture]
internal class PropertyContractTest
{
    [Test]
    public void TestMembers()
    {
        const string Signature = "Item(System.Int32)";
        MemberContract GetterContract = Sample.CreateMemberContract("index >= 0");
        MemberContract SetterContract = Sample.CreateMemberContract("value is not null");
        PropertyContract Instance = new(Signature, InheritDoc: null, GetterContract, SetterContract);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Signature, Is.EqualTo(Signature));
        Assert.That(Instance.InheritDoc, Is.Null);
        Assert.That(Instance.GetterContract, Is.SameAs(GetterContract));
        Assert.That(Instance.SetterContract, Is.SameAs(SetterContract));
    }

    [Test]
    public void TestMissingAccessors()
    {
        MemberContract Contract = Sample.CreateMemberContract();
        PropertyContract GetOnly = new("Count", InheritDoc: null, Contract, SetterContract: null);
        PropertyContract SetOnly = new("Count", InheritDoc: null, GetterContract: null, Contract);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(GetOnly.GetterContract, Is.SameAs(Contract));
        Assert.That(GetOnly.SetterContract, Is.Null);
        Assert.That(SetOnly.GetterContract, Is.Null);
        Assert.That(SetOnly.SetterContract, Is.SameAs(Contract));
        Assert.That(GetOnly, Is.Not.EqualTo(SetOnly));
        Assert.That(GetOnly, Is.Not.EqualTo(GetOnly with { SetterContract = MemberContract.Empty }));
        Assert.That(SetOnly, Is.Not.EqualTo(SetOnly with { GetterContract = MemberContract.Empty }));
    }

    [Test]
    public void TestInheritDoc()
    {
        FullMemberName InheritDoc = Sample.CreateFullMemberName("Count");
        PropertyContract Instance = new("Count", InheritDoc, MemberContract.Empty, SetterContract: null);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.InheritDoc, Is.SameAs(InheritDoc));
        Assert.That(Instance.GetterContract, Is.SameAs(MemberContract.Empty));
        Assert.That(Instance.SetterContract, Is.Null);
    }

    [Test]
    public void TestUnnamedInheritDoc()
    {
        PropertyContract Instance = new("Count", FullMemberName.Empty, MemberContract.Empty, SetterContract: null);
        PropertyContract Named = Instance with { InheritDoc = Sample.CreateFullMemberName("Count") };
        PropertyContract NotInherited = Instance with { InheritDoc = null };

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
        FullMemberName InheritDoc = Sample.CreateFullMemberName("Count");
        MemberContract Contract = Sample.CreateMemberContract() with { NoThrow = true };
        PropertyContract NoAccessor = new(string.Empty, InheritDoc: null, GetterContract: null, SetterContract: null);
        PropertyContract InheritDocWithContent = new("Count", InheritDoc, Contract, Contract);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(NoAccessor.Signature, Is.Empty);
        Assert.That(NoAccessor.GetterContract, Is.Null);
        Assert.That(NoAccessor.SetterContract, Is.Null);
        Assert.That(InheritDocWithContent.InheritDoc, Is.SameAs(InheritDoc));
        Assert.That(InheritDocWithContent.GetterContract, Is.SameAs(Contract));
        Assert.That(InheritDocWithContent.SetterContract, Is.SameAs(Contract));
    }

    [Test]
    public void TestEqual()
    {
        PropertyContract First = Sample.CreatePropertyContract();
        PropertyContract Second = Sample.CreatePropertyContract();

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(First, Is.EqualTo(Second));
        Assert.That(First.GetterContract, Is.Not.SameAs(Second.GetterContract));
    }

    [Test]
    public void TestHashCode()
    {
        PropertyContract First = Sample.CreatePropertyContract();
        PropertyContract Second = Sample.CreatePropertyContract();

        Assert.That(First.GetHashCode(), Is.EqualTo(Second.GetHashCode()));
    }

    [Test]
    public void TestHashCodeOfDifferentContracts()
    {
        PropertyContract Instance = Sample.CreatePropertyContract();
        PropertyContract OtherGetter = Instance with { GetterContract = Sample.CreateMemberContract("index > 0") };
        PropertyContract OtherSetter = Instance with { SetterContract = Sample.CreateMemberContract("value.Length > 0") };

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.GetHashCode(), Is.Not.EqualTo(OtherGetter.GetHashCode()));
        Assert.That(Instance.GetHashCode(), Is.Not.EqualTo(OtherSetter.GetHashCode()));
    }

    [Test]
    public void TestNotEqual()
    {
        PropertyContract Instance = Sample.CreatePropertyContract();
        PropertyContract OtherSignature = Instance with { Signature = "Count" };
        PropertyContract OtherInheritDoc = Instance with { InheritDoc = Sample.CreateFullMemberName("Item(System.Int32)") };
        PropertyContract OtherGetter = Instance with { GetterContract = Sample.CreateMemberContract("index > 0") };
        PropertyContract OtherSetter = Instance with { SetterContract = Sample.CreateMemberContract("value.Length > 0") };

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance, Is.Not.EqualTo(OtherSignature));
        Assert.That(Instance, Is.Not.EqualTo(OtherInheritDoc));
        Assert.That(OtherInheritDoc, Is.Not.EqualTo(Instance));
        Assert.That(Instance, Is.Not.EqualTo(OtherGetter));
        Assert.That(Instance, Is.Not.EqualTo(OtherSetter));
    }

    [Test]
    public void TestNotEqualToNullOrOtherType()
    {
        PropertyContract Instance = Sample.CreatePropertyContract();
        object OtherType = Sample.CreateMethodContract();
        // NUnit does not call Equals when one side is null, so the method is called directly.
        bool IsEqualToNull = Instance.Equals(Sample.CreateNull<PropertyContract>());

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance, Is.Not.EqualTo(OtherType));
        Assert.That(IsEqualToNull, Is.False);
    }

    [Test]
    public void TestCopy()
    {
        const string OtherSignature = "Count";
        PropertyContract Instance = Sample.CreatePropertyContract();
        PropertyContract Copy = Instance with { Signature = OtherSignature };

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Copy.Signature, Is.EqualTo(OtherSignature));
        Assert.That(Copy.GetterContract, Is.SameAs(Instance.GetterContract));
        Assert.That(Copy.SetterContract, Is.SameAs(Instance.SetterContract));
        Assert.That(Instance.Signature, Is.EqualTo(Sample.PropertySignature));
    }

    [Test]
    public void TestDeserialize()
    {
        const string Signature = "Item(System.Int32)";
        const string Namespace = "System.Collections";
        const string TypeName = "IList";
        const string EmptyObject = "{}";
        const string Json = $$"""
            {
                "Signature": "{{Signature}}",
                "InheritDoc": { "Namespace": "{{Namespace}}", "TypeName": "{{TypeName}}", "Signature": "{{Signature}}" },
                "GetterContract": { "Preconditions": [{{EmptyObject}}], "NoThrow": true },
                "SetterContract": { "Exceptions": [{{EmptyObject}}, {{EmptyObject}}] }
            }
            """;

        PropertyContract Instance = Sample.Deserialize<PropertyContract>(Json);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Signature, Is.EqualTo(Signature));
        Assert.That(Instance.InheritDoc, Is.EqualTo(new FullMemberName(Namespace, TypeName, Signature)));
        Assert.That(Instance.GetterContract, Is.EqualTo(new MemberContract([Precondition.Empty], [], [], NoThrow: true)));
        Assert.That(Instance.SetterContract, Is.EqualTo(new MemberContract([], [], [FullTypeName.Empty, FullTypeName.Empty], NoThrow: false)));
    }

    [Test]
    public void TestDeserializeEmptyAccessor()
    {
        const string EmptyObject = "{}";
        const string Json = $$"""{"Signature":"Count","GetterContract":{{EmptyObject}}}""";

        PropertyContract Instance = Sample.Deserialize<PropertyContract>(Json);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.GetterContract, Is.EqualTo(MemberContract.Empty));
        Assert.That(Instance.SetterContract, Is.Null);
    }

    [Test]
    public void TestDeserializeUnnamedInheritDoc()
    {
        const string EmptyObject = "{}";
        const string Json = $$"""{"InheritDoc":{{EmptyObject}}}""";

        PropertyContract Instance = Sample.Deserialize<PropertyContract>(Json);

        Assert.That(Instance.InheritDoc, Is.EqualTo(FullMemberName.Empty));
    }

    [Test]
    public void TestDeserializeMissing()
    {
        PropertyContract Instance = Sample.Deserialize<PropertyContract>("{}");

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Signature, Is.Empty);
        Assert.That(Instance.InheritDoc, Is.Null);
        Assert.That(Instance.GetterContract, Is.Null);
        Assert.That(Instance.SetterContract, Is.Null);
    }

    [Test]
    public void TestDeserializeNull()
    {
        const string Null = "null";
        const string Json = $$"""{"Signature":{{Null}},"InheritDoc":{{Null}},"GetterContract":{{Null}},"SetterContract":{{Null}}}""";

        PropertyContract Instance = Sample.Deserialize<PropertyContract>(Json);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Signature, Is.Empty);
        Assert.That(Instance.InheritDoc, Is.Null);
        Assert.That(Instance.GetterContract, Is.Null);
        Assert.That(Instance.SetterContract, Is.Null);
    }

    [Test]
    public void TestEmpty()
    {
        PropertyContract Instance = PropertyContract.Empty;

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Signature, Is.Empty);
        Assert.That(Instance.InheritDoc, Is.Null);
        Assert.That(Instance.GetterContract, Is.Null);
        Assert.That(Instance.SetterContract, Is.Null);
        Assert.That(PropertyContract.Empty, Is.SameAs(Instance));
    }

    [Test]
    public void TestEmptyEqualsDeserializedEmptyObject()
    {
        PropertyContract Instance = Sample.Deserialize<PropertyContract>("{}");

        Assert.That(PropertyContract.Empty, Is.EqualTo(Instance));
    }
}

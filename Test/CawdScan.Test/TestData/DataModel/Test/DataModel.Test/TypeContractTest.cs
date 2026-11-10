namespace CSharpV.Models.Test;

using System;
using System.Text.Json;
using NUnit.Framework;

[TestFixture]
internal class TypeContractTest
{
    [Test]
    public void TestMembers()
    {
        const string Signature = "System.Collections.Generic.List`1";
        Invariant Invariant = Sample.CreateInvariant();
        MethodContract Method = Sample.CreateMethodContract();
        PropertyContract Property = Sample.CreatePropertyContract();
        TypeContract Instance = new(Signature, [Invariant], [Method], [Property]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Signature, Is.EqualTo(Signature));
        Assert.That(Instance.Invariants, Has.Length.EqualTo(1));
        Assert.That(Instance.Invariants[0], Is.SameAs(Invariant));
        Assert.That(Instance.Methods, Has.Length.EqualTo(1));
        Assert.That(Instance.Methods[0], Is.SameAs(Method));
        Assert.That(Instance.Properties, Has.Length.EqualTo(1));
        Assert.That(Instance.Properties[0], Is.SameAs(Property));
    }

    [Test]
    public void TestNoValidation()
    {
        TypeContract Instance = new(string.Empty, [], [], []);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Signature, Is.Empty);
        Assert.That(Instance.Invariants, Is.Empty);
        Assert.That(Instance.Methods, Is.Empty);
        Assert.That(Instance.Properties, Is.Empty);
    }

    [Test]
    public void TestDuplicates()
    {
        Invariant Invariant = Sample.CreateInvariant();
        MethodContract Method = Sample.CreateMethodContract();
        PropertyContract Property = Sample.CreatePropertyContract();
        TypeContract Instance = new("System.Int32", [Invariant, Invariant], [Method, Method], [Property, Property]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Invariants, Has.Length.EqualTo(2));
        Assert.That(Instance.Methods, Has.Length.EqualTo(2));
        Assert.That(Instance.Properties, Has.Length.EqualTo(2));
    }

    [Test]
    public void TestDefaultCollections()
    {
        TypeContract Instance = new("System.Int32", Invariants: default, Methods: default, Properties: default);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Invariants.IsDefault, Is.False);
        Assert.That(Instance.Invariants, Is.Empty);
        Assert.That(Instance.Methods.IsDefault, Is.False);
        Assert.That(Instance.Methods, Is.Empty);
        Assert.That(Instance.Properties.IsDefault, Is.False);
        Assert.That(Instance.Properties, Is.Empty);
    }

    [Test]
    public void TestDefaultInvariantsInCopy()
    {
        TypeContract Copy = Sample.CreateTypeContract() with { Invariants = default };

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Copy.Invariants.IsDefault, Is.False);
        Assert.That(Copy.Invariants, Is.Empty);
    }

    [Test]
    public void TestDefaultMethodsInCopy()
    {
        TypeContract Copy = Sample.CreateTypeContract() with { Methods = default };

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Copy.Methods.IsDefault, Is.False);
        Assert.That(Copy.Methods, Is.Empty);
    }

    [Test]
    public void TestDefaultPropertiesInCopy()
    {
        TypeContract Copy = Sample.CreateTypeContract() with { Properties = default };

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Copy.Properties.IsDefault, Is.False);
        Assert.That(Copy.Properties, Is.Empty);
    }

    [Test]
    public void TestCollectionsInCopy()
    {
        Invariant Invariant = Sample.CreateInvariant("Capacity >= Count");
        MethodContract Method = Sample.CreateMethodContract("ToString");
        PropertyContract Property = Sample.CreatePropertyContract("Count");
        TypeContract Copy = Sample.CreateTypeContract() with { Invariants = [Invariant], Methods = [Method], Properties = [Property] };

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Copy.Invariants, Has.Length.EqualTo(1));
        Assert.That(Copy.Invariants[0], Is.SameAs(Invariant));
        Assert.That(Copy.Methods, Has.Length.EqualTo(1));
        Assert.That(Copy.Methods[0], Is.SameAs(Method));
        Assert.That(Copy.Properties, Has.Length.EqualTo(1));
        Assert.That(Copy.Properties[0], Is.SameAs(Property));
    }

    [Test]
    public void TestEqual()
    {
        TypeContract First = Sample.CreateTypeContract();
        TypeContract Second = Sample.CreateTypeContract();

        Assert.That(First, Is.EqualTo(Second));
    }

    [Test]
    public void TestEqualEmpty()
    {
        TypeContract First = new("System.Int32", [], [], []);
        TypeContract Second = new("System.Int32", [], [], []);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(First, Is.EqualTo(Second));
        Assert.That(First.GetHashCode(), Is.EqualTo(Second.GetHashCode()));
    }

    [Test]
    public void TestHashCode()
    {
        TypeContract First = Sample.CreateTypeContract();
        TypeContract Second = Sample.CreateTypeContract();

        Assert.That(First.GetHashCode(), Is.EqualTo(Second.GetHashCode()));
    }

    [Test]
    public void TestHashCodeOfDifferentInvariants()
    {
        TypeContract Instance = Sample.CreateTypeContract() with { Invariants = [Sample.CreateInvariant("Count >= 0")] };
        TypeContract Other = Instance with { Invariants = [Sample.CreateInvariant("Capacity >= Count")] };

        Assert.That(Instance.GetHashCode(), Is.Not.EqualTo(Other.GetHashCode()));
    }

    [Test]
    public void TestHashCodeOfDifferentMethods()
    {
        TypeContract Instance = Sample.CreateTypeContract() with { Methods = [Sample.CreateMethodContract("Parse(System.String)")] };
        TypeContract Other = Instance with { Methods = [Sample.CreateMethodContract("ToString")] };

        Assert.That(Instance.GetHashCode(), Is.Not.EqualTo(Other.GetHashCode()));
    }

    [Test]
    public void TestHashCodeOfDifferentProperties()
    {
        TypeContract Instance = Sample.CreateTypeContract() with { Properties = [Sample.CreatePropertyContract("Item(System.Int32)")] };
        TypeContract Other = Instance with { Properties = [Sample.CreatePropertyContract("Count")] };

        Assert.That(Instance.GetHashCode(), Is.Not.EqualTo(Other.GetHashCode()));
    }

    [Test]
    public void TestNotEqualInvariants()
    {
        Invariant First = Sample.CreateInvariant("Count >= 0");
        Invariant Second = Sample.CreateInvariant("Capacity >= Count");
        TypeContract Instance = new("System.Int32", [First, Second], [], []);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance, Is.Not.EqualTo(new TypeContract("System.Int32", [First, First], [], [])));
        Assert.That(Instance, Is.Not.EqualTo(new TypeContract("System.Int32", [Second, First], [], [])));
        Assert.That(Instance, Is.Not.EqualTo(new TypeContract("System.Int32", [First], [], [])));
        Assert.That(Instance, Is.Not.EqualTo(new TypeContract("System.Int32", [], [], [])));
    }

    [Test]
    public void TestNotEqualMethods()
    {
        MethodContract First = Sample.CreateMethodContract("Parse(System.String)");
        MethodContract Second = Sample.CreateMethodContract("ToString");
        TypeContract Instance = new("System.Int32", [], [First, Second], []);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance, Is.Not.EqualTo(new TypeContract("System.Int64", [], [First, Second], [])));
        Assert.That(Instance, Is.Not.EqualTo(new TypeContract("System.Int32", [], [First, First], [])));
        Assert.That(Instance, Is.Not.EqualTo(new TypeContract("System.Int32", [], [Second, First], [])));
        Assert.That(Instance, Is.Not.EqualTo(new TypeContract("System.Int32", [], [First], [])));
        Assert.That(Instance, Is.Not.EqualTo(new TypeContract("System.Int32", [], [], [])));
    }

    [Test]
    public void TestNotEqualProperties()
    {
        PropertyContract First = Sample.CreatePropertyContract("Item(System.Int32)");
        PropertyContract Second = Sample.CreatePropertyContract("Count");
        TypeContract Instance = new("System.Int32", [], [], [First, Second]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance, Is.Not.EqualTo(new TypeContract("System.Int32", [], [], [First, First])));
        Assert.That(Instance, Is.Not.EqualTo(new TypeContract("System.Int32", [], [], [Second, First])));
        Assert.That(Instance, Is.Not.EqualTo(new TypeContract("System.Int32", [], [], [First])));
        Assert.That(Instance, Is.Not.EqualTo(new TypeContract("System.Int32", [], [], [])));
    }

    [Test]
    public void TestNotEqualToNullOrOtherType()
    {
        TypeContract Instance = Sample.CreateTypeContract();
        object OtherType = Sample.CreateNamespaceContract();
        // NUnit does not call Equals when one side is null, so the method is called directly.
        bool IsEqualToNull = Instance.Equals(Sample.CreateNull<TypeContract>());

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance, Is.Not.EqualTo(OtherType));
        Assert.That(IsEqualToNull, Is.False);
    }

    [Test]
    public void TestCopy()
    {
        const string OtherSignature = "System.Int64";
        TypeContract Instance = Sample.CreateTypeContract();
        TypeContract Copy = Instance with { Signature = OtherSignature };

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Copy.Signature, Is.EqualTo(OtherSignature));
        Assert.That(Copy.Invariants, Is.EqualTo(Instance.Invariants));
        Assert.That(Copy.Methods, Is.EqualTo(Instance.Methods));
        Assert.That(Copy.Properties, Is.EqualTo(Instance.Properties));
        Assert.That(Instance.Signature, Is.EqualTo(Sample.TypeSignature));
    }

    [Test]
    public void TestDeserialize()
    {
        const string Signature = "System.Collections.Generic.List`1";
        const string EmptyObject = "{}";
        const string Json = $$"""{"Signature":"{{Signature}}","Invariants":[{{EmptyObject}}],"Methods":[{{EmptyObject}},{{EmptyObject}}],"Properties":[{{EmptyObject}},{{EmptyObject}},{{EmptyObject}}]}""";

        TypeContract Instance = Sample.Deserialize<TypeContract>(Json);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Signature, Is.EqualTo(Signature));
        Assert.That(Instance.Invariants, Has.Length.EqualTo(1));
        Assert.That(Instance.Methods, Has.Length.EqualTo(2));
        Assert.That(Instance.Properties, Has.Length.EqualTo(3));
    }

    [Test]
    public void TestDeserializeVersion3()
    {
        const string Signature = "System.Collections.Generic.List`1";
        const string EmptyObject = "{}";
        const string Json = $$"""{"Signature":"{{Signature}}","Methods":[{{EmptyObject}}],"Properties":[{{EmptyObject}}]}""";

        TypeContract Instance = Sample.Deserialize<TypeContract>(Json);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Signature, Is.EqualTo(Signature));
        Assert.That(Instance.Invariants.IsDefault, Is.False);
        Assert.That(Instance.Invariants, Is.Empty);
        Assert.That(Instance.Methods, Has.Length.EqualTo(1));
        Assert.That(Instance.Properties, Has.Length.EqualTo(1));
    }

    [Test]
    public void TestDeserializeMissing()
    {
        TypeContract Instance = Sample.Deserialize<TypeContract>("{}");

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Signature, Is.Empty);
        Assert.That(Instance.Invariants.IsDefault, Is.False);
        Assert.That(Instance.Invariants, Is.Empty);
        Assert.That(Instance.Methods.IsDefault, Is.False);
        Assert.That(Instance.Methods, Is.Empty);
        Assert.That(Instance.Properties.IsDefault, Is.False);
        Assert.That(Instance.Properties, Is.Empty);
    }

    [Test]
    public void TestDeserializeNull()
    {
        const string Null = "null";
        const string Json = $$"""{"Signature":{{Null}}}""";

        TypeContract Instance = Sample.Deserialize<TypeContract>(Json);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Signature, Is.Empty);
        Assert.That(Instance.Invariants.IsDefault, Is.False);
        Assert.That(Instance.Invariants, Is.Empty);
        Assert.That(Instance.Methods.IsDefault, Is.False);
        Assert.That(Instance.Methods, Is.Empty);
        Assert.That(Instance.Properties.IsDefault, Is.False);
        Assert.That(Instance.Properties, Is.Empty);
    }

    [Test]
    public void TestDeserializeNullCollection()
    {
        const string Null = "null";
        const string NullInvariants = $$"""{"Signature":"System.Int32","Invariants":{{Null}}}""";
        const string NullMethods = $$"""{"Signature":"System.Int32","Methods":{{Null}}}""";
        const string NullProperties = $$"""{"Signature":"System.Int32","Properties":{{Null}}}""";

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(() => Sample.Deserialize<TypeContract>(NullInvariants), Throws.TypeOf<JsonException>());
        Assert.That(() => Sample.Deserialize<TypeContract>(NullMethods), Throws.TypeOf<JsonException>());
        Assert.That(() => Sample.Deserialize<TypeContract>(NullProperties), Throws.TypeOf<JsonException>());
    }

    [Test]
    public void TestEmpty()
    {
        TypeContract Instance = TypeContract.Empty;

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Signature, Is.Empty);
        Assert.That(Instance.Invariants.IsDefault, Is.False);
        Assert.That(Instance.Invariants, Is.Empty);
        Assert.That(Instance.Methods.IsDefault, Is.False);
        Assert.That(Instance.Methods, Is.Empty);
        Assert.That(Instance.Properties.IsDefault, Is.False);
        Assert.That(Instance.Properties, Is.Empty);
        Assert.That(TypeContract.Empty, Is.SameAs(Instance));
    }

    [Test]
    public void TestEmptyEqualsDeserializedEmptyObject()
    {
        TypeContract Instance = Sample.Deserialize<TypeContract>("{}");

        Assert.That(TypeContract.Empty, Is.EqualTo(Instance));
    }
}

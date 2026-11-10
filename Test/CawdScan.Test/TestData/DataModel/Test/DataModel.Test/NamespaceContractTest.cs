namespace CSharpV.Models.Test;

using System;
using System.Text.Json;
using NUnit.Framework;

[TestFixture]
internal class NamespaceContractTest
{
    [Test]
    public void TestMembers()
    {
        const string Namespace = "System.Collections.Generic";
        TypeContract Type = Sample.CreateTypeContract();
        NamespaceContract Instance = new(Namespace, [Type]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Namespace, Is.EqualTo(Namespace));
        Assert.That(Instance.Types, Has.Length.EqualTo(1));
        Assert.That(Instance.Types[0], Is.SameAs(Type));
    }

    [Test]
    public void TestNoValidation()
    {
        NamespaceContract Instance = new(string.Empty, []);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Namespace, Is.Empty);
        Assert.That(Instance.Types, Is.Empty);
    }

    [Test]
    public void TestDuplicates()
    {
        TypeContract Type = Sample.CreateTypeContract();
        NamespaceContract Instance = new("System", [Type, Type]);

        Assert.That(Instance.Types, Has.Length.EqualTo(2));
    }

    [Test]
    public void TestDefaultCollection()
    {
        NamespaceContract Instance = new("System", Types: default);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Types.IsDefault, Is.False);
        Assert.That(Instance.Types, Is.Empty);
    }

    [Test]
    public void TestDefaultCollectionInCopy()
    {
        NamespaceContract Copy = Sample.CreateNamespaceContract() with { Types = default };

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Copy.Types.IsDefault, Is.False);
        Assert.That(Copy.Types, Is.Empty);
    }

    [Test]
    public void TestCollectionInCopy()
    {
        TypeContract Type = Sample.CreateTypeContract("System.Int64");
        NamespaceContract Copy = Sample.CreateNamespaceContract() with { Types = [Type] };

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Copy.Types, Has.Length.EqualTo(1));
        Assert.That(Copy.Types[0], Is.SameAs(Type));
    }

    [Test]
    public void TestEqual()
    {
        NamespaceContract First = Sample.CreateNamespaceContract();
        NamespaceContract Second = Sample.CreateNamespaceContract();

        Assert.That(First, Is.EqualTo(Second));
    }

    [Test]
    public void TestEqualEmpty()
    {
        NamespaceContract First = new("System", []);
        NamespaceContract Second = new("System", []);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(First, Is.EqualTo(Second));
        Assert.That(First.GetHashCode(), Is.EqualTo(Second.GetHashCode()));
    }

    [Test]
    public void TestHashCode()
    {
        NamespaceContract First = Sample.CreateNamespaceContract();
        NamespaceContract Second = Sample.CreateNamespaceContract();

        Assert.That(First.GetHashCode(), Is.EqualTo(Second.GetHashCode()));
    }

    [Test]
    public void TestHashCodeOfDifferentItems()
    {
        NamespaceContract Instance = Sample.CreateNamespaceContract() with { Types = [Sample.CreateTypeContract("System.Int32")] };
        NamespaceContract Other = Instance with { Types = [Sample.CreateTypeContract("System.Int64")] };

        Assert.That(Instance.GetHashCode(), Is.Not.EqualTo(Other.GetHashCode()));
    }

    [Test]
    public void TestHashCodeOfReorderedItems()
    {
        TypeContract First = Sample.CreateTypeContract("System.Int32");
        TypeContract Second = Sample.CreateTypeContract("System.Int64");
        NamespaceContract Instance = Sample.CreateNamespaceContract() with { Types = [First, Second] };
        NamespaceContract Other = Instance with { Types = [Second, First] };

        Assert.That(Instance.GetHashCode(), Is.Not.EqualTo(Other.GetHashCode()));
    }

    [Test]
    public void TestHashCodeOfEmptyAndNotEmpty()
    {
        NamespaceContract Instance = Sample.CreateNamespaceContract() with { Types = [] };
        NamespaceContract Other = Instance with { Types = [Sample.CreateTypeContract()] };

        Assert.That(Instance.GetHashCode(), Is.Not.EqualTo(Other.GetHashCode()));
    }

    [Test]
    public void TestNotEqual()
    {
        TypeContract First = Sample.CreateTypeContract("System.Int32");
        TypeContract Second = Sample.CreateTypeContract("System.Int64");
        NamespaceContract Instance = new("System", [First, Second]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance, Is.Not.EqualTo(new NamespaceContract("System.Text", [First, Second])));
        Assert.That(Instance, Is.Not.EqualTo(new NamespaceContract("System", [First, First])));
        Assert.That(Instance, Is.Not.EqualTo(new NamespaceContract("System", [Second, First])));
        Assert.That(Instance, Is.Not.EqualTo(new NamespaceContract("System", [First])));
        Assert.That(Instance, Is.Not.EqualTo(new NamespaceContract("System", [])));
    }

    [Test]
    public void TestNotEqualToNullOrOtherType()
    {
        NamespaceContract Instance = Sample.CreateNamespaceContract();
        object OtherType = Sample.CreateAssemblyContract();
        // NUnit does not call Equals when one side is null, so the method is called directly.
        bool IsEqualToNull = Instance.Equals(Sample.CreateNull<NamespaceContract>());

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance, Is.Not.EqualTo(OtherType));
        Assert.That(IsEqualToNull, Is.False);
    }

    [Test]
    public void TestCopy()
    {
        const string OtherNamespace = "System.Text";
        NamespaceContract Instance = Sample.CreateNamespaceContract();
        NamespaceContract Copy = Instance with { Namespace = OtherNamespace };

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Copy.Namespace, Is.EqualTo(OtherNamespace));
        Assert.That(Copy.Types, Is.EqualTo(Instance.Types));
        Assert.That(Instance.Namespace, Is.EqualTo(Sample.Namespace));
    }

    [Test]
    public void TestDeserialize()
    {
        const string Namespace = "System.Collections.Generic";
        const string Json = $$"""{"Namespace":"{{Namespace}}","Types":[{},{}]}""";

        NamespaceContract Instance = Sample.Deserialize<NamespaceContract>(Json);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Namespace, Is.EqualTo(Namespace));
        Assert.That(Instance.Types, Has.Length.EqualTo(2));
    }

    [Test]
    public void TestDeserializeMissing()
    {
        NamespaceContract Instance = Sample.Deserialize<NamespaceContract>("{}");

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Namespace, Is.Empty);
        Assert.That(Instance.Types.IsDefault, Is.False);
        Assert.That(Instance.Types, Is.Empty);
    }

    [Test]
    public void TestDeserializeNull()
    {
        const string Null = "null";
        const string Json = $$"""{"Namespace":{{Null}}}""";

        NamespaceContract Instance = Sample.Deserialize<NamespaceContract>(Json);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Namespace, Is.Empty);
        Assert.That(Instance.Types.IsDefault, Is.False);
        Assert.That(Instance.Types, Is.Empty);
    }

    [Test]
    public void TestDeserializeNullCollection()
    {
        const string Null = "null";
        const string Json = $$"""{"Namespace":"System","Types":{{Null}}}""";

        Assert.That(() => Sample.Deserialize<NamespaceContract>(Json), Throws.TypeOf<JsonException>());
    }

    [Test]
    public void TestEmpty()
    {
        NamespaceContract Instance = NamespaceContract.Empty;

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Namespace, Is.Empty);
        Assert.That(Instance.Types.IsDefault, Is.False);
        Assert.That(Instance.Types, Is.Empty);
        Assert.That(NamespaceContract.Empty, Is.SameAs(Instance));
    }

    [Test]
    public void TestEmptyEqualsDeserializedEmptyObject()
    {
        NamespaceContract Instance = Sample.Deserialize<NamespaceContract>("{}");

        Assert.That(NamespaceContract.Empty, Is.EqualTo(Instance));
    }
}

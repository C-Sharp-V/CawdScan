namespace CSharpV.Models.Test;

using System;
using System.Text.Json;
using NUnit.Framework;

[TestFixture]
internal class AssemblyContractTest
{
    [Test]
    public void TestMembers()
    {
        const string Hash = "0123456789ABCDEF";
        const string Name = "System.Runtime";
        const string Version = "10.0.0.0";

        NamespaceContract Namespace = Sample.CreateNamespaceContract();
        AssemblyContract Instance = new(Hash, Name, Version, [Namespace]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Hash, Is.EqualTo(Hash));
        Assert.That(Instance.Name, Is.EqualTo(Name));
        Assert.That(Instance.Version, Is.EqualTo(Version));
        Assert.That(Instance.Namespaces, Has.Length.EqualTo(1));
        Assert.That(Instance.Namespaces[0], Is.SameAs(Namespace));
    }

    [Test]
    public void TestNoValidation()
    {
        AssemblyContract Instance = new(string.Empty, string.Empty, string.Empty, []);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Hash, Is.Empty);
        Assert.That(Instance.Name, Is.Empty);
        Assert.That(Instance.Version, Is.Empty);
        Assert.That(Instance.Namespaces, Is.Empty);
    }

    [Test]
    public void TestDuplicates()
    {
        NamespaceContract Namespace = Sample.CreateNamespaceContract();
        AssemblyContract Instance = new("0123456789ABCDEF", "System.Runtime", "10.0.0.0", [Namespace, Namespace]);

        Assert.That(Instance.Namespaces, Has.Length.EqualTo(2));
    }

    [Test]
    public void TestDefaultCollection()
    {
        AssemblyContract Instance = new("0123456789ABCDEF", "System.Runtime", "10.0.0.0", Namespaces: default);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Namespaces.IsDefault, Is.False);
        Assert.That(Instance.Namespaces, Is.Empty);
    }

    [Test]
    public void TestDefaultCollectionInCopy()
    {
        AssemblyContract Copy = Sample.CreateAssemblyContract() with { Namespaces = default };

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Copy.Namespaces.IsDefault, Is.False);
        Assert.That(Copy.Namespaces, Is.Empty);
    }

    [Test]
    public void TestCollectionInCopy()
    {
        NamespaceContract Namespace = Sample.CreateNamespaceContract("System.Text");
        AssemblyContract Copy = Sample.CreateAssemblyContract() with { Namespaces = [Namespace] };

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Copy.Namespaces, Has.Length.EqualTo(1));
        Assert.That(Copy.Namespaces[0], Is.SameAs(Namespace));
    }

    [Test]
    public void TestEqual()
    {
        AssemblyContract First = Sample.CreateAssemblyContract();
        AssemblyContract Second = Sample.CreateAssemblyContract();

        Assert.That(First, Is.EqualTo(Second));
    }

    [Test]
    public void TestEqualEmpty()
    {
        AssemblyContract First = new("0123456789ABCDEF", "System.Runtime", "10.0.0.0", []);
        AssemblyContract Second = new("0123456789ABCDEF", "System.Runtime", "10.0.0.0", []);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(First, Is.EqualTo(Second));
        Assert.That(First.GetHashCode(), Is.EqualTo(Second.GetHashCode()));
    }

    [Test]
    public void TestHashCode()
    {
        AssemblyContract First = Sample.CreateAssemblyContract();
        AssemblyContract Second = Sample.CreateAssemblyContract();

        Assert.That(First.GetHashCode(), Is.EqualTo(Second.GetHashCode()));
    }

    [Test]
    public void TestHashCodeOfDifferentItems()
    {
        AssemblyContract Instance = Sample.CreateAssemblyContract() with { Namespaces = [Sample.CreateNamespaceContract("System")] };
        AssemblyContract Other = Instance with { Namespaces = [Sample.CreateNamespaceContract("System.Text")] };

        Assert.That(Instance.GetHashCode(), Is.Not.EqualTo(Other.GetHashCode()));
    }

    [Test]
    public void TestNotEqual()
    {
        NamespaceContract First = Sample.CreateNamespaceContract("System");
        NamespaceContract Second = Sample.CreateNamespaceContract("System.Text");
        AssemblyContract Instance = new("0123456789ABCDEF", "System.Runtime", "10.0.0.0", [First, Second]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance, Is.Not.EqualTo(Instance with { Hash = string.Empty }));
        Assert.That(Instance, Is.Not.EqualTo(Instance with { Name = "System.Text.Json" }));
        Assert.That(Instance, Is.Not.EqualTo(Instance with { Version = "9.0.0.0" }));
        Assert.That(Instance, Is.Not.EqualTo(Instance with { Namespaces = [First, First] }));
        Assert.That(Instance, Is.Not.EqualTo(Instance with { Namespaces = [Second, First] }));
        Assert.That(Instance, Is.Not.EqualTo(Instance with { Namespaces = [First] }));
        Assert.That(Instance, Is.Not.EqualTo(Instance with { Namespaces = [] }));
    }

    [Test]
    public void TestNotEqualToNullOrOtherType()
    {
        AssemblyContract Instance = Sample.CreateAssemblyContract();
        object OtherType = Sample.CreateNamespaceContract();
        // NUnit does not call Equals when one side is null, so the method is called directly.
        bool IsEqualToNull = Instance.Equals(Sample.CreateNull<AssemblyContract>());

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance, Is.Not.EqualTo(OtherType));
        Assert.That(IsEqualToNull, Is.False);
    }

    [Test]
    public void TestCopy()
    {
        const string OtherName = "System.Text.Json";
        AssemblyContract Instance = Sample.CreateAssemblyContract();
        AssemblyContract Copy = Instance with { Name = OtherName };

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Copy.Hash, Is.EqualTo(Instance.Hash));
        Assert.That(Copy.Name, Is.EqualTo(OtherName));
        Assert.That(Copy.Version, Is.EqualTo(Instance.Version));
        Assert.That(Copy.Namespaces, Is.EqualTo(Instance.Namespaces));
        Assert.That(Instance.Name, Is.EqualTo(Sample.AssemblyName));
    }

    [Test]
    public void TestDeserialize()
    {
        const string Hash = "0123456789ABCDEF";
        const string Name = "System.Runtime";
        const string Version = "10.0.0.0";
        const string Json = $$"""{"Hash":"{{Hash}}","Name":"{{Name}}","Version":"{{Version}}","Namespaces":[{},{}]}""";

        AssemblyContract Instance = Sample.Deserialize<AssemblyContract>(Json);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Hash, Is.EqualTo(Hash));
        Assert.That(Instance.Name, Is.EqualTo(Name));
        Assert.That(Instance.Version, Is.EqualTo(Version));
        Assert.That(Instance.Namespaces, Has.Length.EqualTo(2));
    }

    [Test]
    public void TestDeserializeMissing()
    {
        AssemblyContract Instance = Sample.Deserialize<AssemblyContract>("{}");

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Hash, Is.Empty);
        Assert.That(Instance.Name, Is.Empty);
        Assert.That(Instance.Version, Is.Empty);
        Assert.That(Instance.Namespaces.IsDefault, Is.False);
        Assert.That(Instance.Namespaces, Is.Empty);
    }

    [Test]
    public void TestDeserializeNull()
    {
        const string Null = "null";
        const string Json = $$"""{"Hash":{{Null}},"Name":{{Null}},"Version":{{Null}}}""";

        AssemblyContract Instance = Sample.Deserialize<AssemblyContract>(Json);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Hash, Is.Empty);
        Assert.That(Instance.Name, Is.Empty);
        Assert.That(Instance.Version, Is.Empty);
        Assert.That(Instance.Namespaces.IsDefault, Is.False);
        Assert.That(Instance.Namespaces, Is.Empty);
    }

    [Test]
    public void TestDeserializeNullCollection()
    {
        const string Null = "null";
        const string Json = $$"""{"Hash":"0123456789ABCDEF","Namespaces":{{Null}}}""";

        Assert.That(() => Sample.Deserialize<AssemblyContract>(Json), Throws.TypeOf<JsonException>());
    }

    [Test]
    public void TestDeserializeTree()
    {
        AssemblyContract Instance = Sample.CreateAssemblyContract();
        string Json = JsonSerializer.Serialize(Instance, Sample.ReflectionOptions);
        AssemblyContract Copy = Sample.Deserialize<AssemblyContract>(Json);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Copy, Is.Not.SameAs(Instance));
        Assert.That(Copy, Is.EqualTo(Instance));
    }

    [Test]
    public void TestDeserializeWithContext()
    {
        const string EmptyObject = "{}";
        const string Json = $$$"""{"Namespaces":[{"Types":[{"Methods":[{"Contract":{"Preconditions":[{{{EmptyObject}}}],"Postconditions":[{{{EmptyObject}}}],"Exceptions":[{{{EmptyObject}}}]}}],"Properties":[{"GetterContract":{{{EmptyObject}}}}]}]}]}""";

        AssemblyContract Instance = Sample.DeserializeWithContext(Json, DataModelJsonContext.Default.AssemblyContract);
        MethodContract Method = Instance.Namespaces[0].Types[0].Methods[0];
        PropertyContract Property = Instance.Namespaces[0].Types[0].Properties[0];

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Hash, Is.Empty);
        Assert.That(Instance.Namespaces[0].Namespace, Is.Empty);
        Assert.That(Instance.Namespaces[0].Types[0].Signature, Is.Empty);
        Assert.That(Method.Signature, Is.Empty);
        Assert.That(Method.InheritDoc, Is.Null);
        Assert.That(Method.Contract.Preconditions[0].Condition, Is.Empty);
        Assert.That(Method.Contract.Preconditions[0].Exception, Is.EqualTo(new FullTypeName(string.Empty, string.Empty)));
        Assert.That(Method.Contract.Postconditions[0].Condition, Is.Empty);
        Assert.That(Method.Contract.Exceptions[0].TypeName, Is.Empty);
        Assert.That(Method.Contract.NoThrow, Is.False);
        Assert.That(Property.Signature, Is.Empty);
        Assert.That(Property.GetterContract, Is.EqualTo(MemberContract.Empty));
        Assert.That(Property.SetterContract, Is.Null);
    }

    [Test]
    public void TestDeserializeTreeWithContext()
    {
        AssemblyContract Instance = Sample.CreateAssemblyContract();
        string Json = JsonSerializer.Serialize(Instance, Sample.ReflectionOptions);
        AssemblyContract Copy = Sample.DeserializeWithContext(Json, DataModelJsonContext.Default.AssemblyContract);

        Assert.That(Copy, Is.EqualTo(Instance));
    }

    [Test]
    public void TestEmpty()
    {
        AssemblyContract Instance = AssemblyContract.Empty;

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Instance.Hash, Is.Empty);
        Assert.That(Instance.Name, Is.Empty);
        Assert.That(Instance.Version, Is.Empty);
        Assert.That(Instance.Namespaces.IsDefault, Is.False);
        Assert.That(Instance.Namespaces, Is.Empty);
        Assert.That(AssemblyContract.Empty, Is.SameAs(Instance));
    }

    [Test]
    public void TestEmptyEqualsDeserializedEmptyObject()
    {
        AssemblyContract Instance = Sample.Deserialize<AssemblyContract>("{}");

        Assert.That(AssemblyContract.Empty, Is.EqualTo(Instance));
    }
}

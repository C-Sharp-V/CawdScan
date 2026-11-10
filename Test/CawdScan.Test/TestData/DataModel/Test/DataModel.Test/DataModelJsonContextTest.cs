namespace CSharpV.Models.Test;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using NUnit.Framework;

[TestFixture]
internal class DataModelJsonContextTest
{
    [Test]
    public void TestCoversAllClasses()
    {
        List<Type> ClassList = [.. typeof(AssemblyContract).Assembly.GetExportedTypes()];

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(ClassList, Is.Not.Empty);

        foreach (Type Item in ClassList)
            Assert.That(DataModelJsonContext.Default.GetTypeInfo(Item), Is.Not.Null, Item.Name);
    }

    [Test]
    public void TestSeparateAssembly()
    {
        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(typeof(DataModelJsonContext).Assembly, Is.Not.EqualTo(typeof(AssemblyContract).Assembly));
        Assert.That(typeof(DataModelJsonContext).Assembly.GetExportedTypes(), Is.EqualTo([typeof(DataModelJsonContext)]));
        Assert.That(typeof(AssemblyContract).Assembly.GetExportedTypes().Where(p => p.IsAssignableTo(typeof(JsonSerializerContext))), Is.Empty);
    }

    [Test]
    public void TestReflectionWithoutContext()
    {
        const string Null = "null";
        const string NullSourceJson = $$"""{"Source":{{Null}}}""";
        const string NamedSourceJson = $$"""{"Source":"{{nameof(ConditionSource.Declared)}}"}""";

        string Json = JsonSerializer.Serialize(Sample.CreatePrecondition());
        using JsonDocument Document = JsonDocument.Parse(Json);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Document.RootElement.GetProperty(nameof(Precondition.Source)).GetInt32(), Is.EqualTo((int)ConditionSource.Declared));
        Assert.That(() => JsonSerializer.Deserialize<Precondition>(NullSourceJson), Throws.TypeOf<JsonException>());
        Assert.That(() => JsonSerializer.Deserialize<Precondition>(NamedSourceJson), Throws.TypeOf<JsonException>());
    }

    [Test]
    public void TestRoundTrip()
    {
        MethodContract InheritingMethod = CreateInheritingMethodContract();
        MethodContract UnnamedInheritingMethod = InheritingMethod with { InheritDoc = FullMemberName.Empty };
        PropertyContract GetOnlyProperty = Sample.CreatePropertyContract() with { SetterContract = null };

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(RoundTrip(Sample.CreateFullTypeName(), DataModelJsonContext.Default.FullTypeName), Is.EqualTo(Sample.CreateFullTypeName()));
        Assert.That(RoundTrip(Sample.CreateFullMemberName(), DataModelJsonContext.Default.FullMemberName), Is.EqualTo(Sample.CreateFullMemberName()));
        Assert.That(RoundTrip(Sample.CreatePrecondition(), DataModelJsonContext.Default.Precondition), Is.EqualTo(Sample.CreatePrecondition()));
        Assert.That(RoundTrip(Sample.CreatePostcondition(), DataModelJsonContext.Default.Postcondition), Is.EqualTo(Sample.CreatePostcondition()));
        Assert.That(RoundTrip(Sample.CreateInvariant(), DataModelJsonContext.Default.Invariant), Is.EqualTo(Sample.CreateInvariant()));
        Assert.That(RoundTrip(Sample.CreateMemberContract(), DataModelJsonContext.Default.MemberContract), Is.EqualTo(Sample.CreateMemberContract()));
        Assert.That(RoundTrip(Sample.CreateMethodContract(), DataModelJsonContext.Default.MethodContract), Is.EqualTo(Sample.CreateMethodContract()));
        Assert.That(RoundTrip(InheritingMethod, DataModelJsonContext.Default.MethodContract), Is.EqualTo(InheritingMethod));
        Assert.That(RoundTrip(UnnamedInheritingMethod, DataModelJsonContext.Default.MethodContract), Is.EqualTo(UnnamedInheritingMethod));
        Assert.That(RoundTrip(Sample.CreatePropertyContract(), DataModelJsonContext.Default.PropertyContract), Is.EqualTo(Sample.CreatePropertyContract()));
        Assert.That(RoundTrip(GetOnlyProperty, DataModelJsonContext.Default.PropertyContract), Is.EqualTo(GetOnlyProperty));
        Assert.That(RoundTrip(Sample.CreateTypeContract(), DataModelJsonContext.Default.TypeContract), Is.EqualTo(Sample.CreateTypeContract()));
        Assert.That(RoundTrip(Sample.CreateNamespaceContract(), DataModelJsonContext.Default.NamespaceContract), Is.EqualTo(Sample.CreateNamespaceContract()));
        Assert.That(RoundTrip(Sample.CreateAssemblyContract(), DataModelJsonContext.Default.AssemblyContract), Is.EqualTo(Sample.CreateAssemblyContract()));
    }

    [Test]
    public void TestRoundTripEmpty()
    {
        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(RoundTrip(FullTypeName.Empty, DataModelJsonContext.Default.FullTypeName), Is.EqualTo(FullTypeName.Empty));
        Assert.That(RoundTrip(FullMemberName.Empty, DataModelJsonContext.Default.FullMemberName), Is.EqualTo(FullMemberName.Empty));
        Assert.That(RoundTrip(Precondition.Empty, DataModelJsonContext.Default.Precondition), Is.EqualTo(Precondition.Empty));
        Assert.That(RoundTrip(Postcondition.Empty, DataModelJsonContext.Default.Postcondition), Is.EqualTo(Postcondition.Empty));
        Assert.That(RoundTrip(Invariant.Empty, DataModelJsonContext.Default.Invariant), Is.EqualTo(Invariant.Empty));
        Assert.That(RoundTrip(MemberContract.Empty, DataModelJsonContext.Default.MemberContract), Is.EqualTo(MemberContract.Empty));
        Assert.That(RoundTrip(MethodContract.Empty, DataModelJsonContext.Default.MethodContract), Is.EqualTo(MethodContract.Empty));
        Assert.That(RoundTrip(PropertyContract.Empty, DataModelJsonContext.Default.PropertyContract), Is.EqualTo(PropertyContract.Empty));
        Assert.That(RoundTrip(TypeContract.Empty, DataModelJsonContext.Default.TypeContract), Is.EqualTo(TypeContract.Empty));
        Assert.That(RoundTrip(NamespaceContract.Empty, DataModelJsonContext.Default.NamespaceContract), Is.EqualTo(NamespaceContract.Empty));
        Assert.That(RoundTrip(AssemblyContract.Empty, DataModelJsonContext.Default.AssemblyContract), Is.EqualTo(AssemblyContract.Empty));
    }

    [Test]
    public void TestSerializeEmptyFormat()
    {
        string Json = JsonSerializer.Serialize(AssemblyContract.Empty, DataModelJsonContext.Default.AssemblyContract);
        using JsonDocument Document = JsonDocument.Parse(Json);
        List<string> PropertyNameList = [.. Document.RootElement.EnumerateObject().Select(p => p.Name)];

        Assert.That(PropertyNameList, Is.EquivalentTo([nameof(AssemblyContract.Hash),
                                                       nameof(AssemblyContract.Name),
                                                       nameof(AssemblyContract.Version),
                                                       nameof(AssemblyContract.Namespaces)]));
    }

    [Test]
    public void TestSameOutputAsReflection()
    {
        AssemblyContract Assembly = Sample.CreateAssemblyContract();
        MethodContract InheritingMethod = CreateInheritingMethodContract();

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(JsonSerializer.Serialize(Assembly, DataModelJsonContext.Default.AssemblyContract), Is.EqualTo(JsonSerializer.Serialize(Assembly, Sample.ReflectionOptions)));
        Assert.That(JsonSerializer.Serialize(InheritingMethod, DataModelJsonContext.Default.MethodContract), Is.EqualTo(JsonSerializer.Serialize(InheritingMethod, Sample.ReflectionOptions)));
    }

    [Test]
    public void TestSerializeFormat()
    {
        MethodContract Instance = Sample.CreateMethodContract();
        string Json = JsonSerializer.Serialize(Instance, DataModelJsonContext.Default.MethodContract);
        using JsonDocument Document = JsonDocument.Parse(Json);
        JsonElement Root = Document.RootElement;
        List<string> PropertyNameList = [.. Root.EnumerateObject().Select(p => p.Name)];
        JsonElement Contract = Root.GetProperty(nameof(MethodContract.Contract));
        List<string> ContractPropertyNameList = [.. Contract.EnumerateObject().Select(p => p.Name)];

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(PropertyNameList, Is.EquivalentTo([nameof(MethodContract.Signature),
                                                       nameof(MethodContract.InheritDoc),
                                                       nameof(MethodContract.Contract)]));
        Assert.That(Root.GetProperty(nameof(MethodContract.Signature)).GetString(), Is.EqualTo(Instance.Signature));
        Assert.That(ContractPropertyNameList, Is.EquivalentTo([nameof(MemberContract.Preconditions),
                                                               nameof(MemberContract.Postconditions),
                                                               nameof(MemberContract.Exceptions),
                                                               nameof(MemberContract.NoThrow)]));
        Assert.That(Contract.GetProperty(nameof(MemberContract.Preconditions)).ValueKind, Is.EqualTo(JsonValueKind.Array));
        Assert.That(Contract.GetProperty(nameof(MemberContract.Postconditions)).ValueKind, Is.EqualTo(JsonValueKind.Array));
        Assert.That(Contract.GetProperty(nameof(MemberContract.Exceptions)).ValueKind, Is.EqualTo(JsonValueKind.Array));
    }

    [Test]
    public void TestSerializePropertyFormat()
    {
        PropertyContract Instance = Sample.CreatePropertyContract() with { SetterContract = null };
        string Json = JsonSerializer.Serialize(Instance, DataModelJsonContext.Default.PropertyContract);
        using JsonDocument Document = JsonDocument.Parse(Json);
        JsonElement Root = Document.RootElement;
        List<string> PropertyNameList = [.. Root.EnumerateObject().Select(p => p.Name)];

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(PropertyNameList, Is.EquivalentTo([nameof(PropertyContract.Signature),
                                                       nameof(PropertyContract.InheritDoc),
                                                       nameof(PropertyContract.GetterContract),
                                                       nameof(PropertyContract.SetterContract)]));
        Assert.That(Root.GetProperty(nameof(PropertyContract.Signature)).GetString(), Is.EqualTo(Instance.Signature));
        Assert.That(Root.GetProperty(nameof(PropertyContract.GetterContract)).ValueKind, Is.EqualTo(JsonValueKind.Object));
        Assert.That(Root.GetProperty(nameof(PropertyContract.SetterContract)).ValueKind, Is.EqualTo(JsonValueKind.Null));
    }

    [Test]
    public void TestDeserializeNull()
    {
        const string Null = "null";
        const string MethodJson = $$"""{"Signature":{{Null}},"InheritDoc":{{Null}},"Contract":{{Null}}}""";
        const string PropertyJson = $$"""{"Signature":{{Null}},"InheritDoc":{{Null}},"GetterContract":{{Null}},"SetterContract":{{Null}}}""";
        const string PreconditionJson = $$"""{"Condition":{{Null}},"Exception":{{Null}},"Description":{{Null}},"Source":{{Null}}}""";

        MethodContract Method = Sample.DeserializeWithContext(MethodJson, DataModelJsonContext.Default.MethodContract);
        PropertyContract Property = Sample.DeserializeWithContext(PropertyJson, DataModelJsonContext.Default.PropertyContract);
        Precondition Precondition = Sample.DeserializeWithContext(PreconditionJson, DataModelJsonContext.Default.Precondition);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Method.Signature, Is.Empty);
        Assert.That(Method.InheritDoc, Is.Null);
        Assert.That(Method.Contract, Is.EqualTo(MemberContract.Empty));
        Assert.That(Method.Contract.Preconditions.IsDefault, Is.False);
        Assert.That(Property.Signature, Is.Empty);
        Assert.That(Property.InheritDoc, Is.Null);
        Assert.That(Property.GetterContract, Is.Null);
        Assert.That(Property.SetterContract, Is.Null);
        Assert.That(Precondition.Condition, Is.Empty);
        Assert.That(Precondition.Exception, Is.EqualTo(new FullTypeName(string.Empty, string.Empty)));
        Assert.That(Precondition.Description, Is.Empty);
        Assert.That(Precondition.Source, Is.EqualTo(ConditionSource.Manual));
    }

    [Test]
    public void TestSerializeSource()
    {
        string PreconditionJson = JsonSerializer.Serialize(Sample.CreatePrecondition(), DataModelJsonContext.Default.Precondition);
        string PostconditionJson = JsonSerializer.Serialize(Sample.CreatePostcondition(), DataModelJsonContext.Default.Postcondition);
        string InvariantJson = JsonSerializer.Serialize(Sample.CreateInvariant(), DataModelJsonContext.Default.Invariant);
        using JsonDocument PreconditionDocument = JsonDocument.Parse(PreconditionJson);
        using JsonDocument PostconditionDocument = JsonDocument.Parse(PostconditionJson);
        using JsonDocument InvariantDocument = JsonDocument.Parse(InvariantJson);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(PreconditionDocument.RootElement.GetProperty(nameof(Precondition.Source)).GetString(), Is.EqualTo(nameof(ConditionSource.Declared)));
        Assert.That(PostconditionDocument.RootElement.GetProperty(nameof(Postcondition.Source)).GetString(), Is.EqualTo(nameof(ConditionSource.Declared)));
        Assert.That(InvariantDocument.RootElement.GetProperty(nameof(Invariant.Source)).GetString(), Is.EqualTo(nameof(ConditionSource.Declared)));
    }

    [Test]
    public void TestDeserializeUnnamedInheritDoc()
    {
        const string EmptyObject = "{}";
        const string Json = $$"""{"InheritDoc":{{EmptyObject}}}""";

        MethodContract Method = Sample.DeserializeWithContext(Json, DataModelJsonContext.Default.MethodContract);

        Assert.That(Method.InheritDoc, Is.EqualTo(FullMemberName.Empty));
    }

    [Test]
    public void TestDeserializeNullCollection()
    {
        const string Null = "null";
        const string NullNamespaces = $$"""{"Namespaces":{{Null}}}""";
        const string NullTypes = $$"""{"Types":{{Null}}}""";
        const string NullInvariants = $$"""{"Invariants":{{Null}}}""";
        const string NullMethods = $$"""{"Methods":{{Null}}}""";
        const string NullProperties = $$"""{"Properties":{{Null}}}""";
        const string NullPreconditions = $$"""{"Preconditions":{{Null}}}""";
        const string NullPostconditions = $$"""{"Postconditions":{{Null}}}""";
        const string NullExceptions = $$"""{"Exceptions":{{Null}}}""";

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(() => Sample.DeserializeWithContext(NullNamespaces, DataModelJsonContext.Default.AssemblyContract), Throws.TypeOf<JsonException>());
        Assert.That(() => Sample.DeserializeWithContext(NullTypes, DataModelJsonContext.Default.NamespaceContract), Throws.TypeOf<JsonException>());
        Assert.That(() => Sample.DeserializeWithContext(NullInvariants, DataModelJsonContext.Default.TypeContract), Throws.TypeOf<JsonException>());
        Assert.That(() => Sample.DeserializeWithContext(NullMethods, DataModelJsonContext.Default.TypeContract), Throws.TypeOf<JsonException>());
        Assert.That(() => Sample.DeserializeWithContext(NullProperties, DataModelJsonContext.Default.TypeContract), Throws.TypeOf<JsonException>());
        Assert.That(() => Sample.DeserializeWithContext(NullPreconditions, DataModelJsonContext.Default.MemberContract), Throws.TypeOf<JsonException>());
        Assert.That(() => Sample.DeserializeWithContext(NullPostconditions, DataModelJsonContext.Default.MemberContract), Throws.TypeOf<JsonException>());
        Assert.That(() => Sample.DeserializeWithContext(NullExceptions, DataModelJsonContext.Default.MemberContract), Throws.TypeOf<JsonException>());
    }

    private static MethodContract CreateInheritingMethodContract()
        => new(Sample.MethodSignature, Sample.CreateFullMemberName(), MemberContract.Empty);

    private static T RoundTrip<T>(T value, JsonTypeInfo<T> typeInfo)
        where T : class
        => Sample.DeserializeWithContext(JsonSerializer.Serialize(value, typeInfo), typeInfo);
}

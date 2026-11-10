namespace CSharpV.Models.Test;

using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

internal static class Sample
{
    public const string Namespace = "System";
    public const string PreconditionDescription = "The value is not null.";
    public const string PostconditionDescription = "The result is not negative.";
    public const string InvariantDescription = "The count is not negative.";
    public const string MethodSignature = "Parse(System.String)";
    public const string PropertySignature = "Item(System.Int32)";
    public const string TypeSignature = "System.Int32";
    public const string AssemblyName = "System.Runtime";

    // Reflection-based serialization gets the converter of ConditionSource only from the options of the context.
    public static readonly JsonSerializerOptions ReflectionOptions = new(DataModelJsonContext.Default.Options) { TypeInfoResolver = new DefaultJsonTypeInfoResolver() };

    // A null literal is reported by the analyzers, as dead code or as a null passed to a non-nullable parameter; a null of unknown origin is not.
    public static T CreateNull<T>()
        where T : class
    {
        T[] Holder = new T[1];
        return Holder[0];
    }

    public static T Deserialize<T>(string json)
        where T : class
        => JsonSerializer.Deserialize<T>(json, ReflectionOptions) ?? throw new JsonException("The JSON text is the null literal.");

    public static T DeserializeWithContext<T>(string json, JsonTypeInfo<T> typeInfo)
        where T : class
        => JsonSerializer.Deserialize(json, typeInfo) ?? throw new JsonException("The JSON text is the null literal.");

    public static FullTypeName CreateFullTypeName(string typeName = "ArgumentException")
        => new("System", typeName);

    public static FullMemberName CreateFullMemberName(string signature = "Parse(System.String)")
        => new("System", "Int32", signature);

    public static Precondition CreatePrecondition(string condition = "value is not null")
        => new(condition, CreateFullTypeName("ArgumentNullException"), PreconditionDescription, ConditionSource.Declared);

    public static Postcondition CreatePostcondition(string condition = "result >= 0")
        => new(condition, PostconditionDescription, ConditionSource.Declared);

    public static Invariant CreateInvariant(string condition = "Count >= 0")
        => new(condition, InvariantDescription, ConditionSource.Declared);

    public static MemberContract CreateMemberContract(string condition = "value is not null")
        => new([CreatePrecondition(condition)], [CreatePostcondition()], [CreateFullTypeName()], NoThrow: false);

    public static MethodContract CreateMethodContract(string signature = MethodSignature)
        => new(signature, InheritDoc: null, CreateMemberContract());

    public static PropertyContract CreatePropertyContract(string signature = PropertySignature)
        => new(signature, InheritDoc: null, CreateMemberContract("index >= 0"), CreateMemberContract("value is not null"));

    public static TypeContract CreateTypeContract(string signature = TypeSignature)
        => new(signature, [CreateInvariant()], [CreateMethodContract()], [CreatePropertyContract()]);

    public static NamespaceContract CreateNamespaceContract(string @namespace = Namespace)
        => new(@namespace, [CreateTypeContract()]);

    public static AssemblyContract CreateAssemblyContract(string name = AssemblyName)
        => new("0123456789ABCDEF", name, "10.0.0.0", [CreateNamespaceContract()]);
}

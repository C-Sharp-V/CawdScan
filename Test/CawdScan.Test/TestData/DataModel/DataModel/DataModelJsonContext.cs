namespace CSharpV.Models;

using System.Text.Json.Serialization;

/// <summary>
/// Provides source-generated JSON serialization metadata for every class of the data model.
/// </summary>
[JsonSourceGenerationOptions(Converters = [typeof(ConditionSourceJsonConverter)])]
[JsonSerializable(typeof(AssemblyContract))]
[JsonSerializable(typeof(FullMemberName))]
[JsonSerializable(typeof(FullTypeName))]
[JsonSerializable(typeof(Invariant))]
[JsonSerializable(typeof(MemberContract))]
[JsonSerializable(typeof(MethodContract))]
[JsonSerializable(typeof(NamespaceContract))]
[JsonSerializable(typeof(Postcondition))]
[JsonSerializable(typeof(Precondition))]
[JsonSerializable(typeof(PropertyContract))]
[JsonSerializable(typeof(TypeContract))]
public partial class DataModelJsonContext : JsonSerializerContext;

using System.Text.Json.Serialization;

namespace Maestro.Tests.Sections;

[JsonSourceGenerationOptions(Converters = [typeof(SkuConverter)])]
[JsonSerializable(typeof(User))]
[JsonSerializable(typeof(IEnumerable<User>))]
[JsonSerializable(typeof(UpdateUser))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(bool))]
[JsonSerializable(typeof(Order))]
[JsonSerializable(typeof(IReadOnlyList<string>))]
public partial class TestJson : JsonSerializerContext;

using System.Text.Json.Serialization;

namespace Maestro.Tests.Sections;

[JsonSerializable(typeof(User))]
[JsonSerializable(typeof(IEnumerable<User>))]
[JsonSerializable(typeof(UpdateUser))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(int))]
public partial class TestJson : JsonSerializerContext;

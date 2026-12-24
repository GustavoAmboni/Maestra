using System.Text.Json.Serialization;
using Maestra;

namespace Maestra.Benchmarks;

public record BenchUser(int Id, string Name);

public record BenchPayload(string Text, int[] Numbers);

[Maestra]
public class BenchSection
{
    [Cue("bench/user/{id}")]
    public BenchUser GetUser(int id) => new(id, "User");

    [Cue("bench/echo")]
    public BenchPayload Echo(BenchPayload payload) => payload;

    [Cue("bench/slow")]
    public async Task<int> Slow()
    {
        await Task.Delay(1);
        return 1;
    }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(BenchUser))]
[JsonSerializable(typeof(BenchPayload))]
[JsonSerializable(typeof(int))]
public partial class BenchJson : JsonSerializerContext;

using System.Text.Json.Serialization;
using Maestro;

namespace Maestro.Benchmarks;

public record BenchUser(int Id, string Name);

public record BenchPayload(string Text, int[] Numbers);

[Maestro]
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

[JsonSerializable(typeof(BenchUser))]
[JsonSerializable(typeof(BenchPayload))]
[JsonSerializable(typeof(int))]
public partial class BenchJson : JsonSerializerContext;

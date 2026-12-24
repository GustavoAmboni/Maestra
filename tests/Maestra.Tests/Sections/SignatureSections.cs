using System.Text.Json;
using System.Text.Json.Serialization;

namespace Maestra.Tests.Sections;

public readonly record struct Sku(string Code);

public record Order(Sku Sku, IReadOnlyList<string?> Notes);

public sealed class SkuConverter : JsonConverter<Sku>
{
    public override Sku Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => new(reader.GetString()!);

    public override void Write(Utf8JsonWriter writer, Sku value, JsonSerializerOptions options) => writer.WriteStringValue(value.Code);
}

public sealed class DisposalLog
{
    public List<string> Entries { get; } = [];
}

[Maestra]
public record RecordSection
{
    [Cue("record/{text}")]
    public string Echo(string text) => text;
}

[Maestra]
public class SignatureSection
{
    [Cue("task")]
    public async Task Plain() => await Task.Yield();

    [Cue("valuetask")]
    public async ValueTask PlainValue() => await Task.Yield();

    [Cue("valuetask/{id}")]
    public async ValueTask<int> Value(int id)
    {
        await Task.Yield();
        return id;
    }

    [Cue("cancelled")]
    public bool Cancelled(CancellationToken cancellationToken) => cancellationToken.IsCancellationRequested;

    [Cue("order/{id}")]
    public async Task<Order> Order(int id, Order order, CancellationToken cancellationToken)
    {
        await Task.Delay(id, cancellationToken);
        return order;
    }

    [Cue("notes")]
    public IReadOnlyList<string?> Notes(IReadOnlyList<string?> notes) => notes;
}

[Maestra]
public sealed class DisposableSection(DisposalLog log) : IDisposable
{
    [Cue("dispose/sync")]
    public int Run()
    {
        log.Entries.Add("run");
        return 1;
    }

    public void Dispose() => log.Entries.Add("disposed");
}

[Maestra]
public sealed class AsyncDisposableSection(DisposalLog log) : IAsyncDisposable
{
    [Cue("dispose/async")]
    public int Run()
    {
        log.Entries.Add("run");
        return 1;
    }

    public async ValueTask DisposeAsync()
    {
        await Task.Yield();
        log.Entries.Add("disposed");
    }
}

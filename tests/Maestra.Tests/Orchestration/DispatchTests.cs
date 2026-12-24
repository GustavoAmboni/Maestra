using System.Text;
using System.Text.Json;
using static Maestra.Tests.Orchestration.FakeRouteTable;

namespace Maestra.Tests.Orchestration;

public class DispatchTests
{
    [Fact]
    public async Task Success_is_wrapped_in_an_envelope() =>
        Assert.Equal(
            """{"id":1,"ok":true,"data":{"x":1}}""",
            await Run("""{"id":1,"route":"a"}""", With("a", c => c.Data.WriteRawValue("""{"x":1}"""))));

    [Fact]
    public async Task Unknown_route_is_not_found() =>
        Assert.Equal(
            """{"id":2,"ok":false,"error":{"code":"not_found","message":"No cue matches route 'nope'."}}""",
            await Run("""{"id":2,"route":"nope"}""", Empty));

    [Fact]
    public async Task MaestraException_keeps_its_code() =>
        Assert.Equal(
            """{"id":3,"ok":false,"error":{"code":"bad_request","message":"m"}}""",
            await Run("""{"id":3,"route":"a"}""", With("a", (Action<CueCall>)(_ => throw new MaestraException("bad_request", "m")))));

    [Fact]
    public async Task Other_exceptions_are_internal_errors() =>
        Assert.Equal(
            """{"id":4,"ok":false,"error":{"code":"internal","message":"kaboom"}}""",
            await Run("""{"id":4,"route":"a"}""", With("a", (Action<CueCall>)(_ => throw new InvalidOperationException("kaboom")))));

    static Task<string> Fail(Exception error, Func<Exception, string?> errorCode) =>
        Run("""{"id":1,"route":"a"}""", With("a", (Action<CueCall>)(_ => throw error)), new OrchestratorOptions { ErrorCode = errorCode });

    [Fact]
    public async Task Mapped_exceptions_use_the_apps_code() =>
        Assert.Equal(
            """{"id":1,"ok":false,"error":{"code":"NotFoundError","message":"gone"}}""",
            await Fail(new FileNotFoundException("gone"), e => e is FileNotFoundException ? "NotFoundError" : null));

    [Fact]
    public async Task Unmapped_exceptions_stay_internal() =>
        Assert.Equal(
            """{"id":1,"ok":false,"error":{"code":"internal","message":"kaboom"}}""",
            await Fail(new InvalidOperationException("kaboom"), _ => null));

    [Fact]
    public async Task MaestraException_is_not_mapped() =>
        Assert.Equal(
            """{"id":1,"ok":false,"error":{"code":"bad_request","message":"m"}}""",
            await Fail(new MaestraException("bad_request", "m"), _ => "mapped"));

    [Fact]
    public async Task A_failing_mapper_still_answers() =>
        Assert.Equal(
            """{"id":1,"ok":false,"error":{"code":"internal","message":"kaboom"}}""",
            await Fail(new InvalidOperationException("kaboom"), _ => throw new FormatException("mapper")));

    [Fact]
    public async Task Partial_data_is_discarded_when_a_cue_throws() =>
        Assert.Equal(
            """{"id":5,"ok":false,"error":{"code":"internal","message":"kaboom"}}""",
            await Run("""{"id":5,"route":"a"}""", With("a", c =>
            {
                c.Data.WriteStartObject();
                throw new InvalidOperationException("kaboom");
            })));

    [Theory]
    [InlineData("""{"id":""")]
    [InlineData("not json")]
    [InlineData("[1,2]")]
    [InlineData("")]
    public async Task Malformed_request_is_a_bad_request_with_null_id(string request) =>
        Assert.Equal(
            """{"id":null,"ok":false,"error":{"code":"bad_request","message":"Malformed request."}}""",
            await Run(request, Empty));

    [Theory]
    [InlineData("""{"id":8,"route":"fetch/\ud83d"}""")]
    [InlineData("""{"id":8,"\ud83d":1,"route":"a"}""")]
    public async Task Broken_unicode_is_a_bad_request_that_keeps_the_id(string request) =>
        Assert.Equal(
            """{"id":8,"ok":false,"error":{"code":"bad_request","message":"Malformed request."}}""",
            await Run(request, With("a", c => c.Data.WriteNullValue())));

    [Fact]
    public async Task Missing_route_keeps_the_id() =>
        Assert.Equal(
            """{"id":6,"ok":false,"error":{"code":"bad_request","message":"Missing route."}}""",
            await Run("""{"id":6}""", Empty));

    [Theory]
    [InlineData("""{"id":1,"route":"a","payload":{"a":[1,2]}}""", """{"a":[1,2]}""")]
    [InlineData("""{"id":1,"route":"a","payload":null}""", "null")]
    [InlineData("""{"id":1,"route":"a","payload":"text"}""", "\"text\"")]
    [InlineData("""{"payload":[1],"route":"a","id":1}""", "[1]")]
    [InlineData("""{"id":1,"route":"a"}""", "")]
    public async Task Payload_reaches_the_cue_byte_for_byte(string request, string expected)
    {
        string? seen = null;

        await Run(request, With("a", c =>
        {
            seen = Encoding.UTF8.GetString(c.Payload.Span);
            c.Data.WriteNullValue();
        }));

        Assert.Equal(expected, seen);
    }

    [Fact]
    public async Task Unknown_properties_are_ignored() =>
        Assert.Equal(
            """{"id":7,"ok":true,"data":null}""",
            await Run("""{"extra":{"deep":[1]},"id":7,"route":"a"}""", With("a", c => c.Data.WriteNullValue())));

    [Fact]
    public async Task Concurrent_calls_keep_their_own_results()
    {
        var table = With("a", async c =>
        {
            await Task.Yield();
            using var payload = JsonDocument.Parse(c.Payload);
            var n = payload.RootElement.GetInt32();
            if (n % 10 == 0) throw new InvalidOperationException("x" + n);
            c.Data.WriteNumberValue(n);
        });
        var orchestrator = new Orchestrator(table);

        var responses = await Task.WhenAll(Enumerable.Range(1, 1000).Select(n =>
            orchestrator.HandleAsync("{\"id\":" + n + ",\"route\":\"a\",\"payload\":" + n + "}").AsTask()));

        for (var n = 1; n <= 1000; n++)
        {
            var expected = n % 10 == 0
                ? "{\"id\":" + n + ",\"ok\":false,\"error\":{\"code\":\"internal\",\"message\":\"x" + n + "\"}}"
                : "{\"id\":" + n + ",\"ok\":true,\"data\":" + n + "}";
            Assert.Equal(expected, responses[n - 1]);
        }
    }
}

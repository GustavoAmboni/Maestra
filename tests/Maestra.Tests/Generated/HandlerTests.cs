using Maestra.Tests.Sections;

namespace Maestra.Tests.Generated;

public class HandlerTests
{
    [Fact]
    public async Task Route_value_is_parsed() =>
        Assert.Equal("""{"id":42,"name":"User 42","email":"user42@example.com"}""", await Cues.Invoke("fetch/user/42"));

    [Fact]
    public async Task Null_result_is_written_as_null() =>
        Assert.Equal("null", await Cues.Invoke("fetch/user/404"));

    [Fact]
    public async Task Payload_is_bound() =>
        Assert.Equal(
            """{"id":7,"name":"Ana","email":"ana@example.com"}""",
            await Cues.Invoke("update/user/7", """{"name":"Ana","email":"ana@example.com"}"""));

    [Fact]
    public async Task Collections_are_serialised() =>
        Assert.Equal("""[{"id":1,"name":"Ana","email":"ana@example.com"}]""", await Cues.Invoke("fetch/users"));

    [Fact]
    public async Task Void_writes_null() =>
        Assert.Equal("null", await Cues.Invoke("ping"));

    [Fact]
    public async Task Async_cues_are_awaited() =>
        Assert.Equal("""{"id":3,"name":"async","email":"a@example.com"}""", await Cues.Invoke("async/user/3"));

    [Fact]
    public async Task String_enum_and_guid_route_values_are_parsed() =>
        Assert.Equal(
            "\"hi|Loud|00000000-0000-0000-0000-000000000001\"",
            await Cues.Invoke("echo/hi/loud/00000000-0000-0000-0000-000000000001"));

    [Theory]
    [InlineData("fetch/user/abc")]
    [InlineData("fetch/user/99999999999")]
    [InlineData("echo/hi/shout/00000000-0000-0000-0000-000000000001")]
    [InlineData("echo/hi/5/00000000-0000-0000-0000-000000000001")]
    public async Task Invalid_route_values_are_bad_requests(string route)
    {
        var error = await Assert.ThrowsAsync<MaestraException>(() => Cues.Invoke(route));

        Assert.Equal("bad_request", error.Code);
    }

    [Fact]
    public async Task Invalid_route_value_message_names_the_parameter()
    {
        var error = await Assert.ThrowsAsync<MaestraException>(() => Cues.Invoke("fetch/user/abc"));

        Assert.Equal("Route value 'abc' is not a valid Int32 for 'id'.", error.Message);
    }

    [Fact]
    public async Task Missing_payload_is_a_bad_request()
    {
        var error = await Assert.ThrowsAsync<MaestraException>(() => Cues.Invoke("update/user/7"));

        Assert.Equal("bad_request", error.Code);
        Assert.Equal("Missing payload for 'changes'.", error.Message);
    }

    [Fact]
    public async Task Null_payload_is_a_bad_request() =>
        Assert.Equal("bad_request", (await Assert.ThrowsAsync<MaestraException>(() => Cues.Invoke("update/user/7", "null"))).Code);

    [Fact]
    public async Task Malformed_payload_is_a_bad_request()
    {
        var error = await Assert.ThrowsAsync<MaestraException>(() => Cues.Invoke("update/user/7", """{"name":"""));

        Assert.Equal("bad_request", error.Code);
        Assert.StartsWith("Invalid payload for 'changes': ", error.Message);
    }

    [Fact]
    public async Task Cue_exceptions_propagate_unchanged() =>
        Assert.Equal("kaboom", (await Assert.ThrowsAsync<InvalidOperationException>(() => Cues.Invoke("boom"))).Message);

    [Fact]
    public async Task Constructor_dependencies_come_from_services() =>
        Assert.Equal("5", await Cues.Invoke("counter/next", services: new FakeServices(typeof(ICounter), new FixedCounter(5))));

    [Fact]
    public async Task Missing_service_is_an_internal_error()
    {
        var error = await Assert.ThrowsAsync<MaestraException>(() => Cues.Invoke("counter/next"));

        Assert.Equal("internal", error.Code);
        Assert.Equal("No service registered for ICounter.", error.Message);
    }
}

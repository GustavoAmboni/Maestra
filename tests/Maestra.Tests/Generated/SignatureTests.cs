using Maestra.Tests.Sections;

namespace Maestra.Tests.Generated;

public class SignatureTests
{
    [Theory]
    [InlineData("record/hi", "\"hi\"")]
    [InlineData("task", "null")]
    [InlineData("valuetask", "null")]
    [InlineData("valuetask/3", "3")]
    [InlineData("cancelled", "false")]
    public async Task Cue_shapes_are_supported(string route, string expected) =>
        Assert.Equal(expected, await Cues.Invoke(route));

    [Fact]
    public async Task Cancellation_token_comes_from_the_call() =>
        Assert.Equal("true", await Cues.Invoke("cancelled", cancellationToken: new CancellationToken(canceled: true)));

    [Fact]
    public async Task Cancellation_token_can_follow_a_payload() =>
        Assert.Equal("""{"sku":"AB-1","notes":["x",null]}""", await Cues.Invoke("order/0", """{"sku":"AB-1","notes":["x",null]}"""));

    [Theory]
    [InlineData("dispose/sync")]
    [InlineData("dispose/async")]
    public async Task Sections_are_disposed_after_the_call(string route)
    {
        var log = new DisposalLog();

        Assert.Equal("1", await Cues.Invoke(route, services: new FakeServices(typeof(DisposalLog), log)));

        Assert.Equal(["run", "disposed"], log.Entries);
    }

    [Theory]
    [InlineData("record/Ana%20Silva", "\"Ana Silva\"")]
    [InlineData("record/a%2Fb", "\"a/b\"")]
    [InlineData("record/50%", "\"50%\"")]
    [InlineData("valuetask/%34%32", "42")]
    public async Task Route_values_are_percent_decoded(string route, string expected) =>
        Assert.Equal(expected, await Cues.Invoke(route));
}

namespace Maestra.Tests;

public class ContractTests
{
    [Fact]
    public void Cue_keeps_its_template() =>
        Assert.Equal("fetch/user/{id}", new CueAttribute("fetch/user/{id}").Template);

    [Fact]
    public void RouteValues_slices_the_route()
    {
        var values = new RouteValues("fetch/user/42/x", [11..13, 14..15]);

        Assert.Equal(2, values.Count);
        Assert.Equal("42", values[0].ToString());
        Assert.Equal("x", values[1].ToString());
    }

    [Fact]
    public void RouteValues_empty_has_no_values()
    {
        Assert.Equal(0, RouteValues.Empty.Count);
        Assert.Throws<ArgumentOutOfRangeException>(() => RouteValues.Empty[0].ToString());
    }

    [Fact]
    public void MaestraException_carries_its_code() =>
        Assert.Equal("busy", new MaestraException(MaestraErrorCodes.Busy, "m").Code);

    [Fact]
    public void Error_codes_match_the_wire_format()
    {
        Assert.Equal("not_found", MaestraErrorCodes.NotFound);
        Assert.Equal("bad_request", MaestraErrorCodes.BadRequest);
        Assert.Equal("internal", MaestraErrorCodes.Internal);
        Assert.Equal("busy", MaestraErrorCodes.Busy);
    }

    [Fact]
    public void Options_have_the_spec_defaults()
    {
        var options = new OrchestratorOptions();

        Assert.Equal(16 * 1024 * 1024, options.MaxMessageBytes);
        Assert.Equal(1024, options.MaxConcurrentCalls);
    }
}

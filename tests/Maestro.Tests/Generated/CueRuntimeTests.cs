namespace Maestro.Tests.Generated;

public class CueRuntimeTests
{
    [Theory]
    [InlineData("a", 1)]
    [InlineData("/a/b/", 2)]
    [InlineData("a/b/c", 3)]
    [InlineData("", -1)]
    [InlineData("/", -1)]
    [InlineData("//", -1)]
    [InlineData("a//b", -1)]
    [InlineData("a/b/c/d/e", -1)]
    public void Split_counts_segments(string route, int expected) =>
        Assert.Equal(expected, CueRuntime.Split(route, new Range[4]));

    [Fact]
    public void Split_ranges_point_into_the_original_route()
    {
        var segments = new Range[4];

        CueRuntime.Split("/fetch/user/42/", segments);

        Assert.Equal("fetch", "/fetch/user/42/"[segments[0]]);
        Assert.Equal("42", "/fetch/user/42/"[segments[2]]);
    }

    [Fact]
    public void Is_ignores_case() => Assert.True(CueRuntime.Is("FeTcH", 0..5, "fetch"));
}

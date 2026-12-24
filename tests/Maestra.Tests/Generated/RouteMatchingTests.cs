using Maestra.Tests.Sections;

namespace Maestra.Tests.Generated;

public class RouteMatchingTests
{
    [Theory]
    [InlineData("fetch/users")]
    [InlineData("FETCH/Users")]
    [InlineData("/fetch/users/")]
    [InlineData("ping")]
    public void Matches(string route) => Assert.True(Cues.Routes.TryMatch(route, out _, out _));

    [Theory]
    [InlineData("fetch/nothing")]
    [InlineData("fetch/users/extra")]
    [InlineData("fetch//users")]
    [InlineData("")]
    [InlineData("/")]
    [InlineData("a/b/c/d/e")]
    public void Does_not_match(string route) => Assert.False(Cues.Routes.TryMatch(route, out _, out _));

    [Fact]
    public void Route_values_are_captured()
    {
        Assert.True(Cues.Routes.TryMatch("/fetch/user/42", out _, out var values));

        Assert.Equal(1, values.Count);
        Assert.Equal("42", values[0].ToString());
    }

    [Fact]
    public async Task Literal_beats_parameter() =>
        Assert.Equal("""{"id":0,"name":"me","email":"me@example.com"}""", await Cues.Invoke("fetch/user/me"));
}

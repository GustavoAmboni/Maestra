namespace Maestra.Generator.Tests;

public class RouteTemplateTests
{
    [Fact]
    public void Literals_and_parameters_are_split()
    {
        Assert.True(RouteTemplate.TryParse("fetch/user/{id}", out var template, out _));

        Assert.Equal(
            new[] { new TemplateSegment(false, "fetch"), new TemplateSegment(false, "user"), new TemplateSegment(true, "id") },
            template!.Segments.Items.ToArray());
    }

    [Fact]
    public void One_leading_and_trailing_slash_is_ignored()
    {
        Assert.True(RouteTemplate.TryParse("/fetch/users/", out var template, out _));

        Assert.Equal(2, template!.Segments.Length);
    }

    [Fact]
    public void Shape_ignores_case_and_parameter_names()
    {
        RouteTemplate.TryParse("fetch/user/{id}", out var a, out _);
        RouteTemplate.TryParse("FETCH/User/{userId}", out var b, out _);

        Assert.Equal("fetch/user/{}", a!.Shape);
        Assert.Equal(a.Shape, b!.Shape);
    }

    [Fact]
    public void Sort_key_marks_parameters() =>
        Assert.Equal("001", Parse("fetch/user/{id}").SortKey);

    [Theory]
    [InlineData("")]
    [InlineData("/")]
    [InlineData("a//b")]
    [InlineData("a/{id")]
    [InlineData("a/id}")]
    [InlineData("a/{}")]
    [InlineData("a/x{id}")]
    [InlineData("a/{id}/{ID}")]
    public void Invalid_templates_are_rejected(string text)
    {
        Assert.False(RouteTemplate.TryParse(text, out var template, out var error));

        Assert.Null(template);
        Assert.False(string.IsNullOrEmpty(error));
    }

    static RouteTemplate Parse(string text)
    {
        Assert.True(RouteTemplate.TryParse(text, out var template, out _));
        return template!;
    }
}

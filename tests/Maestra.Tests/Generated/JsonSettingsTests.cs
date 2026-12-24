using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Maestra.Tests.Generated;

public record Size(int Width);

[JsonSourceGenerationOptions(UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow)]
[JsonSerializable(typeof(Size))]
public partial class StrictJson : JsonSerializerContext;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(Size))]
public partial class WebJson : JsonSerializerContext;

public class JsonSettingsTests
{
    static Size? Read(JsonSerializerContext json, string payload) =>
        CueRuntime.ReadPayload(Encoding.UTF8.GetBytes(payload), CueRuntime.TypeInfo<Size>(json, CueRuntime.JsonOptions(json)), "size", allowNull: false);

    [Fact]
    public void Names_are_camel_case_by_default() =>
        Assert.Equal(new Size(1), Read(StrictJson.Default, """{"width":1}"""));

    [Theory]
    [InlineData("""{"Width":1}""")]
    [InlineData("""{"width":"1"}""")]
    public void Strict_settings_are_kept(string payload) =>
        Assert.Equal("bad_request", Assert.Throws<MaestraException>(() => Read(StrictJson.Default, payload)).Code);

    [Theory]
    [InlineData("""{"Width":1}""")]
    [InlineData("""{"width":"1"}""")]
    public void Loose_settings_are_opt_in(string payload) =>
        Assert.Equal(new Size(1), Read(WebJson.Default, payload));
}

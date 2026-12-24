using System.Collections.Immutable;

namespace Maestra.Generator;

sealed record TemplateSegment(bool IsParameter, string Text);

sealed record RouteTemplate(string Text, EquatableArray<TemplateSegment> Segments)
{
    public string Shape => string.Join("/", Segments.Select(s => s.IsParameter ? "{}" : s.Text.ToLowerInvariant()));

    public string SortKey => new(Segments.Select(s => s.IsParameter ? '1' : '0').ToArray());

    public static bool TryParse(string text, out RouteTemplate? template, out string? error)
    {
        template = null;
        error = null;
        var body = text;
        if (body.StartsWith("/")) body = body.Substring(1);
        if (body.EndsWith("/")) body = body.Substring(0, body.Length - 1);
        if (body.Length == 0)
        {
            error = "the template is empty";
            return false;
        }
        var segments = ImmutableArray.CreateBuilder<TemplateSegment>();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var part in body.Split('/'))
        {
            if (part.Length == 0)
            {
                error = "the template has an empty segment";
                return false;
            }
            var opens = part.IndexOf('{');
            var closes = part.IndexOf('}');
            if (opens < 0 && closes < 0)
            {
                segments.Add(new TemplateSegment(false, part));
                continue;
            }
            if (opens != 0 || closes != part.Length - 1 || part.Length < 3 || part.IndexOf('{', 1) >= 0 || part.IndexOf('}') != closes)
            {
                error = $"segment '{part}' must be a literal or a single {{name}}";
                return false;
            }
            var name = part.Substring(1, part.Length - 2);
            if (!names.Add(name))
            {
                error = $"parameter '{name}' appears more than once";
                return false;
            }
            segments.Add(new TemplateSegment(true, name));
        }
        template = new RouteTemplate(text, new EquatableArray<TemplateSegment>(segments.ToImmutable()));
        return true;
    }
}

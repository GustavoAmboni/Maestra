namespace Maestro;

public readonly struct RouteValues
{
    readonly string? route;
    readonly Range[]? segments;

    public RouteValues(string route, Range[] segments)
    {
        this.route = route;
        this.segments = segments;
    }

    public static RouteValues Empty => default;

    public int Count => segments?.Length ?? 0;

    public ReadOnlySpan<char> this[int index]
    {
        get
        {
            if ((uint)index >= (uint)Count) throw new ArgumentOutOfRangeException(nameof(index));
            return route.AsSpan()[segments![index]];
        }
    }
}

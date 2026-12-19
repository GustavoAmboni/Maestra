namespace Maestro.Ipc;

public static class IpcAddress
{
    const string Scheme = "ipc://";

    public static string ToPipeName(string address)
    {
        ArgumentNullException.ThrowIfNull(address);
        if (!address.StartsWith(Scheme, StringComparison.Ordinal))
        {
            throw new ArgumentException($"Address '{address}' must start with {Scheme}.", nameof(address));
        }
        var name = address[Scheme.Length..];
        if (name.Length == 0 || name.AsSpan().IndexOfAny('/', '\\') >= 0)
        {
            throw new ArgumentException($"Address '{address}' must name a pipe, with no slashes.", nameof(address));
        }
        return name;
    }
}

namespace Maestra;

public sealed class MaestraException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;

    internal bool QuotesPayload { get; init; }
}

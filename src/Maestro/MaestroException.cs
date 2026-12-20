namespace Maestro;

public sealed class MaestroException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

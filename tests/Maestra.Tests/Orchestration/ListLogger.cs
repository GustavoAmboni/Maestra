using Microsoft.Extensions.Logging;

namespace Maestra.Tests.Orchestration;

public sealed class ListLogger : ILoggerFactory, ILogger
{
    public string? Category { get; private set; }

    public bool Throws { get; init; }

    public List<(LogLevel Level, string Message, Exception? Exception)> Entries { get; } = [];

    public ILogger CreateLogger(string categoryName)
    {
        Category = categoryName;
        return this;
    }

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        if (Throws) throw new InvalidOperationException("The logger failed.");
        Entries.Add((logLevel, formatter(state, exception), exception));
    }

    public bool IsEnabled(LogLevel logLevel) => true;

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public void AddProvider(ILoggerProvider provider)
    {
    }

    public void Dispose()
    {
    }
}

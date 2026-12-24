using System.Diagnostics.CodeAnalysis;
using Photino.NET;

namespace Maestra.Photino.Tests;

public class PhotinoWindowExtensionsTests
{
    sealed class NoRoutes : IRouteTable
    {
        public bool TryMatch(string route, [NotNullWhen(true)] out CueHandler? handler, out RouteValues values)
        {
            handler = null;
            values = default;
            return false;
        }
    }

    [Fact]
    public void Responses_are_not_written_to_the_console() =>
        Assert.Equal(0, new PhotinoWindow().UseMaestra(new Orchestrator(new NoRoutes())).LogVerbosity);

    [Fact]
    public void A_window_takes_one_orchestrator()
    {
        var window = new PhotinoWindow().UseMaestra(new Orchestrator(new NoRoutes()));

        var error = Assert.Throws<InvalidOperationException>(() => window.UseMaestra(new Orchestrator(new NoRoutes())));

        Assert.Equal("UseMaestra was already called on this window.", error.Message);
    }
}

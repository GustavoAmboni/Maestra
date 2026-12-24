using System.Runtime.CompilerServices;
using Photino.NET;

namespace Maestra.Photino;

public static class PhotinoWindowExtensions
{
    static readonly ConditionalWeakTable<PhotinoWindow, MessageBridge> Bridges = new();

    public static PhotinoWindow UseMaestra(this PhotinoWindow window, Orchestrator orchestrator)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(orchestrator);
        if (Bridges.TryGetValue(window, out _)) throw new InvalidOperationException("UseMaestra was already called on this window.");
        window.LogVerbosity = 0;
        Bridges.Add(window, new MessageBridge(orchestrator, new PhotinoChannel(window)));
        return window;
    }
}

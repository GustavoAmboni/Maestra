using System.Runtime.CompilerServices;
using Photino.NET;

namespace Maestro.Photino;

public static class PhotinoWindowExtensions
{
    static readonly ConditionalWeakTable<PhotinoWindow, MessageBridge> Bridges = new();

    public static PhotinoWindow UseMaestro(this PhotinoWindow window, Orchestrator orchestrator)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(orchestrator);
        Bridges.Add(window, new MessageBridge(orchestrator, new PhotinoChannel(window)));
        return window;
    }
}

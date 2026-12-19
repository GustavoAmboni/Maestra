using System.Diagnostics.CodeAnalysis;

namespace Maestro;

public interface IRouteTable
{
    bool TryMatch(string route, [NotNullWhen(true)] out CueHandler? handler, out RouteValues values);
}

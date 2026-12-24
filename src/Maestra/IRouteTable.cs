using System.Diagnostics.CodeAnalysis;

namespace Maestra;

public interface IRouteTable
{
    bool TryMatch(string route, [NotNullWhen(true)] out CueHandler? handler, out RouteValues values);
}

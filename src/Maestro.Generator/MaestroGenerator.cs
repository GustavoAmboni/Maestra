using Microsoft.CodeAnalysis;

namespace Maestro.Generator;

[Generator(LanguageNames.CSharp)]
public sealed class MaestroGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
    }
}

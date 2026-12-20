namespace Maestro;

[AttributeUsage(AttributeTargets.Method, Inherited = false)]
public sealed class CueAttribute(string template) : Attribute
{
    public string Template { get; } = template;
}

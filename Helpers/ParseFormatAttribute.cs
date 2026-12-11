[AttributeUsage(AttributeTargets.Method)]
public sealed class ParseFormatAttribute(string format) : Attribute
{
    public string Format { get; } = format;
}

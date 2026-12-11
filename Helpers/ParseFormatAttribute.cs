[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class ParseFormatAttribute : Attribute
{
    public ParseFormatAttribute(string format)
        : this(string.Empty, format)
    {
    }

    public ParseFormatAttribute(string option, string format)
    {
        Option = option;
        Format = format;
    }

    public string Option { get; }
    public string Format { get; }
}

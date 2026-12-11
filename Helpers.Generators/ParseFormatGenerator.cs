using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AoC.Helpers.Generators;

[Generator]
public sealed class ParseFormatGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var methods = context.SyntaxProvider.ForAttributeWithMetadataName(
            "ParseFormatAttribute",
            (node, _) => node is MethodDeclarationSyntax,
            (ctx, _) => (
                Method: (IMethodSymbol)ctx.TargetSymbol,
                Formats: ctx.Attributes.Select(attribute =>
                {
                    var arguments = attribute.ConstructorArguments;
                    var option = arguments.Length == 2 ? (string)arguments[0].Value! : string.Empty;
                    var format = (string)arguments[arguments.Length - 1].Value!;
                    return (Option: option, Format: format);
                }).ToArray()));

        context.RegisterSourceOutput(methods, (spc, m) => Generate(spc, m.Method, m.Formats));
    }

    private static readonly DiagnosticDescriptor Invalid = new(
        "FLAOC001", "Invalid ParseFormat method", "{0}", "AoC", DiagnosticSeverity.Error, true);

    private static bool Generate(SourceProductionContext spc, IMethodSymbol method, (string Option, string Format)[] formats)
    {
        bool Fail(string msg)
        {
            spc.ReportDiagnostic(Diagnostic.Create(Invalid, method.Locations.FirstOrDefault(), msg));
            return false;
        }

        if (method.Parameters.Length != 1 || method.Parameters[0].Type.SpecialType != SpecialType.System_String)
            return Fail("Method must take a single string parameter.");
        if (method.PartialImplementationPart is not null)
            return false;

        // Split formats into literals and {placeholders}
        var parsedFormats = new List<(string Option, List<string> Literals, List<string> Names)>();
        var allNames = new List<string>();
        foreach (var (option, format) in formats)
        {
            var literals = new List<string>();
            var names = new List<string>();
            var literalStart = 0;
            for (var i = 0; i < format.Length; i++)
            {
                if (format[i] == '{')
                {
                    var end = format.IndexOf('}', i);
                    if (end < 0)
                        return Fail("Unclosed '{' in format.");
                    literals.Add(format.Substring(literalStart, i - literalStart));
                    var name = format.Substring(i + 1, end - i - 1);
                    if (string.Equals(name, "option", System.StringComparison.OrdinalIgnoreCase))
                        return Fail("The placeholder name 'option' is reserved.");
                    names.Add(name);
                    if (!allNames.Any(existing => string.Equals(existing, name, System.StringComparison.OrdinalIgnoreCase)))
                        allNames.Add(name);
                    i = end;
                    literalStart = end + 1;
                }
            }
            literals.Add(format.Substring(literalStart));

            if (names.Count == 0)
                return Fail("Format has no placeholders.");
            if (literals.Skip(1).Take(names.Count - 1).Any(l => l.Length == 0))
                return Fail("Placeholders must be separated by a literal.");

            parsedFormats.Add((option, literals, names));
        }

        // Result members: tuple elements, constructor parameters, or a single value
        var ret = method.ReturnType;
        Dictionary<string, ITypeSymbol>? members = null;
        INamedTypeSymbol? tupleReturn = null;
        List<IParameterSymbol>? constructorParameters = null;
        if (ret is INamedTypeSymbol { IsTupleType: true } t)
        {
            tupleReturn = t;
            members = t.TupleElements.ToDictionary(e => e.Name, e => e.Type, System.StringComparer.OrdinalIgnoreCase);
        }
        else if (ret is INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Struct, SpecialType: SpecialType.None } named)
        {
            foreach (var ctor in named.InstanceConstructors)
            {
                var optionCount = ctor.Parameters.Count(prm =>
                    string.Equals(prm.Name, "option", System.StringComparison.OrdinalIgnoreCase));
                if (optionCount > 1 || ctor.Parameters.Length != allNames.Count + optionCount)
                    continue;

                var matchingParameters = new List<IParameterSymbol>();
                foreach (var name in allNames)
                {
                    var parameter = ctor.Parameters.FirstOrDefault(prm =>
                        string.Equals(name, prm.Name, System.StringComparison.OrdinalIgnoreCase));
                    if (parameter is null)
                        break;
                    matchingParameters.Add(parameter);
                }
                if (matchingParameters.Count != allNames.Count)
                    continue;
                if (ctor.Parameters.Any(prm =>
                    !string.Equals(prm.Name, "option", System.StringComparison.OrdinalIgnoreCase) &&
                    !allNames.Any(name => string.Equals(name, prm.Name, System.StringComparison.OrdinalIgnoreCase))))
                    continue;

                constructorParameters = ctor.Parameters.ToList();
                members = new Dictionary<string, ITypeSymbol>(System.StringComparer.OrdinalIgnoreCase);
                for (var i = 0; i < allNames.Count; i++)
                    members.Add(allNames[i], matchingParameters[i].Type);
                break;
            }
        }
        if (members is null && allNames.Count == 1 &&
            ret is not INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Struct, SpecialType: SpecialType.None })
        {
            members = new Dictionary<string, ITypeSymbol>(System.StringComparer.OrdinalIgnoreCase) { [allNames[0]] = ret };
        }
        if (members is null)
            return Fail("Return type must be a tuple with named elements, or a type with a constructor whose parameter names match the placeholders.");

        var body = new StringBuilder();
        foreach (var (option, literals, names) in parsedFormats)
        {
            body.AppendLine("        try");
            body.AppendLine("        {");
            body.AppendLine("            var rest = input.AsSpan();");
            if (literals[0].Length > 0)
            {
                body.AppendLine($"            if (!rest.StartsWith({Lit(literals[0])}))");
                body.AppendLine("                throw new global::System.FormatException();");
                body.AppendLine($"            rest = rest[{literals[0].Length}..];");
            }

            for (var i = 0; i < names.Count; i++)
            {
                if (!members.TryGetValue(names[i], out var type))
                    return Fail($"No return element named '{names[i]}'.");
                var next = literals[i + 1];
                if (next.Length == 0)
                {
                    body.AppendLine($"            var {names[i]}Text = rest;");
                    body.AppendLine("            rest = rest[rest.Length..];");
                }
                else
                {
                    body.AppendLine($"            var {names[i]}End = rest.IndexOf({Lit(next)});");
                    body.AppendLine($"            if ({names[i]}End < 0)");
                    body.AppendLine("                throw new global::System.FormatException();");
                    body.AppendLine($"            var {names[i]}Text = rest[..{names[i]}End];");
                    body.AppendLine($"            rest = rest[({names[i]}End + {next.Length})..];");
                }

                var parseType = type is INamedTypeSymbol nullable &&
                    nullable.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T
                    ? nullable.TypeArguments[0]
                    : type;
                var typeName = parseType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                var parse = parseType.SpecialType switch
                {
                    SpecialType.System_String => $"{names[i]}Text.ToString()",
                    SpecialType.System_Char => $"global::System.Char.Parse({names[i]}Text.ToString())",
                    _ => $"{typeName}.Parse({names[i]}Text, global::System.Globalization.CultureInfo.InvariantCulture)",
                };
                body.AppendLine($"            var {names[i]} = {parse};");
            }

            body.AppendLine("            if (!rest.IsEmpty) throw new global::System.FormatException();");

            string returnExpr;
            if (tupleReturn is not null)
            {
                var values = tupleReturn.TupleElements.Select(element =>
                    string.Equals(element.Name, "option", System.StringComparison.OrdinalIgnoreCase)
                        ? Lit(option)
                        : names.FirstOrDefault(name =>
                            string.Equals(name, element.Name, System.StringComparison.OrdinalIgnoreCase)) ?? "default");
                returnExpr = $"({string.Join(", ", values)})";
            }
            else if (constructorParameters is not null)
            {
                var values = constructorParameters.Select(parameter =>
                    string.Equals(parameter.Name, "option", System.StringComparison.OrdinalIgnoreCase)
                        ? Lit(option)
                        : names.FirstOrDefault(name =>
                            string.Equals(name, parameter.Name, System.StringComparison.OrdinalIgnoreCase)) ?? "default");
                returnExpr = $"new {ret.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}({string.Join(", ", values)})";
            }
            else
            {
                returnExpr = names[0];
            }

            body.AppendLine($"            return {returnExpr};");
            body.AppendLine("        }");
            body.AppendLine("        catch (global::System.FormatException) { }");
            body.AppendLine("        catch (global::System.OverflowException) { }");
        }
        body.AppendLine("        throw new global::System.FormatException($\"Input does not match any format: {input}\");");

        var access = method.DeclaredAccessibility switch
        {
            Accessibility.Public => "public ",
            Accessibility.Internal => "internal ",
            Accessibility.Private => "private ",
            Accessibility.Protected => "protected ",
            _ => null,
        };
        var type0 = method.ContainingType;
        var ns = type0.ContainingNamespace.IsGlobalNamespace
            ? null
            : type0.ContainingNamespace.ToDisplayString();
        var chain = new List<INamedTypeSymbol>();
        for (var t0 = type0; t0 is not null; t0 = t0.ContainingType)
            chain.Insert(0, t0);
        var src = new StringBuilder("// <auto-generated/>\n");
        if (ns != null)
            src.AppendLine($"namespace {ns};");
        foreach (var c in chain)
            src.AppendLine($"{Declaration(c)}\n{{");
        var fullReturnType = method.ReturnType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        src.AppendLine($"    {access}{(method.IsStatic ? "static " : null)}partial {fullReturnType} {method.Name}(string {method.Parameters[0].Name})\n    {{");
        src.Append(body.ToString().Replace("input", method.Parameters[0].Name));
        src.AppendLine("    }");
        foreach (var _ in chain)
            src.AppendLine("}");
        spc.AddSource($"{string.Join(".", chain.Select(c => c.Name))}.{method.Name}.g.cs", SourceText.From(src.ToString(), Encoding.UTF8));

        return true;
    }

    private static string Lit(string s) =>
        "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n") + "\"";

    private static string Declaration(INamedTypeSymbol t)
    {
        var kind = (t.TypeKind, t.IsRecord) switch
        {
            (TypeKind.Struct, true) => "record struct",
            (_, true) => "record",
            (TypeKind.Struct, _) => "struct",
            (TypeKind.Interface, _) => "interface",
            _ => "class",
        };
        var generics = t.TypeParameters.Length > 0
            ? "<" + string.Join(", ", t.TypeParameters.Select(p => p.Name)) + ">"
            : null;
        return $"partial {kind} {t.Name}{generics}";
    }
}

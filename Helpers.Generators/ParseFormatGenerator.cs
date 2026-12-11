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
            (ctx, _) => (Method: (IMethodSymbol)ctx.TargetSymbol, Format: (string)ctx.Attributes[0].ConstructorArguments[0].Value!));

        context.RegisterSourceOutput(methods, (spc, m) => Generate(spc, m.Method, m.Format));
    }

    private static readonly DiagnosticDescriptor Invalid = new(
        "FLAOC001", "Invalid ParseFormat method", "{0}", "AoC", DiagnosticSeverity.Error, true);

    private static bool Generate(SourceProductionContext spc, IMethodSymbol method, string format)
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

        // Split format into literals and {placeholders}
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
                names.Add(format.Substring(i + 1, end - i - 1));
                i = end;
                literalStart = end + 1;
            }
        }
        literals.Add(format.Substring(literalStart));

        if (names.Count == 0)
            return Fail("Format has no placeholders.");
        if (literals.Skip(1).Take(names.Count - 1).Any(l => l.Length == 0))
            return Fail("Placeholders must be separated by a literal.");

        // Result members: tuple elements, constructor parameters, or a single value
        var ret = method.ReturnType;
        Dictionary<string, ITypeSymbol>? members = null;
        string? returnExpr = null;
        if (ret is INamedTypeSymbol { IsTupleType: true } t)
        {
            members = t.TupleElements.ToDictionary(e => e.Name, e => e.Type);
            returnExpr = $"({string.Join(", ", names)})";
        }
        else if (ret is INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Struct, SpecialType: SpecialType.None } named)
        {
            foreach (var ctor in named.InstanceConstructors)
            {
                if (ctor.Parameters.Length != names.Count)
                    continue;
                var ordered = new List<string>();
                foreach (var prm in ctor.Parameters)
                {
                    var match = names.FirstOrDefault(n => string.Equals(n, prm.Name, System.StringComparison.OrdinalIgnoreCase));
                    if (match is null)
                        break;
                    ordered.Add(match);
                }
                if (ordered.Count != names.Count || ordered.Distinct().Count() != names.Count)
                    continue;
                members = ctor.Parameters
                    .Select((prm, i) => (Name: ordered[i], prm.Type))
                    .ToDictionary(x => x.Name, x => x.Type);
                returnExpr = $"new {named.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}({string.Join(", ", ordered)})";
                break;
            }
        }
        if (members is null && names.Count == 1)
        {
            members = new Dictionary<string, ITypeSymbol> { [names[0]] = ret };
            returnExpr = names[0];
        }
        if (members is null || returnExpr is null)
            return Fail("Return type must be a tuple with named elements, or a type with a constructor whose parameter names match the placeholders.");

        var body = new StringBuilder();
        body.AppendLine("        var rest = input.AsSpan();");
        if (literals[0].Length > 0)
        {
            body.AppendLine($"        if (!rest.StartsWith({Lit(literals[0])}))");
            body.AppendLine($"            throw new global::System.FormatException($\"Input does not match format: {{input}}\");");
            body.AppendLine($"        rest = rest[{literals[0].Length}..];");
        }
        for (var i = 0; i < names.Count; i++)
        {
            if (!members.TryGetValue(names[i], out var type))
                return Fail($"No return element named '{names[i]}'.");
            var next = literals[i + 1];
            if (next.Length == 0)
            {
                body.AppendLine($"        var {names[i]}Text = rest;");
            }
            else
            {
                body.AppendLine($"        var {names[i]}End = rest.IndexOf({Lit(next)});");
                body.AppendLine($"        if ({names[i]}End < 0)");
                body.AppendLine($"            throw new global::System.FormatException($\"Input does not match format: {{input}}\");");
                body.AppendLine($"        var {names[i]}Text = rest[..{names[i]}End];");
                body.AppendLine($"        rest = rest[({names[i]}End + {next.Length})..];");
            }
            var typeName = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            body.AppendLine(type.SpecialType == SpecialType.System_String
                ? $"        var {names[i]} = {names[i]}Text.ToString();"
                : $"        var {names[i]} = {typeName}.Parse({names[i]}Text, global::System.Globalization.CultureInfo.InvariantCulture);");
        }
        body.AppendLine($"        return {returnExpr};");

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

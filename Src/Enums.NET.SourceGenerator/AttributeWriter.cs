#region License
// Copyright (c) 2016 Tyler Brinkley
//
// Permission is hereby granted, free of charge, to any person
// obtaining a copy of this software and associated documentation
// files (the "Software"), to deal in the Software without
// restriction, including without limitation the rights to use,
// copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the
// Software is furnished to do so, subject to the following
// conditions:
//
// The above copyright notice and this permission notice shall be
// included in all copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND,
// EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES
// OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND
// NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT
// HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY,
// WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING
// FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR
// OTHER DEALINGS IN THE SOFTWARE.
#endregion

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace EnumsNET.SourceGenerator;

/// <summary>
/// Writes attributes as C# object creation expressions.
/// </summary>
internal static class AttributeWriter
{
    /// <summary>
    /// Returns <c>null</c> if the attribute can't be created from generated code.
    /// </summary>
    public static string? Write(AttributeData attribute, Compilation compilation)
    {
        if (attribute.AttributeClass is not { } attributeClass
            || attribute.AttributeConstructor is not { } constructor
            || !CanReference(attributeClass, compilation)
            || !compilation.IsSymbolAccessibleWithin(constructor, compilation.Assembly))
        {
            return null;
        }

        var arguments = new List<string>();
        foreach (var argument in attribute.ConstructorArguments)
        {
            if (WriteConstant(argument, compilation) is not { } written)
            {
                return null;
            }
            arguments.Add(written);
        }

        var properties = new List<string>();
        foreach (var argument in attribute.NamedArguments)
        {
            var member = GetMember(attributeClass, argument.Key);
            var setter = member is IPropertySymbol property ? property.SetMethod : member;
            if (setter == null
                || !compilation.IsSymbolAccessibleWithin(setter, compilation.Assembly)
                || WriteConstant(argument.Value, compilation) is not { } written)
            {
                return null;
            }
            properties.Add($"@{argument.Key} = {written}");
        }

        var creation = $"new {GetName(attributeClass)}({string.Join(", ", arguments)})";
        return properties.Count > 0 ? $"{creation} {{ {string.Join(", ", properties)} }}" : creation;
    }

    /// <summary>
    /// Indicates if the attribute isn't emitted by the compiler due to a <see cref="System.Diagnostics.ConditionalAttribute"/>.
    /// </summary>
    public static bool IsOmitted(AttributeData attribute, Compilation compilation, CancellationToken cancellationToken)
    {
        // Attributes from other assemblies were emitted
        if (attribute.ApplicationSyntaxReference is not { } reference || !compilation.ContainsSyntaxTree(reference.SyntaxTree))
        {
            return false;
        }

        for (var type = attribute.AttributeClass; type != null; type = type.BaseType)
        {
            var conditions = type.GetAttributes()
                .Where(a => a.AttributeClass?.ToDisplayString() == "System.Diagnostics.ConditionalAttribute" && a.ConstructorArguments.Length == 1)
                .Select(a => a.ConstructorArguments[0].Value as string)
                .ToList();
            if (conditions.Count > 0)
            {
                var symbols = GetPreprocessorSymbols(reference.SyntaxTree, cancellationToken);
                return !conditions.Any(c => c != null && symbols.Contains(c));
            }
        }
        return false;
    }

    private static HashSet<string> GetPreprocessorSymbols(SyntaxTree tree, CancellationToken cancellationToken)
    {
        var symbols = new HashSet<string>(tree.Options.PreprocessorSymbolNames);
        // #define and #undef directives can only be before the first token
        foreach (var trivia in tree.GetRoot(cancellationToken).GetFirstToken(includeZeroWidth: true).LeadingTrivia)
        {
            switch (trivia.GetStructure())
            {
                case DefineDirectiveTriviaSyntax { IsActive: true } define:
                    symbols.Add(define.Name.ValueText);
                    break;
                case UndefDirectiveTriviaSyntax { IsActive: true } undef:
                    symbols.Remove(undef.Name.ValueText);
                    break;
            }
        }
        return symbols;
    }

    private static ISymbol? GetMember(INamedTypeSymbol type, string name)
    {
        for (var t = type; t != null; t = t.BaseType)
        {
            var member = t.GetMembers(name).FirstOrDefault(m => m is IPropertySymbol { IsOverride: false } or IFieldSymbol);
            if (member != null)
            {
                return member;
            }
        }
        return null;
    }

    /// <summary>
    /// Indicates if the type can be named from generated code in another file of the compilation.
    /// </summary>
    public static bool CanReference(ITypeSymbol type, Compilation compilation)
    {
        switch (type)
        {
            case IArrayTypeSymbol array:
                return CanReference(array.ElementType, compilation);
            case IPointerTypeSymbol pointer:
                return CanReference(pointer.PointedAtType, compilation);
            case INamedTypeSymbol { TypeKind: not TypeKind.Error } named:
                if (!compilation.IsSymbolAccessibleWithin(named, compilation.Assembly))
                {
                    return false;
                }
                for (var t = named; t != null; t = t.ContainingType)
                {
                    if (t.IsFileLocal || (!t.IsUnboundGenericType && !t.TypeArguments.All(a => CanReference(a, compilation))))
                    {
                        return false;
                    }
                }
                return true;
            default:
                // Type parameters, function pointers, etc.
                return false;
        }
    }

    private static string GetName(ITypeSymbol type) => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    private static string? WriteConstant(TypedConstant constant, Compilation compilation)
    {
        if (constant.Kind == TypedConstantKind.Error || constant.Type is not { } type || !CanReference(type, compilation))
        {
            return null;
        }

        var typeName = GetName(type);
        if (constant.IsNull)
        {
            return $"default({typeName})";
        }

        switch (constant.Kind)
        {
            case TypedConstantKind.Array:
                var elements = constant.Values.Select(v => WriteConstant(v, compilation)).ToList();
                return elements.Contains(null) ? null : $"new {typeName} {{ {string.Join(", ", elements)} }}";
            case TypedConstantKind.Type:
                var typeValue = (ITypeSymbol)constant.Value!;
                return CanReference(typeValue, compilation) ? $"typeof({GetName(typeValue)})" : null;
            default:
                // The cast ensures the same constructor is chosen and that the value has the correct type when it's boxed
                return WritePrimitive(constant.Value!, typeName);
        }
    }

    public static string WritePrimitive(object value, string typeName) => value switch
    {
        string s => SymbolDisplay.FormatLiteral(s, quote: true),
        bool b => b ? "true" : "false",
        char c => $"({typeName})({((int)c).ToString(CultureInfo.InvariantCulture)})",
        double d => WriteFloatingPoint(d, d.ToString("G17", CultureInfo.InvariantCulture) + "D", "double"),
        float f => WriteFloatingPoint(f, f.ToString("G9", CultureInfo.InvariantCulture) + "F", "float"),
        _ => $"({typeName})({((IFormattable)value).ToString(null, CultureInfo.InvariantCulture)})"
    };

    private static string WriteFloatingPoint(double value, string literal, string typeName) =>
        double.IsNaN(value) ? $"{typeName}.NaN"
        : double.IsPositiveInfinity(value) ? $"{typeName}.PositiveInfinity"
        : double.IsNegativeInfinity(value) ? $"{typeName}.NegativeInfinity"
        : value == 0 && double.IsNegativeInfinity(1 / value) ? $"-0.0{(typeName == "float" ? "F" : "D")}"
        : literal;
}

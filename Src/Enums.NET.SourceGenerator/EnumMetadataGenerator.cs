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
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace EnumsNET.SourceGenerator;

/// <summary>
/// Generates and registers the metadata and parsers of enums specified with <c>GenerateEnumMetadataAttribute</c>.
/// When an enum can't be supported a warning is reported and Enums.NET falls back to reflection for it.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class EnumMetadataGenerator : IIncrementalGenerator
{
    private const string AttributeName = "EnumsNET.GenerateEnumMetadataAttribute";
    private const string ModuleInitializerAttributeName = "System.Runtime.CompilerServices.ModuleInitializerAttribute";

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var results = context.SyntaxProvider.ForAttributeWithMetadataName(
            AttributeName,
            static (node, _) => node is EnumDeclarationSyntax or CompilationUnitSyntax,
            static (ctx, cancellationToken) => ctx.Attributes.Select(a => CreateResult(ctx, a, cancellationToken)).ToImmutableArray())
            .SelectMany(static (r, _) => r);

        context.RegisterSourceOutput(results, static (ctx, result) =>
        {
            if (result.Diagnostic != null)
            {
                ctx.ReportDiagnostic(result.Diagnostic.ToDiagnostic());
            }
        });

        var enums = results.Where(static r => r.Source != null).Collect();
        var needsModuleInitializerAttribute = context.CompilationProvider.Select(static (compilation, _) =>
            !compilation.GetTypesByMetadataName(ModuleInitializerAttributeName).Any(t => compilation.IsSymbolAccessibleWithin(t, compilation.Assembly)));

        context.RegisterSourceOutput(enums.Combine(needsModuleInitializerAttribute), static (ctx, source) =>
        {
            if (source.Left.Length > 0)
            {
                ctx.AddSource("EnumMetadataRegistrations.g.cs", SourceText.From(CreateSource(source.Left, source.Right), Encoding.UTF8));
            }
        });
    }

    private static Result CreateResult(GeneratorAttributeSyntaxContext context, AttributeData attribute, CancellationToken cancellationToken)
    {
        var compilation = context.SemanticModel.Compilation;
        var location = LocationInfo.Create(attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken).GetLocation());

        if (((CSharpCompilation)compilation).LanguageVersion < LanguageVersion.CSharp9)
        {
            return new Result(new DiagnosticInfo(Diagnostics.LanguageVersion, location));
        }

        var type = attribute.ConstructorArguments.Length > 0
            ? attribute.ConstructorArguments[0].Value as ITypeSymbol
            : context.TargetSymbol as ITypeSymbol;
        if (type is IErrorTypeSymbol)
        {
            return default; // The compiler already reports an error
        }
        if (type is not INamedTypeSymbol { TypeKind: TypeKind.Enum, EnumUnderlyingType: { } underlyingType } enumType)
        {
            return new Result(new DiagnosticInfo(Diagnostics.NotAnEnum, location));
        }
        var displayName = enumType.ToDisplayString();
        if (!AttributeWriter.CanReference(enumType, compilation))
        {
            return new Result(new DiagnosticInfo(Diagnostics.InaccessibleEnum, location, displayName));
        }

        var isFlagEnum = false;
        string? validator = null;
        foreach (var enumAttribute in enumType.GetAttributes())
        {
            if (enumAttribute.AttributeClass is not { } attributeClass || AttributeWriter.IsOmitted(enumAttribute, compilation, cancellationToken))
            {
                continue;
            }
            if (attributeClass.ToDisplayString() == "System.FlagsAttribute")
            {
                isFlagEnum = true;
            }
            else if (validator == null && attributeClass.AllInterfaces.Any(i => IsValidatorInterface(i, enumType)))
            {
                validator = AttributeWriter.Write(enumAttribute, compilation);
                if (validator == null)
                {
                    return new Result(new DiagnosticInfo(Diagnostics.UnsupportedAttribute, location, displayName, attributeClass.ToDisplayString()));
                }
            }
        }

        var names = new StringBuilder();
        var values = new StringBuilder();
        var primaryMembers = new StringBuilder();
        var attributeCases = new StringBuilder();
        var underlyingTypeName = underlyingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var members = new List<KeyValuePair<string, object>>();
        var index = 0;
        foreach (var field in enumType.GetMembers().OfType<IFieldSymbol>().Where(f => f.IsConst))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!field.HasConstantValue)
            {
                return default; // The compiler already reports an error
            }

            names.Append(SymbolDisplay.FormatLiteral(field.Name, quote: true)).Append(", ");
            values.Append(AttributeWriter.WritePrimitive(field.ConstantValue!, underlyingTypeName)).Append(", ");

            members.Add(new KeyValuePair<string, object>(field.Name, field.ConstantValue!));
            var attributes = new List<string>();
            foreach (var memberAttribute in field.GetAttributes())
            {
                if (AttributeWriter.IsOmitted(memberAttribute, compilation, cancellationToken))
                {
                    continue;
                }
                var written = AttributeWriter.Write(memberAttribute, compilation);
                if (written == null)
                {
                    return new Result(new DiagnosticInfo(Diagnostics.UnsupportedAttribute, location, $"{displayName}.{field.Name}", memberAttribute.AttributeClass?.ToDisplayString() ?? string.Empty));
                }
                if (memberAttribute.AttributeClass!.ToDisplayString() == "EnumsNET.PrimaryEnumMemberAttribute")
                {
                    primaryMembers.Append(index.ToString(CultureInfo.InvariantCulture)).Append(", ");
                }
                attributes.Add(written);
            }
            if (attributes.Count > 0)
            {
                attributeCases.Append("                case ").Append(index.ToString(CultureInfo.InvariantCulture)).Append(":\n")
                    .Append("                    return new global::System.Attribute[]\n                    {\n");
                foreach (var written in attributes)
                {
                    attributeCases.Append("                        ").Append(written).Append(",\n");
                }
                attributeCases.Append("                    };\n");
            }
            ++index;
        }

        var source = new StringBuilder();
        source.Append("            return new global::EnumsNET.CompilerServices.EnumMetadata(\n")
            .Append("                ").Append(isFlagEnum ? "true" : "false").Append(",\n")
            .Append("                new ").Append(underlyingTypeName).Append("[] { ").Append(values).Append("},\n")
            .Append("                new string[] { ").Append(names).Append("})\n            {\n");
        if (attributeCases.Length > 0)
        {
            source.Append("                AttributesFactory = CreateAttributes,\n");
        }
        if (primaryMembers.Length > 0)
        {
            source.Append("                PrimaryMembers = new int[] { ").Append(primaryMembers).Append("},\n");
        }
        if (validator != null)
        {
            source.Append("                ValidatorFactory = static () => ").Append(validator).Append(",\n");
        }
        var generatedCache = CacheWriter.Write("GeneratedCache", underlyingTypeName, members, compilation);
        if (generatedCache != null)
        {
            source.Append("                GeneratedCache = new GeneratedCache(),\n");
        }
        source.Append("            };\n        }\n");
        if (attributeCases.Length > 0)
        {
            source.Append("\n        private static global::System.Attribute[] CreateAttributes(int index)\n        {\n            switch (index)\n            {\n")
                .Append(attributeCases)
                .Append("                default:\n                    return global::System.Array.Empty<global::System.Attribute>();\n            }\n        }\n");
        }
        var enumTypeName = enumType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        if (generatedCache != null)
        {
            source.Append('\n').Append(generatedCache);
        }
        return new Result(enumTypeName, underlyingType.Name, source.ToString());
    }

    private static bool IsValidatorInterface(INamedTypeSymbol type, INamedTypeSymbol enumType) =>
        type is { MetadataName: "IEnumValidatorAttribute`1", ContainingNamespace: { Name: "EnumsNET", ContainingNamespace.IsGlobalNamespace: true } }
        && SymbolEqualityComparer.Default.Equals(type.TypeArguments[0], enumType);

    private static string CreateSource(ImmutableArray<Result> results, bool includeModuleInitializerAttribute)
    {
        // An enum can be specified more than once
        var enums = results.GroupBy(r => r.EnumType).Select(g => g.First()).OrderBy(r => r.EnumType, StringComparer.Ordinal).ToList();

        var sb = new StringBuilder();
        // The class is marked obsolete so that using obsolete enums and attributes, even those that are errors, is allowed.
        sb.Append(@"// <auto-generated/>
#pragma warning disable

namespace EnumsNET.CompilerServices
{
    [global::System.Obsolete]
    [global::System.Runtime.CompilerServices.CompilerGenerated]
    internal static class EnumMetadataRegistrations
    {
        [global::System.Runtime.CompilerServices.ModuleInitializer]
        internal static void Initialize()
        {
");
        for (var i = 0; i < enums.Count; ++i)
        {
            sb.Append("            global::EnumsNET.CompilerServices.EnumMetadata.Register").Append(enums[i].UnderlyingType).Append("<").Append(enums[i].EnumType).Append(">(Enum").Append(i.ToString(CultureInfo.InvariantCulture)).Append(".Create);\n");
        }
        sb.Append("        }\n");
        for (var i = 0; i < enums.Count; ++i)
        {
            sb.Append("\n        // ").Append(enums[i].EnumType)
                .Append("\n        private static class Enum").Append(i.ToString(CultureInfo.InvariantCulture))
                .Append("\n        {\n            internal static global::EnumsNET.CompilerServices.EnumMetadata Create()\n            {\n");
            foreach (var line in enums[i].Source!.TrimEnd('\n').Split('\n'))
            {
                sb.Append(line.Length > 0 ? "    " : string.Empty).Append(line).Append('\n');
            }
            sb.Append("        }\n");
        }
        sb.Append("    }\n}\n");

        if (includeModuleInitializerAttribute)
        {
            sb.Append(@"
namespace System.Runtime.CompilerServices
{
    [global::System.AttributeUsage(global::System.AttributeTargets.Method, Inherited = false)]
    internal sealed class ModuleInitializerAttribute : global::System.Attribute
    {
    }
}
");
        }
        return sb.ToString().Replace("\r\n", "\n");
    }

    // Only contains strings and other equatable values so that the generator's output can be cached.
    private readonly record struct Result(string? EnumType, string? UnderlyingType, string? Source, DiagnosticInfo? Diagnostic)
    {
        public Result(string enumType, string underlyingType, string source)
            : this(enumType, underlyingType, source, null)
        {
        }

        public Result(DiagnosticInfo diagnostic)
            : this(null, null, null, diagnostic)
        {
        }
    }
}

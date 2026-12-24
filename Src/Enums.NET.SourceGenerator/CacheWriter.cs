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
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace EnumsNET.SourceGenerator;

/// <summary>
/// Writes an enum's <c>SpecializedEnumCache</c> which switches over its members' names and parses numbers. It only handles text that's certain to be parsed
/// identically by the library and leaves everything else to it.
/// </summary>
internal static class CacheWriter
{
    // Names of the same length are compared one by one when not using a switch so with more than this the library's hash lookup is used instead.
    private const int MaxComparisons = 8;

    /// <summary>
    /// Writes the cache. Returns <c>null</c> if there are no names to parse.
    /// </summary>
    public static string? Write(string className, string underlyingTypeName, List<KeyValuePair<string, object>> allMembers, Compilation compilation)
    {
        // The library parses names that start like a number as one. They're not possible in C# but are in other languages.
        allMembers = allMembers.Where(m => m.Key.Length > 0 && m.Key[0] is not ((>= '0' and <= '9') or '-' or '+')).ToList();
        // Which member the library returns for duplicate text is left up to it
        var members = allMembers.GroupBy(m => m.Key, StringComparer.Ordinal).Where(g => g.Count() == 1).Select(g => g.Single()).ToList();
        if (members.Count == 0)
        {
            return null;
        }

        var useSpans = LibraryUsesSpans(compilation);
        var valueType = useSpans ? "global::System.ReadOnlySpan<char>" : "string";
        var sb = new StringBuilder();
        sb.Append($@"        private sealed class {className} : global::EnumsNET.CompilerServices.SpecializedEnumCache
        {{
            public override bool TryParse({valueType} text, bool ignoreCase, ref byte result)
            {{
");
        if (!useSpans)
        {
            sb.Append(@"                if (text == null)
                {
                    return base.TryParse(text, ignoreCase, ref result);
                }
");
        }
        sb.Append(@"                if (!ignoreCase)
                {
");
        // Switching on a span requires C# 11
        if (!useSpans || ((CSharpCompilation)compilation).LanguageVersion >= LanguageVersion.CSharp11)
        {
            sb.Append(@"                    switch (text)
                    {
");
            foreach (var member in members)
            {
                sb.Append($@"                        case {Quote(member.Key)}:
                            return Set<{underlyingTypeName}>(ref result, {AttributeWriter.WritePrimitive(member.Value, underlyingTypeName)});
");
            }
            sb.Append("                    }\n");
        }
        else
        {
            WriteComparisons(sb, underlyingTypeName, members, "Ordinal", useSpans);
        }
        sb.Append(@"                }
                else
                {
");
        WriteComparisons(sb, underlyingTypeName, GetIgnoreCaseMembers(allMembers), "OrdinalIgnoreCase", useSpans);
        sb.Append("                }\n");
        // Parsed the same as the library does, going through its cache takes longer. It's after the names so that they aren't slowed down.
        // Enums with an underlying type of char aren't parsed as numbers.
        if (underlyingTypeName != "char")
        {
            sb.Append($@"                if (text.Length > 0 && text[0] <= '9' && {underlyingTypeName}.TryParse(text, global::System.Globalization.NumberStyles.AllowLeadingSign, global::System.Globalization.CultureInfo.InvariantCulture, out var number))
                {{
                    return Set<{underlyingTypeName}>(ref result, number);
                }}
");
        }
        sb.Append("                return base.TryParse(text, ignoreCase, ref result);\n")
            .Append("            }\n        }\n");
        return sb.ToString();
    }

    private static void WriteComparisons(StringBuilder sb, string underlyingTypeName, IEnumerable<KeyValuePair<string, object>> members, string comparison, bool useSpans)
    {
        var groups = members.GroupBy(m => m.Key.Length).Where(g => g.Count() <= MaxComparisons).OrderBy(g => g.Key).ToList();
        if (groups.Count == 0)
        {
            return;
        }

        sb.Append(@"                    switch (text.Length)
                    {
");
        foreach (var group in groups)
        {
            sb.Append($"                        case {group.Key}:\n");
            foreach (var member in group)
            {
                sb.Append($@"                            if ({(useSpans ? "global::System.MemoryExtensions.Equals" : "string.Equals")}(text, {Quote(member.Key)}, global::System.StringComparison.{comparison}))
                            {{
                                return Set<{underlyingTypeName}>(ref result, {AttributeWriter.WritePrimitive(member.Value, underlyingTypeName)});
                            }}
");
            }
            sb.Append("                            break;\n");
        }
        sb.Append("                    }\n");
    }

    private static IEnumerable<KeyValuePair<string, object>> GetIgnoreCaseMembers(List<KeyValuePair<string, object>> members)
    {
        // Casing of non-ASCII characters can differ between the runtimes of the compiler and the application
        if (members.Any(m => m.Key.Any(c => c > 127)))
        {
            return [];
        }

        // Which member the library returns for text only differing by case is left up to it
        return members.GroupBy(m => m.Key, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() == 1).Select(g => g.Single());
    }

    private static bool LibraryUsesSpans(Compilation compilation) =>
        compilation.GetTypeByMetadataName("EnumsNET.CompilerServices.SpecializedEnumCache")?.GetMembers("TryParse").OfType<IMethodSymbol>()
            .Any(m => m.Parameters[0].Type.MetadataName == "ReadOnlySpan`1") == true;

    private static string Quote(string value) => SymbolDisplay.FormatLiteral(value, quote: true);
}

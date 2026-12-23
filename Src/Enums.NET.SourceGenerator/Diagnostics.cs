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
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace EnumsNET.SourceGenerator;

internal static class Diagnostics
{
    public static readonly DiagnosticDescriptor InaccessibleEnum = Create("ENUMSNET001", "Enum is not accessible to generated code",
        "Metadata can't be generated for '{0}' because it's not accessible from another file in the assembly or is within an open generic type, reflection will be used instead");

    public static readonly DiagnosticDescriptor UnsupportedAttribute = Create("ENUMSNET002", "Attribute can't be created by generated code",
        "Metadata can't be generated for '{0}' because its attribute '{1}' uses types or members that are not accessible to generated code, reflection will be used instead");

    public static readonly DiagnosticDescriptor NotAnEnum = Create("ENUMSNET003", "GenerateEnumMetadataAttribute requires an enum type",
        "GenerateEnumMetadataAttribute must specify an enum type when applied to an assembly");

    public static readonly DiagnosticDescriptor LanguageVersion = Create("ENUMSNET004", "Generating enum metadata requires C# 9",
        "Generating enum metadata requires C# 9 or later, reflection will be used instead");

    private static DiagnosticDescriptor Create(string id, string title, string message) =>
        new(id, title, message, "Enums.NET", DiagnosticSeverity.Warning, isEnabledByDefault: true);
}

internal sealed record DiagnosticInfo(DiagnosticDescriptor Descriptor, LocationInfo? Location, string? Arg0 = null, string? Arg1 = null)
{
    public Diagnostic ToDiagnostic() => Diagnostic.Create(Descriptor, Location?.ToLocation(), Arg0, Arg1);
}

// Unlike Location this doesn't hold on to the syntax tree.
internal sealed record LocationInfo(string FilePath, TextSpan TextSpan, LinePositionSpan LineSpan)
{
    public Location ToLocation() => Location.Create(FilePath, TextSpan, LineSpan);

    public static LocationInfo? Create(Location? location) =>
        location?.SourceTree != null ? new LocationInfo(location.SourceTree.FilePath, location.SourceSpan, location.GetLineSpan().Span) : null;
}

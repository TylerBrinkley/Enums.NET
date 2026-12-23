#nullable enable

using System;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace EnumsNET.SourceGenerator.Tests;

public class EnumMetadataGeneratorTest
{
    private static readonly MetadataReference[] s_references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(System.IO.Path.PathSeparator)
        .Where(p => System.IO.Path.GetFileName(p) is "System.Private.CoreLib.dll" or "System.Runtime.dll" or "netstandard.dll" or "System.Memory.dll")
        .Append(typeof(Enums).Assembly.Location)
        .Select(p => (MetadataReference)MetadataReference.CreateFromFile(p)).ToArray();

    private static (string? Source, string[] DiagnosticIds) Run(string source, LanguageVersion languageVersion = LanguageVersion.Latest)
    {
        var options = new CSharpParseOptions(languageVersion);
        var compilation = CSharpCompilation.Create("Test", [CSharpSyntaxTree.ParseText(source, options, "Test.cs")], s_references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var driver = CSharpGeneratorDriver.Create([new EnumMetadataGenerator().AsSourceGenerator()], parseOptions: options)
            .RunGeneratorsAndUpdateCompilation(compilation, out var output, out _);
        Assert.Empty(output.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error));
        var result = driver.GetRunResult();
        Assert.Null(result.Results.Single().Exception);
        return (result.GeneratedTrees.SingleOrDefault()?.ToString(), result.Diagnostics.Select(d => d.Id).ToArray());
    }

    [Theory]
    [InlineData("class C { [EnumsNET.GenerateEnumMetadata] private enum E { A } }", "ENUMSNET001")]
    [InlineData("class C<T> { [EnumsNET.GenerateEnumMetadata] internal enum E { A } }", "ENUMSNET001")]
    [InlineData("[EnumsNET.GenerateEnumMetadata] file enum E { A }", "ENUMSNET001")]
    [InlineData("class C { [EnumsNET.GenerateEnumMetadata] internal enum E { [X] A } private class XAttribute : System.Attribute { } }", "ENUMSNET002")]
    [InlineData("class C { [EnumsNET.GenerateEnumMetadata] internal enum E { [Y(typeof(X))] A } private class X { } } class YAttribute : System.Attribute { public YAttribute(System.Type t) { } }", "ENUMSNET002")]
    [InlineData("[assembly: EnumsNET.GenerateEnumMetadata(typeof(string))]", "ENUMSNET003")]
    [InlineData("[assembly: EnumsNET.GenerateEnumMetadata]", "ENUMSNET003")]
    public void Unsupported_ReportsDiagnostic(string source, string id)
    {
        var (generated, ids) = Run(source);
        Assert.Null(generated);
        Assert.Equal(id, Assert.Single(ids));
    }

    [Fact]
    public void OldLanguageVersion_ReportsDiagnostic()
    {
        var (generated, ids) = Run("[EnumsNET.GenerateEnumMetadata] enum E { A }", LanguageVersion.CSharp8);
        Assert.Null(generated);
        Assert.Equal("ENUMSNET004", Assert.Single(ids));
    }

    [Theory]
    [InlineData("namespace @namespace { [EnumsNET.GenerateEnumMetadata] enum @class : byte { @int, System } }")]
    [InlineData("[assembly: EnumsNET.GenerateEnumMetadata(typeof(C<int>.E))] class C<T> { internal enum E { A } }")]
    [InlineData("[assembly: EnumsNET.GenerateEnumMetadata(typeof(E))] [EnumsNET.GenerateEnumMetadata] enum E { A }")]
    public void Supported_CompilesWithCSharp9(string source)
    {
        var (generated, ids) = Run(source, LanguageVersion.CSharp9);
        Assert.Empty(ids);
        Assert.Equal(2, generated!.Split("EnumMetadata.Register").Length);
    }

    [Theory]
    [InlineData(LanguageVersion.CSharp9, false)]
    [InlineData(LanguageVersion.CSharp11, true)]
    public void Cache_OnlySwitchesOnSpanWhenSupported(LanguageVersion languageVersion, bool expected)
    {
        var (generated, _) = Run("[EnumsNET.GenerateEnumMetadata] enum E { A }", languageVersion);
        Assert.Contains("ReadOnlySpan<char> text", generated);
        Assert.Equal(expected, generated!.Contains("switch (text)"));
        Assert.Equal(!expected, generated.Contains("StringComparison.Ordinal)"));
    }

    [Theory]
    [InlineData("[System.Obsolete(\"\", true), EnumsNET.GenerateEnumMetadata] enum E { [System.Obsolete(\"\", true)] A }", true)]
    [InlineData("[EnumsNET.GenerateEnumMetadata] enum E { }", false)]
    public void Cache_IsGeneratedForEnumsWithMembers(string source, bool expected) => Assert.Equal(expected, Run(source).Source!.Contains("class GeneratedCache"));

    [Fact]
    public void NoAttributes_GeneratesNothing() => Assert.Null(Run("enum E { A }").Source);

    [Theory]
    [InlineData("", false)]
    [InlineData("#define X\n", true)]
    public void ConditionalAttribute_IsOnlyIncludedWhenDefined(string prefix, bool expected)
    {
        var (generated, _) = Run(prefix + "[EnumsNET.GenerateEnumMetadata] enum E { [C] A } [System.Diagnostics.Conditional(\"X\")] class CAttribute : System.Attribute { }");
        Assert.Equal(expected, generated!.Contains("new global::CAttribute()"));
    }

    [Fact]
    public void UnrelatedEdit_UsesCachedOutput()
    {
        var options = new CSharpParseOptions(LanguageVersion.Latest);
        var compilation = CSharpCompilation.Create("Test", [CSharpSyntaxTree.ParseText("[EnumsNET.GenerateEnumMetadata] enum E { A }", options)], s_references);
        GeneratorDriver driver = CSharpGeneratorDriver.Create([new EnumMetadataGenerator().AsSourceGenerator()], parseOptions: options, driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));
        driver = driver.RunGenerators(compilation);
        driver = driver.RunGenerators(compilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText("class Other { }", options)));

        var outputs = driver.GetRunResult().Results.Single().TrackedOutputSteps.SelectMany(s => s.Value).SelectMany(s => s.Outputs);
        Assert.All(outputs, o => Assert.True(o.Reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged, o.Reason.ToString()));
    }
}

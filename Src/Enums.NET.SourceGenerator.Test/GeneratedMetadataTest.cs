#nullable enable

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using EnumsNET.CompilerServices;
using Xunit;

namespace EnumsNET.SourceGenerator.Tests;

/// <summary>
/// Compares source generated metadata against what reflection returns.
/// </summary>
public class GeneratedMetadataTest
{
    public static IEnumerable<object[]> GeneratedEnumTypes => typeof(GeneratedMetadataTest).Assembly
        .GetCustomAttributes<GenerateEnumMetadataAttribute>()
        .Select(a => a.EnumType!)
        .Concat([typeof(AttributeArgumentsEnum), typeof(ValidatedEnum), typeof(EmptyEnum), typeof(CaseEnum), typeof(NonAsciiEnum), typeof(SameLengthEnum)])
        .Select(t => new object[] { t });

    [Theory]
    [MemberData(nameof(GeneratedEnumTypes))]
    public void MatchesReflection(Type enumType)
    {
        var createCache = typeof(EnumMetadata).GetMethod("CreateCache", BindingFlags.Static | BindingFlags.NonPublic)!;
        Assert.NotNull(createCache.Invoke(null, [enumType])); // Otherwise reflection would be compared against itself

        var fields = enumType.GetFields(BindingFlags.Public | BindingFlags.Static);
        var members = Enums.GetMembers(enumType, EnumMemberSelection.DefinitionOrder);
        Assert.Equal(fields.Length, members.Count);
        for (var i = 0; i < fields.Length; ++i)
        {
            Assert.Equal(fields[i].Name, members[i].Name);
            Assert.Equal(fields[i].GetValue(null), members[i].Value);
            // Internal attributes of referenced assemblies aren't visible at compile time
            Assert.Equal(string.Join("\n", Attribute.GetCustomAttributes(fields[i], false).Where(a => a.GetType().Name != "__DynamicallyInvokableAttribute").Select(Describe).OrderBy(d => d)), string.Join("\n", members[i].Attributes.Select(Describe).OrderBy(d => d)));
        }
        Assert.Equal(enumType.IsDefined(typeof(FlagsAttribute), false), FlagEnums.IsFlagEnum(enumType));
    }

    // Generated parsers are never used for custom formats so these use the library's lookup
    private static readonly Dictionary<EnumFormat, EnumFormat> s_libraryFormats = new()
    {
        [EnumFormat.Name] = Enums.RegisterCustomEnumFormat(m => m.Name),
        [EnumFormat.Description] = Enums.RegisterCustomEnumFormat(m => m.AsString(EnumFormat.Description)),
        [EnumFormat.EnumMemberValue] = Enums.RegisterCustomEnumFormat(m => m.AsString(EnumFormat.EnumMemberValue))
    };

    [Theory]
    [MemberData(nameof(GeneratedEnumTypes))]
    public void Parse_MatchesLibraryLookup(Type enumType)
    {
        foreach (var format in s_libraryFormats.Keys)
        {
            typeof(GeneratedMetadataTest).GetMethod(nameof(AssertParse), BindingFlags.Static | BindingFlags.NonPublic)!.MakeGenericMethod(enumType).Invoke(null, [format]);
        }
    }

    private static void AssertParse<TEnum>(EnumFormat format)
        where TEnum : struct, Enum
    {
        var libraryFormat = s_libraryFormats[format];
        var texts = Enums.GetMembers<TEnum>().Select(m => m.AsString(format)).Where(t => t != null).Select(t => t!).ToList();
        var first = texts.FirstOrDefault() ?? "A";
        var last = texts.LastOrDefault() ?? "A";
        var inputs = texts
            .SelectMany(t => new[] { t, t.ToUpperInvariant(), t.ToLowerInvariant(), $" \t{t}\r\n", t + "\0", t + "x", t.Length > 0 ? t.Substring(1) : t, $"{t}, {first}", $"{t} ,{last.ToLowerInvariant()}", t + ",", t + ",1" })
            .Concat([null!, "", " ", ",", "A", "0", "1", " 5 ", "-1", "+1", "1,2", "99999999999999999999999", "127", "128", "255", "256", "-128", "-129", "-0", "1.0", "1,000", "(1)", "1 ", "1\0", "\u0661", "0x1", "\u017F", "\u212A"]);
        foreach (var input in inputs)
        {
            foreach (var ignoreCase in new[] { false, true })
            {
                var message = $"{input} {ignoreCase} {format}";
                foreach (var isFirst in new[] { true, false })
                {
                    EnumFormat[] formats = isFirst ? [format, EnumFormat.UnderlyingValue] : [EnumFormat.UnderlyingValue, format];
                    EnumFormat[] libraryFormats = isFirst ? [libraryFormat, EnumFormat.UnderlyingValue] : [EnumFormat.UnderlyingValue, libraryFormat];
                    var expected = Enums.TryParse(input, ignoreCase, out TEnum expectedValue, libraryFormats);

                    Assert.True(expected == Enums.TryParse(input, ignoreCase, out TEnum result, formats), message);
                    Assert.Equal(expectedValue, result);
                    Assert.True(expected == Enums.TryParse(typeof(TEnum), input, ignoreCase, out var boxed, formats), message);
                    Assert.Equal(expected ? expectedValue : null, boxed);
                    if (expected)
                    {
                        Assert.Equal(expectedValue, Enums.Parse<TEnum>(input!, ignoreCase, formats));
                    }
                    else
                    {
                        Assert.ThrowsAny<Exception>(() => Enums.Parse<TEnum>(input!, ignoreCase, formats));
                    }
                    if (input != null)
                    {
                        // Members with the same value have to be told apart
                        Assert.Same(Enums.GetMember<TEnum>(input, ignoreCase, libraryFormats), Enums.GetMember<TEnum>(input, ignoreCase, formats));
                    }
#if SPAN
                    Assert.True(expected == Enums.TryParse(input.AsSpan(), ignoreCase, out result, formats), message);
                    Assert.Equal(expectedValue, result);
#endif
                    if (format == EnumFormat.Name)
                    {
                        Assert.True(expected == Enums.TryParse(input, ignoreCase, out result), message);
                        Assert.Equal(expectedValue, result);
                        Assert.True(expected == Enums.TryParse(typeof(TEnum), input, ignoreCase, out boxed), message);
                        Assert.Equal(expected ? expectedValue : null, boxed);
                    }
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(GeneratedEnumTypes))]
    public void GeneratedCache_ParsesNamesAndNumbers(Type enumType)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var cache = typeof(EnumMetadata).GetMethod("CreateCache", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [enumType])!;
        var specialized = cache.GetType().GetField("Specialized", flags)!.GetValue(cache)!;
        if (Enum.GetNames(enumType).Length == 0)
        {
            Assert.Same(cache, specialized);
            return;
        }
        specialized.GetType().GetField("Cache", flags)!.SetValue(specialized, null); // So that it throws if it delegates
        typeof(GeneratedMetadataTest).GetMethod(nameof(AssertParsesNamesAndNumbers), BindingFlags.Static | BindingFlags.NonPublic)!.MakeGenericMethod(enumType).Invoke(null, [specialized]);
    }

    private static void AssertParsesNamesAndNumbers<TEnum>(SpecializedEnumCache cache)
        where TEnum : struct, Enum
    {
        foreach (var name in Enum.GetNames(typeof(TEnum)))
        {
            TEnum result = default;
            Assert.True(cache.TryParse(name
#if SPAN
                .AsSpan()
#endif
                , false, ref Unsafe.As<TEnum, byte>(ref result)), name);
            Assert.Equal((TEnum)Enum.Parse(typeof(TEnum), name), result);
        }

        if (Enum.GetUnderlyingType(typeof(TEnum)) != typeof(char))
        {
            TEnum result = default;
            Assert.True(cache.TryParse("+100"
#if SPAN
                .AsSpan()
#endif
                , false, ref Unsafe.As<TEnum, byte>(ref result)));
            Assert.Equal((TEnum)Enum.ToObject(typeof(TEnum), 100), result);
        }
    }

    [Fact]
    public void GeneratedCache_IsUsedAndFallsBack()
    {
        EnumMetadata.RegisterInt32<HookedEnum>(() => new EnumMetadata(false, new[] { 0, 1 }, ["A", "B"]) { GeneratedCache = new HookedCache() });
        EnumMetadata.RegisterInt32<HookedFlags>(() => new EnumMetadata(true, new[] { 1, 2 }, ["A", "B"]) { GeneratedCache = new HookedCache() });
        // Code generated against a target framework without the span overload
        EnumMetadata.RegisterInt32<StringOnlyEnum>(() => new EnumMetadata(false, new[] { 0 }, ["A"]) { GeneratedCache = new StringOnlyCache() });

        Use();

        // Not inlined as otherwise the enums' caches may be initialized before this method is executed
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Use()
        {
            Assert.True(Enums.TryParse("Generated", out HookedEnum result));
            Assert.Equal((HookedEnum)5, result);
            Assert.Equal(HookedEnum.B, Enums.Parse<HookedEnum>("B"));
            Assert.Throws<ArgumentException>(() => Enums.Parse<HookedEnum>("C"));
            Assert.Equal((HookedFlags)5, Enums.Parse<HookedFlags>("Generated"));
            Assert.Equal(HookedFlags.A | HookedFlags.B, Enums.Parse<HookedFlags>("A, B"));
#if SPAN
            Assert.True(Enums.TryParse("Generated".AsSpan(), out result));
            Assert.Equal((HookedEnum)5, Enums.Parse<HookedEnum>("Generated".AsSpan()));
#endif
            Assert.False(Enums.TryParse("Generated", false, out HookedFlags _, EnumFormat.Description));
            Assert.Equal(StringOnlyEnum.A, Enums.Parse<StringOnlyEnum>("A"));
        }
    }

    [Fact]
    public void GetMember_WithDuplicateValue_ReturnsNamedMember() => Assert.Equal("ObjectArray", Enums.GetMember<AttributeArgumentsEnum>("ObjectArray")!.Name);

    [Fact]
    public void Attributes_AreCreatedOnce()
    {
        var attributes = AttributeArgumentsEnum.Scalars.GetAttributes()!;
        Assert.Same(attributes[0], attributes[0]);
        Assert.Same(attributes[0], AttributeArgumentsEnum.Scalars.GetAttributes()![0]);
        Assert.Empty(AttributeArgumentsEnum.None.GetAttributes()!);
    }

    [Fact]
    public void Validator_IsUsed()
    {
        Assert.True(((ValidatedEnum)7).IsValid());
        Assert.False(ValidatedEnum.A.IsValid());
    }

    [Fact]
    public void GenericAndNonGeneric_ShareMembers() => Assert.Same(AttributeArgumentsEnum.Scalars.GetMember(), Enums.GetMember(typeof(AttributeArgumentsEnum), AttributeArgumentsEnum.Scalars));

    [Fact]
    public void Register_IsUsedWhenEnumIsFirstUsed()
    {
        EnumMetadata.RegisterInt32<ManuallyRegisteredEnum>(() => new EnumMetadata(false, new[] { 1 }, ["Registered"]));
        EnumMetadata.RegisterInt32<ManuallyRegisteredEnum>(() => throw new InvalidOperationException("Already registered"));

        Assert.Equal("Registered", GetName());

        // Not inlined as otherwise the enum's cache may be initialized before this method is executed
        [MethodImpl(MethodImplOptions.NoInlining)]
        static string GetName() => ManuallyRegisteredEnum.A.AsString();
    }

    private static string DescribeProperty(PropertyInfo property, Attribute attribute)
    {
        try
        {
            return Describe(property.GetValue(attribute));
        }
        catch (TargetInvocationException ex)
        {
            return ex.InnerException!.Message; // Some DisplayAttribute properties throw when they're not set
        }
    }

    private static string Describe(object? value) => value switch
    {
        null => "null",
        Array array => $"{array.GetType()}[{string.Join(",", array.Cast<object>().Select(Describe))}]",
        Attribute attribute => $"{attribute.GetType()}({string.Join(",", attribute.GetType().GetProperties().OrderBy(p => p.Name).Where(p => p.Name != nameof(Attribute.TypeId) && p.GetIndexParameters().Length == 0).Select(p => $"{p.Name}={DescribeProperty(p, attribute)}"))})",
        double d => $"double:{BitConverter.DoubleToInt64Bits(d)}",
        float f => $"float:{BitConverter.DoubleToInt64Bits(f)}",
        _ => $"{value.GetType()}:{Convert.ToString(value, CultureInfo.InvariantCulture)}"
    };
}

public enum ManuallyRegisteredEnum
{
    A = 1
}

public enum HookedEnum
{
    A,
    B
}

[Flags]
public enum HookedFlags
{
    A = 1,
    B = 2
}

public enum StringOnlyEnum
{
    A
}

internal sealed class HookedCache : SpecializedEnumCache
{
#if SPAN
    public override bool TryParse(ReadOnlySpan<char> value, bool ignoreCase, ref byte result) => value is "Generated" ? Set<int>(ref result, 5) : base.TryParse(value, ignoreCase, ref result);
#else
    public override bool TryParse(string? value, bool ignoreCase, ref byte result) => value is "Generated" ? Set<int>(ref result, 5) : base.TryParse(value, ignoreCase, ref result);
#endif
}

internal sealed class StringOnlyCache : SpecializedEnumCache
{
    public override bool TryParse(string? value, bool ignoreCase, ref byte result) => value == "A" ? Set<int>(ref result, 0) : base.TryParse(value, ignoreCase, ref result);
}

[GenerateEnumMetadata]
public enum CaseEnum
{
    Red = 1,
    RED = 2,
    red = 3,
    Blue = 4,
    Kelvin = 5
}

[GenerateEnumMetadata, Flags]
public enum NonAsciiEnum : ushort
{
    Été = 1,
    ſun = 2,
    Sun = 4,
    @class = 8
}

[GenerateEnumMetadata]
public enum TextEnum
{
    [Description("first item"), EnumMember(Value = "first-item")]
    First = 1,
    [Description("5"), EnumMember(Value = "")]
    Numeric = 2,
    [Description("Same"), EnumMember(Value = "dup")]
    Same1 = 9,
    [Description("Same"), EnumMember(Value = "dup")]
    Same2 = 4,
    [Description("same"), EnumMember(Value = "DUP")]
    Same3 = 6,
    [Description(" padded "), EnumMember]
    Padded = 7,
    [Description, EnumMember(Value = null)]
    Empty = 8,
    [Description(null!)]
    Null = 10,
    [Description("alias of first")]
    Alias = 1,
    None = 0
}

[GenerateEnumMetadata, Flags]
public enum TextFlags : byte
{
    [Description("can read"), EnumMember(Value = "r")]
    Read = 1,
    [Description("can write"), EnumMember(Value = "w")]
    Write = 2,
    [Description("a, b"), EnumMember(Value = "rw")]
    ReadWrite = 3
}

// The second description is only known at runtime and is the same as the first's
[GenerateEnumMetadata]
public enum DerivedDescriptionEnum
{
    [Description("same")]
    A,
    [Runtime]
    B
}

public sealed class RuntimeAttribute : DescriptionAttribute
{
    public override string Description => "same";
}

[GenerateEnumMetadata]
public enum SameLengthEnum
{
    A0, A1, A2, A3, A4, A5, A6, A7, A8, A9
}

[GenerateEnumMetadata]
public enum EmptyEnum
{
}

[GenerateEnumMetadata]
[Obsolete("Error", error: true)]
public enum ObsoleteEnum
{
    [Obsolete("Member")]
    A
}

[GenerateEnumMetadata, SevenValidator(7)]
public enum ValidatedEnum
{
    A,
    B
}

internal sealed class SevenValidatorAttribute : Attribute, IEnumValidatorAttribute<ValidatedEnum>
{
    private readonly int _valid;

    public SevenValidatorAttribute(int valid) => _valid = valid;

    public bool IsValid(ValidatedEnum value) => (int)value == _valid;
}

[GenerateEnumMetadata]
internal enum AttributeArgumentsEnum : long
{
    None = long.MinValue,
    [Arguments("quote \" slash \\ line\r\n tab\t \u2028 \0 {0}", 'c', true, byte.MaxValue, -1, long.MinValue, ulong.MaxValue, float.Epsilon, double.MaxValue)]
    Scalars = long.MaxValue,
    [Arguments(null!, '\'', false, 0, int.MinValue, -1, 0, float.NaN, double.NegativeInfinity, Named = (byte)3, @class = new[] { "a", null! })]
    SpecialValues = 1,
    [Arguments("", '\0', false, 0, 0, 0, 0, -0f, -0d, Named = new object[] { 1, "two", DayOfWeek.Friday, typeof(Dictionary<,>), new[] { 1.5 }, null! })]
    ObjectArray = 1,
    [PrimaryEnumMember]
    [Overloaded(1L), Overloaded((short)1), Overloaded(1, 2, 3), Overloaded(typeof(List<int[]>)), Overloaded((DayOfWeek)(-5)), Overloaded(new int[0])]
    Overloads = 1,
    [Omitted, Overloaded('x')]
    Conditional = 2
}

[AttributeUsage(AttributeTargets.Field)]
internal sealed class ArgumentsAttribute : Attribute
{
    public ArgumentsAttribute(string s, char c, bool b, byte by, int i, long l, ulong ul, float f, double d)
        => Values = [s, c, b, by, i, l, ul, f, d];

    public object?[] Values { get; }

    public object? Named { get; set; }

    public string[]? @class { get; set; }
}

[AttributeUsage(AttributeTargets.Field, AllowMultiple = true)]
internal sealed class OverloadedAttribute : Attribute
{
    public OverloadedAttribute(long value) => Value = value;

    public OverloadedAttribute(short value) => Value = value;

    public OverloadedAttribute(object value, string optional = "optional") => Value = new[] { value, optional };

    public OverloadedAttribute(params int[] values) => Value = values;

    public object Value { get; }
}

[System.Diagnostics.Conditional("NEVER_DEFINED")]
[AttributeUsage(AttributeTargets.Field)]
internal sealed class OmittedAttribute : Attribute
{
}

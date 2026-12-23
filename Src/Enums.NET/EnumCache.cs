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
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using System.Text;
using System.Threading;
using EnumsNET.CompilerServices;
using EnumsNET.Numerics;
#if NET7_0_OR_GREATER
using System.Numerics;
#endif

#if SPAN_PARSE
using ParseType = System.ReadOnlySpan<char>;
#else
using ParseType = System.String;
#endif

namespace EnumsNET;

internal abstract class EnumCache : SpecializedEnumCache
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected static bool IsNumeric(ParseType value)
    {
        char firstChar;
        return value.Length > 0 && (((firstChar = value[0]) - (uint)'0') <= 9U || firstChar == '-' || firstChar == '+');
    }

    public readonly Type EnumType;
    public readonly Type UnderlyingType;
    public readonly TypeCode TypeCode;
    public readonly bool IsFlagEnum;
    internal SpecializedEnumCache Specialized; // This, or source generated code that delegates to this
    private protected readonly bool _hasDuplicateValues;
    private IReadOnlyList<string>? _names;
    private IValuesContainer? _values;
    private IReadOnlyList<EnumMember>? _members;
    private EnumComparer? _enumComparer;

    internal EnumCache? Next;

    protected EnumCache(Type enumType, Type underlyingType, bool isFlagEnum, bool hasDuplicateValues)
    {
        EnumType = enumType;
        UnderlyingType = underlyingType;
        TypeCode = Type.GetTypeCode(underlyingType);
        IsFlagEnum = isFlagEnum;
        Specialized = this;
        _hasDuplicateValues = hasDuplicateValues;
    }

    public IReadOnlyList<EnumMember> GetMembers(EnumMemberSelection selection)
    {
        var cached = selection == EnumMemberSelection.All || (selection == EnumMemberSelection.Distinct && !_hasDuplicateValues);
        IReadOnlyList<EnumMember>? members;
        if (!cached || (members = _members) == null)
        {
            members = GetMembersInternal(selection, cached);
            if (cached)
            {
                members = Interlocked.CompareExchange(ref _members, members, null) ?? members;
            }
        }
        return members;
    }

    public IReadOnlyList<string> GetNames(EnumMemberSelection selection)
    {
        var cached = selection == EnumMemberSelection.All || (selection == EnumMemberSelection.Distinct && !_hasDuplicateValues);
        IReadOnlyList<string>? names;
        if (!cached || (names = _names) == null)
        {
            names = GetNamesInternal(selection, cached);
            if (cached)
            {
                names = Interlocked.CompareExchange(ref _names, names, null) ?? names;
            }
        }
        return names;
    }

    public IValuesContainer GetValues(EnumMemberSelection selection)
    {
        var cached = selection == EnumMemberSelection.All || (selection == EnumMemberSelection.Distinct && !_hasDuplicateValues);
        IValuesContainer? values;
        if (!cached || (values = _values) == null)
        {
            values = GetValuesInternal(selection, cached);
            if (cached)
            {
                values = Interlocked.CompareExchange(ref _values, values, null) ?? values;
            }
        }
        return values;
    }

    public EnumComparer EnumComparer
    {
        get
        {
            var enumComparer = _enumComparer;
            return enumComparer ?? Interlocked.CompareExchange(ref _enumComparer, enumComparer = GetEnumComparer(), null) ?? enumComparer;
        }
    }

    protected abstract EnumComparer GetEnumComparer();
    public abstract string AsString(ref byte value);
    public abstract string AsString(ref byte value, string format);
    public abstract string? AsString(ref byte value, EnumFormat format);
    public abstract string? AsString(ref byte value, ValueCollection<EnumFormat> formats);
    public abstract string AsString(object value);
    public abstract string AsString(object value, string format);
    public abstract string? AsString(object value, EnumFormat format);
    public abstract string? AsString(object value, ValueCollection<EnumFormat> formats);
    public abstract void CombineFlags(ref byte value, ref byte otherFlags, ref byte result);
    public abstract void CombineFlags(ref byte flag0, ref byte flag1, ref byte flag2, ref byte result);
    public abstract void CombineFlags(ref byte flag0, ref byte flag1, ref byte flag2, ref byte flag3, ref byte result);
    public abstract void CombineFlags(ref byte flag0, ref byte flag1, ref byte flag2, ref byte flag3, ref byte flag4, ref byte result);
    public abstract object CombineFlags(IEnumerable<object?>? flags, bool isNullable);
    public abstract object CombineFlags(object value, object otherFlags);
    public abstract void CommonFlags(ref byte value, ref byte otherFlags, ref byte result);
    public abstract object CommonFlags(object value, object otherFlags);
    public abstract int CompareTo(ref byte value, ref byte other);
    public abstract int CompareTo(object value, object other);
    public abstract bool Equals(ref byte value, ref byte other);
    public new abstract bool Equals(object value, object other);
    public abstract string? FormatFlags(ref byte value, string? delimiter, ValueCollection<EnumFormat> formats);
    public abstract string? FormatFlags(object value, string? delimiter, ValueCollection<EnumFormat> formats);
    public abstract void GetAllFlags(ref byte result);
    public abstract object GetAllFlags();
    public abstract int GetFlagCount();
    public abstract int GetFlagCount(ref byte value);
    public abstract int GetFlagCount(object value);
    public abstract int GetFlagCount(ref byte value, ref byte otherFlags);
    public abstract int GetFlagCount(object value, object otherFlags);
    public abstract IReadOnlyList<EnumMember> GetFlagMembers(ref byte value);
    public abstract IReadOnlyList<EnumMember> GetFlagMembers(object value);
    public abstract IValuesContainer GetFlags(ref byte value);
    public abstract IReadOnlyList<object> GetFlags(object value);
    public abstract int GetHashCode(ref byte value);
    public abstract EnumMemberInternal? GetMember(ref byte value);
    public abstract EnumMemberInternal? GetMember(object value);
    public abstract EnumMember? GetMember(ParseType value, bool ignoreCase, ValueCollection<EnumFormat> formats);
    protected abstract IReadOnlyList<EnumMember> GetMembersInternal(EnumMemberSelection selection, bool cached);
    public abstract int GetMemberCount(EnumMemberSelection selection);
    protected abstract IReadOnlyList<string> GetNamesInternal(EnumMemberSelection selection, bool cached);
    public abstract object GetUnderlyingValue(ref byte value);
    public abstract object GetUnderlyingValue(object value);
    protected abstract IValuesContainer GetValuesInternal(EnumMemberSelection selection, bool cached);
    public abstract bool HasAllFlags(ref byte value);
    public abstract bool HasAllFlags(object value);
    public abstract bool HasAllFlags(ref byte value, ref byte otherFlags);
    public abstract bool HasAllFlags(object value, object otherFlags);
    public abstract bool HasAnyFlags(ref byte value);
    public abstract bool HasAnyFlags(object value);
    public abstract bool HasAnyFlags(ref byte value, ref byte otherFlags);
    public abstract bool HasAnyFlags(object value, object otherFlags);
    public abstract bool IsDefined(ref byte value);
    public abstract bool IsDefined(object value);
    public abstract bool IsValid(ref byte value, EnumValidation validation);
    public abstract bool IsValid(object value, EnumValidation validation);
    public abstract bool IsValidFlagCombination(ref byte value);
    public abstract bool IsValidFlagCombination(object value);
    public abstract void Parse(ParseType value, bool ignoreCase, ValueCollection<EnumFormat> formats, ref byte result);
    public abstract object Parse(ParseType value, bool ignoreCase, ValueCollection<EnumFormat> formats);
    public abstract object Parse(ParseType value, bool ignoreCase);
    public abstract void ParseFlags(ParseType value, bool ignoreCase, string? delimiter, ValueCollection<EnumFormat> formats, ref byte result);
    public abstract object ParseFlags(ParseType value, bool ignoreCase, string? delimiter, ValueCollection<EnumFormat> formats);
    public abstract void RemoveFlags(ref byte value, ref byte otherFlags, ref byte result);
    public abstract object RemoveFlags(object value, object otherFlags);
    public abstract byte ToByte(ref byte value);
    public abstract byte ToByte(object value);
    public abstract void ToggleFlags(ref byte value, ref byte result);
    public abstract object ToggleFlags(object value);
    public abstract void ToggleFlags(ref byte value, ref byte otherFlags, ref byte result);
    public abstract object ToggleFlags(object value, object otherFlags);
    public abstract short ToInt16(ref byte value);
    public abstract short ToInt16(object value);
    public abstract int ToInt32(ref byte value);
    public abstract int ToInt32(object value);
    public abstract long ToInt64(ref byte value);
    public abstract long ToInt64(object value);
    public abstract void ToObject(ulong value, EnumValidation validation, ref byte result);
    public abstract object ToObject(ulong value, EnumValidation validation);
    public abstract void ToObject(object value, EnumValidation validation, ref byte result);
    public abstract object ToObject(object value, EnumValidation validation);
    public abstract void ToObject(long value, EnumValidation validation, ref byte result);
    public abstract object ToObject(long value, EnumValidation validation);
    public abstract sbyte ToSByte(ref byte value);
    public abstract sbyte ToSByte(object value);
    public abstract ushort ToUInt16(ref byte value);
    public abstract ushort ToUInt16(object value);
    public abstract uint ToUInt32(ref byte value);
    public abstract uint ToUInt32(object value);
    public abstract ulong ToUInt64(ref byte value);
    public abstract ulong ToUInt64(object value);
#if SPAN
    public abstract bool TryFormat(ref byte value, Span<char> destination, out int charsWritten);
    public abstract bool TryFormat(object value, Span<char> destination, out int charsWritten);
    public abstract bool TryFormat(ref byte value, Span<char> destination, out int charsWritten, ReadOnlySpan<char> format);
    public abstract bool TryFormat(object value, Span<char> destination, out int charsWritten, ReadOnlySpan<char> format);
    public abstract bool TryFormat(ref byte value, Span<char> destination, out int charsWritten, ValueCollection<EnumFormat> formats);
    public abstract bool TryFormat(object value, Span<char> destination, out int charsWritten, ValueCollection<EnumFormat> formats);
    public abstract bool TryFormatFlags(ref byte value, Span<char> destination, out int charsWritten, ReadOnlySpan<char> delimiter, ValueCollection<EnumFormat> formats);
    public abstract bool TryFormatFlags(object value, Span<char> destination, out int charsWritten, ReadOnlySpan<char> delimiter, ValueCollection<EnumFormat> formats);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool TryWriteNonNullableStringToSpan(string str, Span<char> destination, out int charsWritten)
    {
        var success = str.AsSpan().TryCopyTo(destination);
        charsWritten = success ? str.Length : 0;
        return success;
    }
#endif
    public abstract bool TryParse(
#if SPAN_PARSE
        ReadOnlySpan<char>
#else
        string?
#endif
        value, bool ignoreCase, ref byte result, ValueCollection<EnumFormat> formats);
    public abstract bool TryParse(
#if SPAN_PARSE
        ReadOnlySpan<char>
#else
        string?
#endif
        value, bool ignoreCase, out object? result, ValueCollection<EnumFormat> formats);
    public abstract bool TryParse(
#if SPAN_PARSE
        ReadOnlySpan<char>
#else
        string?
#endif
        value, bool ignoreCase, out object? result);
    public abstract bool TryParseFlags(
#if SPAN_PARSE
        ReadOnlySpan<char>
#else
        string?
#endif
        value, bool ignoreCase, string? delimiter, ref byte result, ValueCollection<EnumFormat> formats);
    public abstract bool TryParseFlags(
#if SPAN_PARSE
        ReadOnlySpan<char>
#else
        string?
#endif
        value, bool ignoreCase, string? delimiter, out object? result, ValueCollection<EnumFormat> formats);
    public abstract bool TryToObject(ulong value, ref byte result, EnumValidation validation);
    public abstract bool TryToObject(ulong value, out object? result, EnumValidation validation);
    public abstract bool TryToObject(object? value, ref byte result, EnumValidation validation);
    public abstract bool TryToObject(object? value, out object? result, EnumValidation validation);
    public abstract bool TryToObject(long value, ref byte result, EnumValidation validation);
    public abstract bool TryToObject(long value, out object? result, EnumValidation validation);
    public abstract void Validate(ref byte value, string paramName, EnumValidation validation);
    public abstract object Validate(object value, string paramName, EnumValidation validation);
}

internal abstract class EnumCache<TUnderlying, TUnderlyingOperations> : EnumCache
    where TUnderlying : struct, IComparable<TUnderlying>, IEquatable<TUnderlying>, IConvertible
#if NET7_0_OR_GREATER
    , IBinaryInteger<TUnderlying>
#endif
    where TUnderlyingOperations : struct, IUnderlyingOperations<TUnderlying>
{
    internal readonly IEnumBridge<TUnderlying, TUnderlyingOperations> EnumBridge;
    private readonly bool _isContiguous;
    private bool? _hasCustomValidator;
    private readonly TUnderlying _allFlags;
    private protected readonly TUnderlying _maxDefined;
    private protected readonly TUnderlying _minDefined;
    private readonly EnumMemberInternal<TUnderlying, TUnderlyingOperations>?[] _buckets; // A hash bucket for lookups by value
    private readonly EnumMemberInternal<TUnderlying, TUnderlyingOperations>[] _members;
    private readonly int _distinctCount;
    private EnumMemberParser?[] _enumMemberParsers = [];

    protected EnumCache(Type enumType, IEnumBridge<TUnderlying, TUnderlyingOperations> enumBridge, bool isFlagEnum, EnumMemberInternal<TUnderlying, TUnderlyingOperations>[] members, EnumMemberInternal<TUnderlying, TUnderlyingOperations>?[] buckets, TUnderlying allFlags, int distinctCount, bool isContiguous)
        : base(enumType, typeof(TUnderlying), isFlagEnum, distinctCount != members.Length)
    {
        EnumBridge = enumBridge;
        _members = members;
        _buckets = buckets;
        _allFlags = allFlags;
        _distinctCount = distinctCount;
        _isContiguous = isContiguous;
        if (members.Length > 0)
        {
            _maxDefined = members[members.Length - 1].Value;
            _minDefined = members[0].Value;
        }
        foreach (var member in members)
        {
            member.EnumCache = this;
        }
    }

    #region Standard Enum Operations
    #region Type Methods
    protected sealed override EnumComparer GetEnumComparer() => EnumBridge.GetEnumComparer(this);

    public sealed override int GetMemberCount(EnumMemberSelection selection)
    {
        if (selection is EnumMemberSelection.All or EnumMemberSelection.DisplayOrder or EnumMemberSelection.DefinitionOrder)
        {
            return _members.Length;
        }
        if (selection.HasAnyFlags(EnumMemberSelection.Flags))
        {
            return GetFlagCount();
        }
        if (selection.HasAnyFlags(EnumMemberSelection.Distinct))
        {
            return _distinctCount;
        }
        throw new ArgumentException($"invalid value of {selection.AsString()} for EnumMemberSelection", nameof(selection));
    }

    protected sealed override IReadOnlyList<EnumMember> GetMembersInternal(EnumMemberSelection selection, bool cached) => EnumBridge.CreateMembersContainer(GetMembersInternal(selection), GetMemberCount(selection), cached);

    protected sealed override IReadOnlyList<string> GetNamesInternal(EnumMemberSelection selection, bool cached) => new NamesContainer(GetMembersInternal(selection), GetMemberCount(selection), cached);

    protected sealed override IValuesContainer GetValuesInternal(EnumMemberSelection selection, bool cached) => EnumBridge.CreateValuesContainer(GetMembersInternal(selection), GetMemberCount(selection), cached);

    private IEnumerable<EnumMemberInternal<TUnderlying, TUnderlyingOperations>> GetMembersInternal(EnumMemberSelection selection)
    {
        IEnumerable<EnumMemberInternal<TUnderlying, TUnderlyingOperations>> members;
        if (selection is EnumMemberSelection.All or EnumMemberSelection.DisplayOrder or EnumMemberSelection.DefinitionOrder)
        {
            members = _members;
        }
        else if (selection.HasAnyFlags(EnumMemberSelection.Flags))
        {
            members = EnumerateFlagMembers(_allFlags);
        }
        else if (selection.HasAnyFlags(EnumMemberSelection.Distinct))
        {
            members = _hasDuplicateValues ? _members.Distinct() : _members;
        }
        else
        {
            throw new ArgumentException($"invalid value of {selection.AsString()} for EnumMemberSelection", nameof(selection));
        }
        return selection.HasAnyFlags(EnumMemberSelection.DisplayOrder)
            ? members.OrderBy(m => m.Attributes.Get<DisplayAttribute>()?.GetOrder() ?? int.MaxValue)
            : selection.HasAnyFlags(EnumMemberSelection.DefinitionOrder)
                ? members.OrderBy(m => m.DefinitionIndex)
                : members;
    }
    #endregion

    #region ToObject
    public sealed override void ToObject(ulong value, EnumValidation validation, ref byte result)
    {
        ref TUnderlying underlying = ref UnsafeUtility.As<byte, TUnderlying>(ref result);
        underlying = ToObjectInternal(value, validation);
    }

    public sealed override object ToObject(ulong value, EnumValidation validation) => EnumBridge.ToObjectUnchecked(ToObjectInternal(value, validation));

    public sealed override void ToObject(object value, EnumValidation validation, ref byte result)
    {
        ref TUnderlying underlying = ref UnsafeUtility.As<byte, TUnderlying>(ref result);
        underlying = ToObjectInternal(value, validation);
    }

    public sealed override object ToObject(object value, EnumValidation validation) => EnumBridge.ToObjectUnchecked(ToObjectInternal(value, validation));

    public sealed override void ToObject(long value, EnumValidation validation, ref byte result)
    {
        ref TUnderlying underlying = ref UnsafeUtility.As<byte, TUnderlying>(ref result);
        underlying = ToObjectInternal(value, validation);
    }

    public sealed override object ToObject(long value, EnumValidation validation) => EnumBridge.ToObjectUnchecked(ToObjectInternal(value, validation));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TUnderlying ToObject(object value) => EnumBridge.IsEnum(value) ?? ToObjectNoInlining(value);

    [MethodImpl(MethodImplOptions.NoInlining)]
    public TUnderlying ToObjectNoInlining(object value)
    {
        if (value is TUnderlying u)
        {
            return u;
        }

        Preconditions.NotNull(value, nameof(value));

        var type = value.GetType();

        return Type.GetTypeCode(Nullable.GetUnderlyingType(type) ?? type) switch
        {
            TypeCode.Char => ToObject((char)value),
            TypeCode.SByte => ToObject((sbyte)value),
            TypeCode.Byte => ToObject((byte)value),
            TypeCode.Int16 => ToObject((short)value),
            TypeCode.UInt16 => ToObject((ushort)value),
            TypeCode.Int32 => ToObject((int)value),
            TypeCode.UInt32 => ToObject((uint)value),
            TypeCode.Int64 => ToObject((long)value),
            TypeCode.UInt64 => ToObject((ulong)value),
            TypeCode.String => ParseInternal((string)value, false),
            _ => throw new ArgumentException($"value is not type {EnumType}, SByte, Int16, Int32, Int64, Byte, UInt16, UInt32, UInt64, Char, or String."),
        };
    }

    public TUnderlying ToObjectInternal(object value, EnumValidation validation)
    {
        var v = EnumBridge.IsEnum(value);
        if (v.HasValue)
        {
            Validate(v.GetValueOrDefault(), nameof(value), validation);
            return v.GetValueOrDefault();
        }

        if (value is TUnderlying u)
        {
            Validate(u, nameof(value), validation);
            return u;
        }

        Preconditions.NotNull(value, nameof(value));

        var type = value.GetType();

        switch (Type.GetTypeCode(Nullable.GetUnderlyingType(type) ?? type))
        {
            case TypeCode.Char:
                return ToObjectInternal((char)value, validation);
            case TypeCode.SByte:
                return ToObjectInternal((sbyte)value, validation);
            case TypeCode.Byte:
                return ToObjectInternal((byte)value, validation);
            case TypeCode.Int16:
                return ToObjectInternal((short)value, validation);
            case TypeCode.UInt16:
                return ToObjectInternal((ushort)value, validation);
            case TypeCode.Int32:
                return ToObjectInternal((int)value, validation);
            case TypeCode.UInt32:
                return ToObjectInternal((uint)value, validation);
            case TypeCode.Int64:
                return ToObjectInternal((long)value, validation);
            case TypeCode.UInt64:
                return ToObjectInternal((ulong)value, validation);
            case TypeCode.String:
                var result = ParseInternal((string)value, false);
                Validate(result, nameof(value), validation);
                return result;
        }
        throw new ArgumentException($"value is not type {EnumType}, SByte, Int16, Int32, Int64, Byte, UInt16, UInt32, UInt64, Char, or String.");
    }

    public TUnderlying ToObject(long value)
    {
        TUnderlyingOperations operations = default;
        if (!operations.IsInValueRange(value))
        {
            throw new OverflowException("value is outside the underlying type's value range");
        }

        return operations.Create(value);
    }

    public TUnderlying ToObjectInternal(long value, EnumValidation validation)
    {
        TUnderlyingOperations operations = default;
        if (!operations.IsInValueRange(value))
        {
            throw new OverflowException("value is outside the underlying type's value range");
        }

        var result = operations.Create(value);
        Validate(result, nameof(value), validation);
        return result;
    }

    public TUnderlying ToObject(ulong value)
    {
        TUnderlyingOperations operations = default;
        if (!operations.IsInValueRange(value))
        {
            throw new OverflowException("value is outside the underlying type's value range");
        }

        return operations.Create((long)value);
    }

    public TUnderlying ToObjectInternal(ulong value, EnumValidation validation)
    {
        TUnderlyingOperations operations = default;
        if (!operations.IsInValueRange(value))
        {
            throw new OverflowException("value is outside the underlying type's value range");
        }

        var result = operations.Create((long)value);
        Validate(result, nameof(value), validation);
        return result;
    }

    public sealed override bool TryToObject(object? value, ref byte result, EnumValidation validation)
    {
        if (TryToObject(value, out var r, validation))
        {
            ref TUnderlying underlying = ref UnsafeUtility.As<byte, TUnderlying>(ref result);
            underlying = r;
            return true;
        }
        return false;
    }

    public sealed override bool TryToObject(object? value, out object? result, EnumValidation validation)
    {
        if (TryToObject(value, out var r, validation))
        {
            result = EnumBridge.ToObjectUnchecked(r);
            return true;
        }
        result = default;
        return false;
    }

    public sealed override bool TryToObject(long value, ref byte result, EnumValidation validation)
    {
        if (TryToObject(value, out var r, validation))
        {
            ref TUnderlying underlying = ref UnsafeUtility.As<byte, TUnderlying>(ref result);
            underlying = r;
            return true;
        }
        return false;
    }

    public sealed override bool TryToObject(long value, out object? result, EnumValidation validation)
    {
        if (TryToObject(value, out var r, validation))
        {
            result = EnumBridge.ToObjectUnchecked(r);
            return true;
        }
        result = default;
        return false;
    }

    public sealed override bool TryToObject(ulong value, ref byte result, EnumValidation validation)
    {
        if (TryToObject(value, out var r, validation))
        {
            ref TUnderlying underlying = ref UnsafeUtility.As<byte, TUnderlying>(ref result);
            underlying = r;
            return true;
        }
        return false;
    }

    public sealed override bool TryToObject(ulong value, out object? result, EnumValidation validation)
    {
        if (TryToObject(value, out var r, validation))
        {
            result = EnumBridge.ToObjectUnchecked(r);
            return true;
        }
        result = default;
        return false;
    }

    public bool TryToObject(object? value, out TUnderlying result, EnumValidation validation)
    {
        if (value != null)
        {
            var v = EnumBridge.IsEnum(value);
            if (v.HasValue)
            {
                result = v.GetValueOrDefault();
                return IsValid(result, validation);
            }

            if (value is TUnderlying u)
            {
                result = u;
                return IsValid(u, validation);
            }

            var type = value.GetType();

            switch (Type.GetTypeCode(Nullable.GetUnderlyingType(type) ?? type))
            {
                case TypeCode.Char:
                    return TryToObject((char)value, out result, validation);
                case TypeCode.SByte:
                    return TryToObject((sbyte)value, out result, validation);
                case TypeCode.Byte:
                    return TryToObject((byte)value, out result, validation);
                case TypeCode.Int16:
                    return TryToObject((short)value, out result, validation);
                case TypeCode.UInt16:
                    return TryToObject((ushort)value, out result, validation);
                case TypeCode.Int32:
                    return TryToObject((int)value, out result, validation);
                case TypeCode.UInt32:
                    return TryToObject((uint)value, out result, validation);
                case TypeCode.Int64:
                    return TryToObject((long)value, out result, validation);
                case TypeCode.UInt64:
                    return TryToObject((ulong)value, out result, validation);
                case TypeCode.String:
                    if (TryParse((string)value, false, out result))
                    {
                        return IsValid(result, validation);
                    }
                    break;
            }
        }
        result = default;
        return false;
    }

    public bool TryToObject(long value, out TUnderlying result, EnumValidation validation)
    {
        TUnderlyingOperations operations = default;
        if (operations.IsInValueRange(value))
        {
            result = operations.Create(value);
            return IsValid(result, validation);
        }
        result = default;
        return false;
    }

    public bool TryToObject(ulong value, out TUnderlying result, EnumValidation validation)
    {
        TUnderlyingOperations operations = default;
        if (operations.IsInValueRange(value))
        {
            result = operations.Create((long)value);
            return IsValid(result, validation);
        }
        result = default;
        return false;
    }
    #endregion

    #region All Values Main Methods
    public sealed override bool IsValid(ref byte value, EnumValidation validation) => IsValid(UnsafeUtility.As<byte, TUnderlying>(ref value), validation);

    public sealed override bool IsValid(object value, EnumValidation validation) => IsValid(ToObject(value), validation);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsValid(TUnderlying value, EnumValidation validation) => validation switch
    {
        EnumValidation.None => true,
        EnumValidation.Default => (_hasCustomValidator ??= EnumBridge.HasEnumValidatorAttribute()) ? EnumBridge.CustomValidate(value) : (IsFlagEnum && IsValidFlagCombination(value)) || IsDefined(value),
        EnumValidation.IsDefined => IsDefined(value),
        EnumValidation.IsValidFlagCombination => IsValidFlagCombination(value),
        _ => validation.Validate(nameof(validation)) != validation
    };

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDefined(TUnderlying value) => _isContiguous ? default(TUnderlyingOperations).InRange(value, _minDefined, _maxDefined) : GetMember(value) != null;

    public sealed override void Validate(ref byte value, string paramName, EnumValidation validation) => Validate(UnsafeUtility.As<byte, TUnderlying>(ref value), paramName, validation);

    public sealed override object Validate(object value, string paramName, EnumValidation validation)
    {
        var underlying = ToObject(value);
        Validate(underlying, paramName, validation);
        return EnumBridge.ToObjectUnchecked(underlying);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Validate(TUnderlying value, string paramName, EnumValidation validation)
    {
        if (!IsValid(value, validation))
        {
            throw new ArgumentException($"invalid value of {AsString(value)} for {EnumType}", paramName);
        }
    }

    public sealed override string AsString(ref byte value, string format) => AsStringInternal(UnsafeUtility.As<byte, TUnderlying>(ref value), null, format);

    public sealed override string AsString(object value, string format) => AsStringInternal(ToObject(value), null, format);

    public sealed override string? AsString(ref byte value, EnumFormat format) => AsString(UnsafeUtility.As<byte, TUnderlying>(ref value), format);

    public sealed override string? AsString(object value, EnumFormat format) => AsString(ToObject(value), format);

    public sealed override string? AsString(ref byte value, ValueCollection<EnumFormat> formats) => AsStringInternal(UnsafeUtility.As<byte, TUnderlying>(ref value), null, formats);

    public sealed override string? AsString(object value, ValueCollection<EnumFormat> formats) => AsStringInternal(ToObject(value), null, formats);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string AsString(TUnderlying value)
    {
        var member = GetMember(value);
        return IsFlagEnum ? FormatFlagsInternal(value, member, null, Enums.DefaultFormats)! : member?.Name ?? value.ToString()!;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string? AsString(TUnderlying value, EnumFormat format) => format switch
    {
        EnumFormat.DecimalValue => default(TUnderlyingOperations).ToDecimalString(value),
        EnumFormat.HexadecimalValue => default(TUnderlyingOperations).ToHexadecimalString(value),
        EnumFormat.UnderlyingValue => value.ToString(),
        EnumFormat.Name => GetMember(value)?.Name,
        EnumFormat.Description => GetMember(value)?.Attributes.Get<DescriptionAttribute>()?.Description,
        EnumFormat.EnumMemberValue => GetMember(value)?.Attributes.Get<EnumMemberAttribute>()?.Value,
        EnumFormat.DisplayName => GetMember(value)?.Attributes.Get<DisplayAttribute>()?.GetName(),
        EnumFormat.DisplayDescription => GetMember(value)?.Attributes.Get<DisplayAttribute>()?.GetDescription(),
        _ => Enums.CustomEnumMemberFormat(GetMember(value)?.EnumMember, format.Validate(nameof(format)))
    };

    internal string AsStringInternal(TUnderlying value, EnumMemberInternal<TUnderlying, TUnderlyingOperations>? member, string format)
    {
        if (format.Length == 1)
        {
            switch (format[0])
            {
                case 'G':
                case 'g':
                    return IsFlagEnum ? FormatFlagsInternal(value, member ?? GetMember(value), null, Enums.DefaultFormats)! : (member ?? GetMember(value))?.Name ?? value.ToString()!;
                case 'F':
                case 'f':
                    return FormatFlagsInternal(value, member ?? GetMember(value), null, Enums.DefaultFormats)!;
                case 'D':
                case 'd':
                    return value.ToString()!;
                case 'X':
                case 'x':
                    return default(TUnderlyingOperations).ToHexadecimalString(value);
            }
        }
        throw new FormatException("format string can be only \"G\", \"g\", \"X\", \"x\", \"F\", \"f\", \"D\" or \"d\".");
    }

    internal string? AsStringInternal(TUnderlying value, ref bool isInitialized, ref EnumMemberInternal<TUnderlying, TUnderlyingOperations>? member, EnumFormat format) => format switch
    {
        EnumFormat.DecimalValue => default(TUnderlyingOperations).ToDecimalString(value),
        EnumFormat.HexadecimalValue => default(TUnderlyingOperations).ToHexadecimalString(value),
        EnumFormat.UnderlyingValue => value.ToString(),
        EnumFormat.Name => TryInitializeMember(value, ref isInitialized, ref member)?.Name,
        EnumFormat.Description => TryInitializeMember(value, ref isInitialized, ref member)?.Attributes.Get<DescriptionAttribute>()?.Description,
        EnumFormat.EnumMemberValue => TryInitializeMember(value, ref isInitialized, ref member)?.Attributes.Get<EnumMemberAttribute>()?.Value,
        EnumFormat.DisplayName => TryInitializeMember(value, ref isInitialized, ref member)?.Attributes.Get<DisplayAttribute>()?.GetName(),
        EnumFormat.DisplayDescription => TryInitializeMember(value, ref isInitialized, ref member)?.Attributes.Get<DisplayAttribute>()?.GetDescription(),
        _ => Enums.CustomEnumMemberFormat(TryInitializeMember(value, ref isInitialized, ref member)?.EnumMember, format.Validate(nameof(format)))
    };

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private EnumMemberInternal<TUnderlying, TUnderlyingOperations>? TryInitializeMember(TUnderlying value, ref bool isInitialized, ref EnumMemberInternal<TUnderlying, TUnderlyingOperations>? member)
    {
        if (!isInitialized)
        {
            member = GetMember(value);
            isInitialized = true;
        }
        return member;
    }

    internal string? AsStringInternal(TUnderlying value, EnumMemberInternal<TUnderlying, TUnderlyingOperations>? member, ValueCollection<EnumFormat> formats)
    {
        var isInitialized = member != null;
        foreach (var format in formats)
        {
            var formattedValue = AsStringInternal(value, ref isInitialized, ref member, format);
            if (formattedValue != null)
            {
                return formattedValue;
            }
        }
        return null;
    }

#if SPAN
    public sealed override bool TryFormat(ref byte value, Span<char> destination, out int charsWritten, ReadOnlySpan<char> format) => TryFormatInternal(UnsafeUtility.As<byte, TUnderlying>(ref value), null, destination, out charsWritten, format);

    public sealed override bool TryFormat(object value, Span<char> destination, out int charsWritten, ReadOnlySpan<char> format) => TryFormatInternal(ToObject(value), null, destination, out charsWritten, format);

    internal bool TryFormatInternal(TUnderlying value, EnumMemberInternal<TUnderlying, TUnderlyingOperations>? member, Span<char> destination, out int charsWritten, ReadOnlySpan<char> format)
    {
        if (format.Length == 1)
        {
            switch (format[0])
            {
                case 'G':
                case 'g':
                    member ??= GetMember(value);
                    if (IsFlagEnum)
                    {
                        return TryFormatFlagsInternal(value, member, destination, out charsWritten, default, Enums.DefaultFormats);
                    }
                    if (member != null)
                    {
                        return TryWriteNonNullableStringToSpan(member.Name, destination, out charsWritten);
                    }
                    return default(TUnderlyingOperations).TryFormat(value, destination, out charsWritten);
                case 'F':
                case 'f':
                    return TryFormatFlagsInternal(value, member ?? GetMember(value), destination, out charsWritten, default, Enums.DefaultFormats);
                case 'D':
                case 'd':
                    return default(TUnderlyingOperations).TryFormat(value, destination, out charsWritten);
                case 'X':
                case 'x':
                    return default(TUnderlyingOperations).TryToHexadecimalString(value, destination, out charsWritten);
            }
        }
        throw new FormatException("format string can be only \"G\", \"g\", \"X\", \"x\", \"F\", \"f\", \"D\" or \"d\".");
    }

    public sealed override bool TryFormat(ref byte value, Span<char> destination, out int charsWritten, ValueCollection<EnumFormat> formats) => TryFormatInternal(UnsafeUtility.As<byte, TUnderlying>(ref value), null, destination, out charsWritten, formats);

    public sealed override bool TryFormat(object value, Span<char> destination, out int charsWritten, ValueCollection<EnumFormat> formats) => TryFormatInternal(ToObject(value), null, destination, out charsWritten, formats);

    internal bool TryFormatInternal(TUnderlying value, EnumMemberInternal<TUnderlying, TUnderlyingOperations>? member, Span<char> destination, out int charsWritten, ValueCollection<EnumFormat> formats)
    {
        var isInitialized = member != null;
        foreach (var format in formats)
        {
            var success = TryFormatInternal(value, ref isInitialized, ref member, destination, out charsWritten, format);
            if (success != null)
            {
                return success.GetValueOrDefault();
            }
        }
        charsWritten = 0;
        return true;
    }

    private bool? TryFormatInternal(TUnderlying value, ref bool isInitialized, ref EnumMemberInternal<TUnderlying, TUnderlyingOperations>? member, Span<char> destination, out int charsWritten, EnumFormat format)
    {
        switch (format)
        {
            case EnumFormat.DecimalValue:
                return default(TUnderlyingOperations).TryToDecimalString(value, destination, out charsWritten);
            case EnumFormat.HexadecimalValue:
                return default(TUnderlyingOperations).TryToHexadecimalString(value, destination, out charsWritten);
            case EnumFormat.UnderlyingValue:
                return default(TUnderlyingOperations).TryFormat(value, destination, out charsWritten);
            case EnumFormat.Name:
                var name = TryInitializeMember(value, ref isInitialized, ref member)?.Name;
                return TryWriteStringToSpan(name, destination, out charsWritten);
            case EnumFormat.Description:
                var description = TryInitializeMember(value, ref isInitialized, ref member)?.Attributes.Get<DescriptionAttribute>()?.Description;
                return TryWriteStringToSpan(description, destination, out charsWritten);
            case EnumFormat.EnumMemberValue:
                var enumMemberValue = TryInitializeMember(value, ref isInitialized, ref member)?.Attributes.Get<EnumMemberAttribute>()?.Value;
                return TryWriteStringToSpan(enumMemberValue, destination, out charsWritten);
            case EnumFormat.DisplayName:
                var displayName = TryInitializeMember(value, ref isInitialized, ref member)?.Attributes.Get<DisplayAttribute>()?.GetName();
                return TryWriteStringToSpan(displayName, destination, out charsWritten);
            case EnumFormat.DisplayDescription:
                var displayDescription = TryInitializeMember(value, ref isInitialized, ref member)?.Attributes.Get<DisplayAttribute>()?.GetDescription();
                return TryWriteStringToSpan(displayDescription, destination, out charsWritten);
            default:
                var v = Enums.CustomEnumMemberFormat(TryInitializeMember(value, ref isInitialized, ref member)?.EnumMember, format.Validate(nameof(format)));
                return TryWriteStringToSpan(v, destination, out charsWritten);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool? TryWriteStringToSpan(string? str, Span<char> destination, out int charsWritten)
    {
        if (str == null)
        {
            charsWritten = 0;
            return null;
        }
        else
        {
            return TryWriteNonNullableStringToSpan(str, destination, out charsWritten);
        }
    }
#endif

    public sealed override object GetUnderlyingValue(object value) => ToObject(value);

    public sealed override object GetUnderlyingValue(ref byte value) => UnsafeUtility.As<byte, TUnderlying>(ref value);

    public sealed override int GetHashCode(ref byte value) => UnsafeUtility.As<byte, TUnderlying>(ref value).GetHashCode();

    public sealed override bool Equals(ref byte value, ref byte other) => UnsafeUtility.As<byte, TUnderlying>(ref value).Equals(UnsafeUtility.As<byte, TUnderlying>(ref other));

    public sealed override bool Equals(object value, object other) => ToObject(value).Equals(ToObject(other));

    public sealed override int CompareTo(ref byte value, ref byte other) => UnsafeUtility.As<byte, TUnderlying>(ref value).CompareTo(UnsafeUtility.As<byte, TUnderlying>(ref other));

    public sealed override int CompareTo(object value, object other) => ToObject(value).CompareTo(ToObject(other));

    public sealed override sbyte ToSByte(ref byte value) => UnsafeUtility.As<byte, TUnderlying>(ref value).ToSByte(null);

    public sealed override sbyte ToSByte(object value) => ToObject(value).ToSByte(null);

    public sealed override byte ToByte(ref byte value) => UnsafeUtility.As<byte, TUnderlying>(ref value).ToByte(null);

    public sealed override byte ToByte(object value) => ToObject(value).ToByte(null);

    public sealed override short ToInt16(ref byte value) => UnsafeUtility.As<byte, TUnderlying>(ref value).ToInt16(null);

    public sealed override short ToInt16(object value) => ToObject(value).ToInt16(null);

    public sealed override ushort ToUInt16(ref byte value) => UnsafeUtility.As<byte, TUnderlying>(ref value).ToUInt16(null);

    public sealed override ushort ToUInt16(object value) => ToObject(value).ToUInt16(null);

    public sealed override int ToInt32(ref byte value) => UnsafeUtility.As<byte, TUnderlying>(ref value).ToInt32(null);

    public sealed override int ToInt32(object value) => ToObject(value).ToInt32(null);

    public sealed override uint ToUInt32(ref byte value) => UnsafeUtility.As<byte, TUnderlying>(ref value).ToUInt32(null);

    public sealed override uint ToUInt32(object value) => ToObject(value).ToUInt32(null);

    public sealed override long ToInt64(ref byte value) => UnsafeUtility.As<byte, TUnderlying>(ref value).ToInt64(null);

    public sealed override long ToInt64(object value) => ToObject(value).ToInt64(null);

    public sealed override ulong ToUInt64(ref byte value) => UnsafeUtility.As<byte, TUnderlying>(ref value).ToUInt64(null);

    public sealed override ulong ToUInt64(object value) => ToObject(value).ToUInt64(null);
    #endregion

    #region Defined Values Main Methods
    public override EnumMemberInternal? GetMember(ref byte value) => GetMember(UnsafeUtility.As<byte, TUnderlying>(ref value));

    public override EnumMemberInternal? GetMember(object value) => GetMember(ToObject(value));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EnumMemberInternal<TUnderlying, TUnderlyingOperations>? GetMember(TUnderlying value)
    {
        var next = _buckets[value.GetHashCode() & (_buckets.Length - 1)];
        while (next?.Value.Equals(value) == false)
        {
            next = next.Next;
        }
        return next;
    }

    public sealed override EnumMember? GetMember(ParseType value, bool ignoreCase, ValueCollection<EnumFormat> formats)
    {
        return TryParseInternal(value.Trim(), ignoreCase, out var underlying, out var member, formats)
            ? (member ?? GetMember(underlying))?.EnumMember
            : null;
    }
    #endregion

    #region Parsing
    public TUnderlying ParseInternal(ParseType value, bool ignoreCase)
    {
        if (IsFlagEnum)
        {
            return ParseFlagsInternal(value, ignoreCase);
        }

        value = value.Trim();

        if (TryParseInternal(value, ignoreCase, out var result))
        {
            return result;
        }
        if (IsNumeric(value))
        {
            throw new OverflowException("value is outside the underlying type's value range");
        }
        throw new ArgumentException($"string was not recognized as being a member of {EnumType}", nameof(value));
    }

    public bool TryParse(
#if SPAN_PARSE
        ReadOnlySpan<char>
#else
        string?
#endif
        value, bool ignoreCase, out TUnderlying result)
    {
        if (IsFlagEnum)
        {
            return TryParseFlags(value, ignoreCase, out result);
        }

        if (value != null)
        {
            value = value.Trim();

            return TryParseInternal(value, ignoreCase, out result);
        }
        result = default;
        return false;
    }

    protected bool TryParseInternal(ParseType value, bool ignoreCase, out TUnderlying result, out EnumMemberInternal<TUnderlying, TUnderlyingOperations>? member, ValueCollection<EnumFormat> formats)
    {
        Debug.Assert(formats.Count > 0);

        member = null;
        TUnderlyingOperations operations = default;
        foreach (var format in formats)
        {
            switch (format)
            {
                case EnumFormat.DecimalValue:
                    if (operations.TryParseNumber(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out result))
                    {
                        return true;
                    }
                    break;
                case EnumFormat.HexadecimalValue:
                    if (operations.TryParseNumber(value, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out result))
                    {
                        return true;
                    }
                    break;
                case EnumFormat.UnderlyingValue:
                    if (operations.TryParseNative(value, out result))
                    {
                        return true;
                    }
                    break;
                default:
                    if (GetEnumMemberParser(format).TryParse(value, ignoreCase, out member))
                    {
                        result = member.Value;
                        return true;
                    }
                    break;
            }
        }
        result = default;
        return false;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected bool TryParseInternal(ParseType value, bool ignoreCase, out TUnderlying result)
    {
        return TryParseName(value, ignoreCase, out result) || default(TUnderlyingOperations).TryParseNative(value, out result);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool TryParseName(ParseType value, bool ignoreCase, out TUnderlying result)
    {
        if (!IsNumeric(value))
        {
            if (GetEnumMemberParser(EnumFormat.Name).TryParse(value, ignoreCase, out var member))
            {
                result = member.Value;
                return true;
            }
        }
        result = default;
        return false;
    }

    // Tries the whole value as a single name before it's split. This shouldn't be used when there's a custom delimiter or format
    // as the delimiter may be part of a member's text.
    protected bool TryParseFlags(
#if SPAN_PARSE
        ReadOnlySpan<char>
#else
        string?
#endif
        value, bool ignoreCase, out TUnderlying result)
    {
        if (value != null && TryParseName(value.Trim(), ignoreCase, out result))
        {
            return true;
        }
        return TryParseFlags(value, ignoreCase, null, out result, Enums.DefaultFormats);
    }

    protected TUnderlying ParseFlagsInternal(ParseType value, bool ignoreCase) => TryParseName(value.Trim(), ignoreCase, out var result)
        ? result
        : ParseFlagsInternal(value, ignoreCase, null, Enums.DefaultFormats);

    internal void SetGeneratedCache(GeneratedEnumCache<TUnderlying> generatedCache)
    {
        generatedCache.Cache = this;
        Specialized = generatedCache;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private EnumMemberParser GetEnumMemberParser(EnumFormat format)
    {
        var index = format - EnumFormat.Name;
        var parsers = _enumMemberParsers;
        return ((uint)index < (uint)parsers.Length ? parsers[index] : null) ?? AddEnumMemberParser(format, index, parsers);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private EnumMemberParser AddEnumMemberParser(EnumFormat format, int index, EnumMemberParser?[] parsers)
    {
        format.Validate(nameof(format));

        var parser = new EnumMemberParser(format, this);
        EnumMemberParser?[] oldParsers;
        do
        {
            oldParsers = parsers;
            parsers = new EnumMemberParser?[Math.Max(oldParsers.Length, index + 1)];
            oldParsers.CopyTo(parsers, 0);
            parsers[index] = parser;
        } while ((parsers = Interlocked.CompareExchange(ref _enumMemberParsers, parsers, oldParsers)) != oldParsers);
        return parser;
    }
    #endregion
    #endregion

    #region Flag Enum Operations
    public sealed override void GetAllFlags(ref byte result)
    {
        ref TUnderlying underlying = ref UnsafeUtility.As<byte, TUnderlying>(ref result);
        underlying = _allFlags;
    }

    public sealed override object GetAllFlags() => EnumBridge.ToObjectUnchecked(_allFlags);

    #region Main Methods
    public sealed override bool IsValidFlagCombination(ref byte value) => IsValidFlagCombination(UnsafeUtility.As<byte, TUnderlying>(ref value));

    public sealed override bool IsValidFlagCombination(object value) => IsValidFlagCombination(ToObject(value));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsValidFlagCombination(TUnderlying value) =>
#if NET7_0_OR_GREATER
        (_allFlags & value) == value;
#else
        default(TUnderlyingOperations).And(_allFlags, value).Equals(value);
#endif

    public sealed override string? FormatFlags(ref byte value, string? delimiter, ValueCollection<EnumFormat> formats) => FormatFlagsInternal(UnsafeUtility.As<byte, TUnderlying>(ref value), delimiter, formats);

    public sealed override string? FormatFlags(object value, string? delimiter, ValueCollection<EnumFormat> formats) => FormatFlagsInternal(ToObject(value), delimiter, formats);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private string? FormatFlagsInternal(TUnderlying value, string? delimiter, ValueCollection<EnumFormat> formats) => FormatFlagsInternal(value, GetMember(value), delimiter, formats);

    internal string? FormatFlagsInternal(TUnderlying value, EnumMemberInternal<TUnderlying, TUnderlyingOperations>? member, string? delimiter, ValueCollection<EnumFormat> formats)
    {
        if (member != null || value.Equals(default) || !IsValidFlagCombination(value))
        {
            return AsStringInternal(value, member, formats);
        }

        if (string.IsNullOrEmpty(delimiter))
        {
            delimiter = FlagEnums.DefaultDelimiter;
        }

        var sb = new StringBuilder();
#if NET7_0_OR_GREATER
        var validValue = value & _allFlags;
        var checkForZero = validValue < TUnderlying.Zero || (validValue << 1) < validValue;
        for (var currentValue = TUnderlying.One; checkForZero ? !TUnderlying.IsZero(currentValue) : validValue >= currentValue; currentValue <<= 1)
#else
        TUnderlyingOperations operations = default;
        var validValue = operations.And(value, _allFlags);
        var checkForZero = operations.LessThan(validValue, default) || operations.LessThan(operations.LeftShift(validValue, 1), validValue);
        for (var currentValue = operations.One; checkForZero ? !currentValue.Equals(default) : !operations.LessThan(validValue, currentValue); currentValue = operations.LeftShift(currentValue, 1))
#endif
        {
            if (HasAnyFlags(validValue, currentValue))
            {
                if (sb.Length > 0)
                {
                    sb.Append(delimiter);
                }
                sb.Append(AsStringInternal(currentValue, null, formats));
            }
        }
        return sb.ToString();
    }

#if SPAN
    public sealed override bool TryFormatFlags(ref byte value, Span<char> destination, out int charsWritten, ReadOnlySpan<char> delimiter, ValueCollection<EnumFormat> formats) => TryFormatFlags(UnsafeUtility.As<byte, TUnderlying>(ref value), destination, out charsWritten, delimiter, formats);

    public sealed override bool TryFormatFlags(object value, Span<char> destination, out int charsWritten, ReadOnlySpan<char> delimiter, ValueCollection<EnumFormat> formats) => TryFormatFlags(ToObject(value), destination, out charsWritten, delimiter, formats);

    private bool TryFormatFlags(TUnderlying value, Span<char> destination, out int charsWritten, ReadOnlySpan<char> delimiter, ValueCollection<EnumFormat> formats) => TryFormatFlagsInternal(value, GetMember(value), destination, out charsWritten, delimiter, formats);

    internal bool TryFormatFlagsInternal(TUnderlying value, EnumMemberInternal<TUnderlying, TUnderlyingOperations>? member, Span<char> destination, out int charsWritten, ReadOnlySpan<char> delimiter, ValueCollection<EnumFormat> formats)
    {
        if (member != null || value.Equals(default) || !IsValidFlagCombination(value))
        {
            return TryFormatInternal(value, member, destination, out charsWritten, formats);
        }

        if (delimiter.Length == 0)
        {
            delimiter = FlagEnums.DefaultDelimiter;
        }

        Span<char> temp = stackalloc char[Math.Min(destination.Length, 256)];
        var length = Iterate(delimiter, temp, destination.Length);

        if (length >= 0)
        {
            if (length <= temp.Length)
            {
                temp[0..length].CopyTo(destination);
            }
            else
            {
                var l = Iterate(delimiter, destination, destination.Length);
                Debug.Assert(length == l);
            }
            charsWritten = length;
            return true;
        }

        charsWritten = 0;
        return false;

        int Iterate(ReadOnlySpan<char> delimiter, Span<char> dest, int maxLength)
        {
            var original = dest;
            var length = 0;
#if NET7_0_OR_GREATER
            var validValue = value & _allFlags;
            var checkForZero = validValue < TUnderlying.Zero || (validValue << 1) < validValue;
            for (var currentValue = TUnderlying.One; checkForZero ? !TUnderlying.IsZero(currentValue) : validValue >= currentValue; currentValue <<= 1)
#else
            TUnderlyingOperations operations = default;
            var validValue = operations.And(value, _allFlags);
            var checkForZero = operations.LessThan(validValue, default) || operations.LessThan(operations.LeftShift(validValue, 1), validValue);
            for (var currentValue = operations.One; checkForZero ? !currentValue.Equals(default) : !operations.LessThan(validValue, currentValue); currentValue = operations.LeftShift(currentValue, 1))
#endif
            {
                if (HasAnyFlags(value, currentValue))
                {
                    if (length > 0)
                    {
                        if (length + delimiter.Length > maxLength)
                        {
                            length = -1;
                            break;
                        }
                        if (dest.Length < delimiter.Length)
                        {
                            dest = original;
                        }
                        delimiter.CopyTo(dest);
                        dest = dest[delimiter.Length..];
                        length += delimiter.Length;
                    }
                    if (TryFormatInternal(currentValue, null, dest, out var cw, formats))
                    {
                        dest = dest[cw..];
                        length += cw;
                    }
                    else
                    {
                        dest = original;
                        if (!TryFormatInternal(currentValue, null, dest, out cw, formats) || length + cw > maxLength)
                        {
                            length = -1;
                            break;
                        }
                        dest = dest[cw..];
                        length += cw;
                    }
                }
            }
            return length;
        }
    }
#endif

    public sealed override IReadOnlyList<object> GetFlags(object value) => GetFlags(ToObject(value)).GetNonGenericContainer();

    public sealed override IValuesContainer GetFlags(ref byte value) => GetFlags(UnsafeUtility.As<byte, TUnderlying>(ref value));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IValuesContainer GetFlags(TUnderlying value) => EnumBridge.CreateValuesContainer(EnumerateFlagMembers(value), GetFlagCount(value), false);

    public sealed override IReadOnlyList<EnumMember> GetFlagMembers(ref byte value) => GetFlagMembers(UnsafeUtility.As<byte, TUnderlying>(ref value));

    public sealed override IReadOnlyList<EnumMember> GetFlagMembers(object value) => GetFlagMembers(ToObject(value));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<EnumMember> GetFlagMembers(TUnderlying value) => EnumBridge.CreateMembersContainer(EnumerateFlagMembers(value), GetFlagCount(value), false);

    private IEnumerable<EnumMemberInternal<TUnderlying, TUnderlyingOperations>> EnumerateFlagMembers(TUnderlying value)
    {
#if NET7_0_OR_GREATER
        var validValue = value & _allFlags;
        var checkForZero = validValue < TUnderlying.Zero || (validValue << 1) < validValue;
        for (var currentValue = TUnderlying.One; checkForZero ? !TUnderlying.IsZero(currentValue) : validValue >= currentValue; currentValue <<= 1)
#else
        TUnderlyingOperations operations = default;
        var validValue = operations.And(value, _allFlags);
        var checkForZero = operations.LessThan(validValue, default) || operations.LessThan(operations.LeftShift(validValue, 1), validValue);
        for (var currentValue = operations.One; checkForZero ? !currentValue.Equals(default) : !operations.LessThan(validValue, currentValue); currentValue = operations.LeftShift(currentValue, 1))
#endif
        {
            if (HasAnyFlags(validValue, currentValue))
            {
                yield return GetMember(currentValue)!;
            }
        }
    }

    public sealed override int GetFlagCount() => default(TUnderlyingOperations).BitCount(_allFlags);

    public sealed override int GetFlagCount(ref byte value) => GetFlagCount(UnsafeUtility.As<byte, TUnderlying>(ref value));

    public sealed override int GetFlagCount(object value) => GetFlagCount(ToObject(value));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetFlagCount(TUnderlying value)
    {
        TUnderlyingOperations operations = default;

        return operations.BitCount(
#if NET7_0_OR_GREATER
            value & _allFlags
#else
            operations.And(value, _allFlags)
#endif
        );
    }

    public sealed override int GetFlagCount(ref byte value, ref byte otherFlags) => GetFlagCount(UnsafeUtility.As<byte, TUnderlying>(ref value), UnsafeUtility.As<byte, TUnderlying>(ref otherFlags));

    public sealed override int GetFlagCount(object value, object otherFlags) => GetFlagCount(ToObject(value), ToObject(otherFlags));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetFlagCount(TUnderlying value, TUnderlying otherFlags)
    {
        TUnderlyingOperations operations = default;
#if NET7_0_OR_GREATER
        return operations.BitCount(value & otherFlags & _allFlags);
#else
        return operations.BitCount(operations.And(operations.And(value, otherFlags), _allFlags));
#endif
    }

    public sealed override bool HasAnyFlags(ref byte value) => HasAnyFlags(UnsafeUtility.As<byte, TUnderlying>(ref value));

    public sealed override bool HasAnyFlags(object value) => HasAnyFlags(ToObject(value));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool HasAnyFlags(TUnderlying value) => !value.Equals(default);

    public sealed override bool HasAnyFlags(ref byte value, ref byte otherFlags) => HasAnyFlags(UnsafeUtility.As<byte, TUnderlying>(ref value), UnsafeUtility.As<byte, TUnderlying>(ref otherFlags));

    public sealed override bool HasAnyFlags(object value, object otherFlags) => HasAnyFlags(ToObject(value), ToObject(otherFlags));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool HasAnyFlags(TUnderlying value, TUnderlying otherFlags) =>
#if NET7_0_OR_GREATER
        !TUnderlying.IsZero(value & otherFlags);
#else
        !default(TUnderlyingOperations).And(value, otherFlags).Equals(default);
#endif

    public sealed override bool HasAllFlags(ref byte value) => HasAllFlags(UnsafeUtility.As<byte, TUnderlying>(ref value));

    public sealed override bool HasAllFlags(object value) => HasAllFlags(ToObject(value));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool HasAllFlags(TUnderlying value) => HasAllFlags(value, _allFlags);

    public sealed override bool HasAllFlags(ref byte value, ref byte otherFlags) => HasAllFlags(UnsafeUtility.As<byte, TUnderlying>(ref value), UnsafeUtility.As<byte, TUnderlying>(ref otherFlags));

    public sealed override bool HasAllFlags(object value, object otherFlags) => HasAllFlags(ToObject(value), ToObject(otherFlags));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool HasAllFlags(TUnderlying value, TUnderlying otherFlags) =>
#if NET7_0_OR_GREATER
        (value & otherFlags) == otherFlags;
#else
        default(TUnderlyingOperations).And(value, otherFlags).Equals(otherFlags);
#endif

    public sealed override void ToggleFlags(ref byte value, ref byte result)
    {
        ref TUnderlying underlying = ref UnsafeUtility.As<byte, TUnderlying>(ref result);
        underlying = ToggleFlags(UnsafeUtility.As<byte, TUnderlying>(ref value));
    }

    public sealed override object ToggleFlags(object value) => EnumBridge.ToObjectUnchecked(ToggleFlags(ToObject(value)));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TUnderlying ToggleFlags(TUnderlying value) =>
#if NET7_0_OR_GREATER
        value ^ _allFlags;
#else
        default(TUnderlyingOperations).Xor(value, _allFlags);
#endif

    public sealed override void ToggleFlags(ref byte value, ref byte otherFlags, ref byte result)
    {
        ref TUnderlying underlying = ref UnsafeUtility.As<byte, TUnderlying>(ref result);
        underlying = ToggleFlags(UnsafeUtility.As<byte, TUnderlying>(ref value), UnsafeUtility.As<byte, TUnderlying>(ref otherFlags));
    }

    public sealed override object ToggleFlags(object value, object otherFlags) => EnumBridge.ToObjectUnchecked(ToggleFlags(ToObject(value), ToObject(otherFlags)));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TUnderlying ToggleFlags(TUnderlying value, TUnderlying otherFlags) =>
#if NET7_0_OR_GREATER
        value ^ otherFlags;
#else
        default(TUnderlyingOperations).Xor(value, otherFlags);
#endif

    public sealed override void CommonFlags(ref byte value, ref byte otherFlags, ref byte result)
    {
        ref TUnderlying underlying = ref UnsafeUtility.As<byte, TUnderlying>(ref result);
        underlying = CommonFlags(UnsafeUtility.As<byte, TUnderlying>(ref value), UnsafeUtility.As<byte, TUnderlying>(ref otherFlags));
    }

    public sealed override object CommonFlags(object value, object otherFlags) => EnumBridge.ToObjectUnchecked(CommonFlags(ToObject(value), ToObject(otherFlags)));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TUnderlying CommonFlags(TUnderlying value, TUnderlying otherFlags) =>
#if NET7_0_OR_GREATER
        value & otherFlags;
#else
        default(TUnderlyingOperations).And(value, otherFlags);
#endif

    public sealed override void CombineFlags(ref byte value, ref byte otherFlags, ref byte result)
    {
        ref TUnderlying underlying = ref UnsafeUtility.As<byte, TUnderlying>(ref result);
#if NET7_0_OR_GREATER
        underlying = UnsafeUtility.As<byte, TUnderlying>(ref value) | UnsafeUtility.As<byte, TUnderlying>(ref otherFlags);
#else
        underlying = default(TUnderlyingOperations).Or(UnsafeUtility.As<byte, TUnderlying>(ref value), UnsafeUtility.As<byte, TUnderlying>(ref otherFlags));
#endif
    }

    public sealed override object CombineFlags(object value, object otherFlags) =>
        EnumBridge.ToObjectUnchecked(
#if NET7_0_OR_GREATER
            ToObject(value) | ToObject(otherFlags)
#else
            default(TUnderlyingOperations).Or(ToObject(value), ToObject(otherFlags))
#endif
        );

    public sealed override void CombineFlags(ref byte flag0, ref byte flag1, ref byte flag2, ref byte result)
    {
        ref TUnderlying underlying = ref UnsafeUtility.As<byte, TUnderlying>(ref result);
#if NET7_0_OR_GREATER
        underlying = UnsafeUtility.As<byte, TUnderlying>(ref flag0) | UnsafeUtility.As<byte, TUnderlying>(ref flag1) | UnsafeUtility.As<byte, TUnderlying>(ref flag2);
#else
        TUnderlyingOperations operations = default;
        underlying = operations.Or(operations.Or(UnsafeUtility.As<byte, TUnderlying>(ref flag0), UnsafeUtility.As<byte, TUnderlying>(ref flag1)), UnsafeUtility.As<byte, TUnderlying>(ref flag2));
#endif

    }

    public sealed override void CombineFlags(ref byte flag0, ref byte flag1, ref byte flag2, ref byte flag3, ref byte result)
    {
        ref TUnderlying underlying = ref UnsafeUtility.As<byte, TUnderlying>(ref result);
#if NET7_0_OR_GREATER
        underlying = UnsafeUtility.As<byte, TUnderlying>(ref flag0) | UnsafeUtility.As<byte, TUnderlying>(ref flag1) | UnsafeUtility.As<byte, TUnderlying>(ref flag2) | UnsafeUtility.As<byte, TUnderlying>(ref flag3);
#else
        TUnderlyingOperations operations = default;
        underlying = operations.Or(operations.Or(operations.Or(UnsafeUtility.As<byte, TUnderlying>(ref flag0), UnsafeUtility.As<byte, TUnderlying>(ref flag1)), UnsafeUtility.As<byte, TUnderlying>(ref flag2)), UnsafeUtility.As<byte, TUnderlying>(ref flag3));
#endif
    }

    public sealed override void CombineFlags(ref byte flag0, ref byte flag1, ref byte flag2, ref byte flag3, ref byte flag4, ref byte result)
    {
        ref TUnderlying underlying = ref UnsafeUtility.As<byte, TUnderlying>(ref result);
#if NET7_0_OR_GREATER
        underlying = UnsafeUtility.As<byte, TUnderlying>(ref flag0) | UnsafeUtility.As<byte, TUnderlying>(ref flag1) | UnsafeUtility.As<byte, TUnderlying>(ref flag2) | UnsafeUtility.As<byte, TUnderlying>(ref flag3) | UnsafeUtility.As<byte, TUnderlying>(ref flag4);
#else
        TUnderlyingOperations operations = default;
        underlying = operations.Or(operations.Or(operations.Or(operations.Or(UnsafeUtility.As<byte, TUnderlying>(ref flag0), UnsafeUtility.As<byte, TUnderlying>(ref flag1)), UnsafeUtility.As<byte, TUnderlying>(ref flag2)), UnsafeUtility.As<byte, TUnderlying>(ref flag3)), UnsafeUtility.As<byte, TUnderlying>(ref flag4));
#endif
    }

    public sealed override object CombineFlags(IEnumerable<object?>? flags, bool isNullable)
    {
#if !NET7_0_OR_GREATER
        TUnderlyingOperations operations = default;
#endif
        TUnderlying result = default;
        if (flags != null)
        {
            foreach (var flag in flags)
            {
                if (!isNullable || flag != null)
                {
#if NET7_0_OR_GREATER
                    result |= ToObject(flag!);
#else
                    result = operations.Or(result, ToObject(flag!));
#endif
                }
            }
        }
        return EnumBridge.ToObjectUnchecked(result);
    }

    public sealed override void RemoveFlags(ref byte value, ref byte otherFlags, ref byte result)
    {
        ref TUnderlying underlying = ref UnsafeUtility.As<byte, TUnderlying>(ref result);
        underlying = RemoveFlags(UnsafeUtility.As<byte, TUnderlying>(ref value), UnsafeUtility.As<byte, TUnderlying>(ref otherFlags));
    }

    public sealed override object RemoveFlags(object value, object otherFlags) => EnumBridge.ToObjectUnchecked(RemoveFlags(ToObject(value), ToObject(otherFlags)));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TUnderlying RemoveFlags(TUnderlying value, TUnderlying otherFlags)
    {
#if NET7_0_OR_GREATER
        return value & ~otherFlags;
#else
        TUnderlyingOperations operations = default;
        return operations.And(value, operations.Not(otherFlags));
#endif
    }
#endregion

    #region Parsing
    public sealed override void ParseFlags(ParseType value, bool ignoreCase, string? delimiter, ValueCollection<EnumFormat> formats, ref byte result)
    {
        ref TUnderlying underlying = ref UnsafeUtility.As<byte, TUnderlying>(ref result);
        underlying = ParseFlagsInternal(value, ignoreCase, delimiter, formats);
    }

    public sealed override object ParseFlags(ParseType value, bool ignoreCase, string? delimiter, ValueCollection<EnumFormat> formats) => EnumBridge.ToObjectUnchecked(ParseFlagsInternal(value, ignoreCase, delimiter, formats));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TUnderlying ParseFlagsInternal(ParseType value, bool ignoreCase, string? delimiter, ValueCollection<EnumFormat> formats)
    {
        if (TryParseFlags(value, ignoreCase, delimiter, out var result, formats))
        {
            return result;
        }

        if (IsNumeric(value.TrimStart()))
        {
            throw new OverflowException("value is outside the underlying type's value range");
        }
        throw new ArgumentException("value is not a valid combination of flag enum values");
    }

    public sealed override bool TryParseFlags(
#if SPAN_PARSE
        ReadOnlySpan<char>
#else
        string?
#endif
        value, bool ignoreCase, string? delimiter, ref byte result, ValueCollection<EnumFormat> formats)
    {
        if (TryParseFlags(value, ignoreCase, delimiter, out var r, formats))
        {
            ref TUnderlying underlying = ref UnsafeUtility.As<byte, TUnderlying>(ref result);
            underlying = r;
            return true;
        }
        return false;
    }

    public sealed override bool TryParseFlags(
#if SPAN_PARSE
        ReadOnlySpan<char>
#else
        string?
#endif
        value, bool ignoreCase, string? delimiter, out object? result, ValueCollection<EnumFormat> formats)
    {
        if (TryParseFlags(value, ignoreCase, delimiter, out var r, formats))
        {
            result = EnumBridge.ToObjectUnchecked(r);
            return true;
        }
        result = default;
        return false;
    }

#if SPAN_PARSE
    public bool TryParseFlags(ReadOnlySpan<char> value, bool ignoreCase, string? delimiter, out TUnderlying result, ValueCollection<EnumFormat> formats)
    {
        ReadOnlySpan<char> effectiveDelimiter;
        if (string.IsNullOrEmpty(delimiter))
        {
            effectiveDelimiter = FlagEnums.DefaultParsingDelimiter;
        }
        else
        {
            effectiveDelimiter = delimiter.AsSpan().Trim();
            if (effectiveDelimiter.Length == 0)
            {
                effectiveDelimiter = delimiter;
            }
        }

        result = default;
#if !NET7_0_OR_GREATER
        TUnderlyingOperations operations = default;
#endif
        var comparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        do
        {
            var delimiterIndex = value.IndexOf(effectiveDelimiter, comparison);
            ReadOnlySpan<char> indValue;
            if (delimiterIndex < 0)
            {
                indValue = value.Trim();
                value = default;
            }
            else
            {
                indValue = value[..delimiterIndex].Trim();
                value = value[(delimiterIndex + effectiveDelimiter.Length)..];
                // can't end in delimiter
                if (value.Length == 0)
                {
                    result = default;
                    return false;
                }
            }
            if (!TryParseInternal(indValue, ignoreCase, out var underlying, out _, formats))
            {
                result = default;
                return false;
            }
#if NET7_0_OR_GREATER
            result |= underlying;
#else
            result = operations.Or(result, underlying);
#endif
        } while (value.Length > 0);
        return true;
    }
#else
        public bool TryParseFlags(string? value, bool ignoreCase, string? delimiter, out TUnderlying result, ValueCollection<EnumFormat> formats)
    {
        if (value == null)
        {
            result = default;
            return false;
        }

        string effectiveDelimiter;
        if (string.IsNullOrEmpty(delimiter))
        {
            effectiveDelimiter = FlagEnums.DefaultParsingDelimiter;
        }
        else
        {
            effectiveDelimiter = delimiter!.Trim();
            if (effectiveDelimiter.Length == 0)
            {
                effectiveDelimiter = delimiter;
            }
        }

        result = default;
        var startIndex = 0;
        var valueLength = value.Length;
        TUnderlyingOperations operations = default;
        var comparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        do
        {
            // TrimStart
            while (startIndex < valueLength && char.IsWhiteSpace(value[startIndex]))
            {
                ++startIndex;
            }
            var delimiterIndex = value.IndexOf(effectiveDelimiter, startIndex, comparison);
            if (delimiterIndex < 0)
            {
                delimiterIndex = valueLength;
            }
            var newStartIndex = delimiterIndex + effectiveDelimiter.Length;
            // TrimEnd
            while (delimiterIndex > startIndex && char.IsWhiteSpace(value[delimiterIndex - 1]))
            {
                --delimiterIndex;
            }
            var indValue = value.Substring(startIndex, delimiterIndex - startIndex);
            if (!TryParseInternal(indValue, ignoreCase, out var underlying, out _, formats))
            {
                result = default;
                return false;
            }
            result = operations.Or(result, underlying);
            startIndex = newStartIndex;
        } while (startIndex < valueLength);
        return true;
    }
#endif
#endregion
#endregion

    internal sealed class EnumMemberParser
    {
        private readonly struct Entry
        {
            public readonly int OrdinalNext;
            public readonly int OrdinalIgnoreCaseNext;
            public readonly string FormattedValue;
            public readonly EnumMemberInternal<TUnderlying, TUnderlyingOperations> Member;

            public Entry(int ordinalNext, int ordinalIgnoreCaseNext, string formattedValue, EnumMemberInternal<TUnderlying, TUnderlyingOperations> member)
            {
                OrdinalNext = ordinalNext;
                OrdinalIgnoreCaseNext = ordinalIgnoreCaseNext;
                FormattedValue = formattedValue;
                Member = member;
            }
        }

        // With more names than this having the same quick hash code a full hash code is used instead
        private const int MaxQuickHashCollisions = 4;

        private readonly int[] _ordinalBuckets;
        private readonly int[] _ordinalIgnoreCaseBuckets;
        private readonly Entry[] _entries;
        private readonly bool _useQuickHash;
        private readonly bool _useQuickIgnoreCaseHash;

        public EnumMemberParser(EnumFormat format, EnumCache<TUnderlying, TUnderlyingOperations> enumCache)
        {
            var members = enumCache._members;
            var formattedValues = new string?[members.Length];
            var isAscii = true;
            for (var i = 0; i < members.Length; ++i)
            {
                var formattedValue = members[i].AsString(format);
                formattedValues[i] = formattedValue;
                if (isAscii && formattedValue != null)
                {
                    foreach (var c in formattedValue)
                    {
                        isAscii &= c <= 127;
                    }
                }
            }

            var size = enumCache._buckets.Length;
            var ordinalBuckets = new int[size];
            var ordinalNexts = new int[members.Length];
            _useQuickHash = TryFillBuckets(formattedValues, ordinalBuckets, ordinalNexts, quick: true, ignoreCase: false);
            if (!_useQuickHash)
            {
                TryFillBuckets(formattedValues, ordinalBuckets, ordinalNexts, quick: false, ignoreCase: false);
            }
            var ordinalIgnoreCaseBuckets = new int[size];
            var ordinalIgnoreCaseNexts = new int[members.Length];
            // The quick hash code only ignores the case of ASCII characters
            _useQuickIgnoreCaseHash = isAscii && TryFillBuckets(formattedValues, ordinalIgnoreCaseBuckets, ordinalIgnoreCaseNexts, quick: true, ignoreCase: true);
            if (!_useQuickIgnoreCaseHash)
            {
                TryFillBuckets(formattedValues, ordinalIgnoreCaseBuckets, ordinalIgnoreCaseNexts, quick: false, ignoreCase: true);
            }

            var entries = new Entry[members.Length];
            for (var i = 0; i < members.Length; ++i)
            {
                var formattedValue = formattedValues[i];
                if (formattedValue != null)
                {
                    entries[i] = new Entry(ordinalNexts[i], ordinalIgnoreCaseNexts[i], formattedValue, members[i]);
                }
            }
            _ordinalBuckets = ordinalBuckets;
            _ordinalIgnoreCaseBuckets = ordinalIgnoreCaseBuckets;
            _entries = entries;
        }

        // Returns false if the quick hash codes have too many collisions.
        private static bool TryFillBuckets(string?[] formattedValues, int[] buckets, int[] nexts, bool quick, bool ignoreCase)
        {
            Array.Clear(buckets, 0, buckets.Length);
            var hashCodes = new int[formattedValues.Length];
            for (var i = 0; i < formattedValues.Length; ++i)
            {
                var formattedValue = formattedValues[i];
                if (formattedValue != null)
                {
#if SPAN_PARSE
                    ParseType value = formattedValue.AsSpan();
#else
                    ParseType value = formattedValue;
#endif
                    var hashCode = quick ? GetQuickHashCode(value, ignoreCase ? IgnoreCaseMask : -1) : GetFullHashCode(value, ignoreCase);
                    hashCodes[i] = hashCode;
                    ref int bucket = ref buckets[hashCode & (buckets.Length - 1)];
                    if (quick)
                    {
                        var collisions = 1;
                        for (var j = bucket - 1; j >= 0; j = nexts[j])
                        {
                            if (hashCodes[j] == hashCode && ++collisions > MaxQuickHashCollisions)
                            {
                                return false;
                            }
                        }
                    }
                    nexts[i] = bucket - 1;
                    bucket = i + 1;
                }
            }
            return true;
        }

        private const int IgnoreCaseMask = ~0x20;

        // Only uses the length and the first, middle, and last characters. There's no concern over inputs that are chosen to collide
        // as only the enum's own members are in the buckets.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int GetQuickHashCode(ParseType value, int mask)
        {
            var length = value.Length;
            if (length == 0)
            {
                return 0;
            }
            var hash = (((ulong)(uint)length << 48) | ((ulong)(uint)(value[0] & mask) << 32) | ((uint)(value[length >> 1] & mask) << 16) | (uint)(value[length - 1] & mask)) * 0x9E3779B97F4A7C15UL;
            return (int)((hash >> 32) ^ (hash >> 48));
        }

        private static int GetFullHashCode(ParseType value, bool ignoreCase) =>
#if SPAN_PARSE
            string.GetHashCode(value, ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
#else
            ignoreCase ? StringComparer.OrdinalIgnoreCase.GetHashCode(value) : value.GetHashCode();
#endif

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool TryParse(ParseType formattedValue, bool ignoreCase, [NotNullWhen(true)] out EnumMemberInternal<TUnderlying, TUnderlyingOperations>? result)
        {
            var entries = _entries;
            if (ignoreCase)
            {
                var hashCode = _useQuickIgnoreCaseHash ? GetQuickHashCode(formattedValue, IgnoreCaseMask) : GetFullHashCode(formattedValue, true);
                for (var i = _ordinalIgnoreCaseBuckets[hashCode & (_ordinalIgnoreCaseBuckets.Length - 1)] - 1; i >= 0; i = entries[i].OrdinalIgnoreCaseNext)
                {
#if SPAN_PARSE
                    if (formattedValue.Equals(entries[i].FormattedValue, StringComparison.OrdinalIgnoreCase))
#else
                    if (string.Equals(entries[i].FormattedValue, formattedValue, StringComparison.OrdinalIgnoreCase))
#endif
                    {
                        result = entries[i].Member;
                        return true;
                    }
                }
            }
            else
            {
                var hashCode = _useQuickHash ? GetQuickHashCode(formattedValue, -1) : GetFullHashCode(formattedValue, false);
                for (var i = _ordinalBuckets[hashCode & (_ordinalBuckets.Length - 1)] - 1; i >= 0; i = entries[i].OrdinalNext)
                {
#if SPAN_PARSE
                    if (formattedValue.SequenceEqual(entries[i].FormattedValue))
#else
                    if (entries[i].FormattedValue == formattedValue)
#endif
                    {
                        result = entries[i].Member;
                        return true;
                    }
                }
            }
            result = default;
            return false;
        }
    }
}

internal abstract class StandardEnumCache<TUnderlying, TUnderlyingOperations> : EnumCache<TUnderlying, TUnderlyingOperations>
    where TUnderlying : struct, IComparable<TUnderlying>, IEquatable<TUnderlying>, IConvertible
#if NET7_0_OR_GREATER
        , IBinaryInteger<TUnderlying>
#endif
    where TUnderlyingOperations : struct, IUnderlyingOperations<TUnderlying>
{
    protected StandardEnumCache(Type enumType, IEnumBridge<TUnderlying, TUnderlyingOperations> enumBridge, EnumMemberInternal<TUnderlying, TUnderlyingOperations>[] members, EnumMemberInternal<TUnderlying, TUnderlyingOperations>?[] buckets, TUnderlying allFlags, int distinctCount, bool isContiguous)
        : base(enumType, enumBridge, isFlagEnum: false, members, buckets, allFlags, distinctCount, isContiguous)
    {
    }

    public sealed override void Parse(ParseType value, bool ignoreCase, ValueCollection<EnumFormat> formats, ref byte result)
    {
        ref TUnderlying underlying = ref UnsafeUtility.As<byte, TUnderlying>(ref result);
        underlying = ParseInternal(value, ignoreCase, formats);
    }

    public sealed override object Parse(ParseType value, bool ignoreCase, ValueCollection<EnumFormat> formats) => EnumBridge.ToObjectUnchecked(ParseInternal(value, ignoreCase, formats));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TUnderlying ParseInternal(ParseType value, bool ignoreCase, ValueCollection<EnumFormat> formats)
    {
        value = value.Trim();

        if (TryParseInternal(value, ignoreCase, out var result, out _, formats))
        {
            return result;
        }
        if (IsNumeric(value))
        {
            throw new OverflowException("value is outside the underlying type's value range");
        }
        throw new ArgumentException($"string was not recognized as being a member of {EnumType}", nameof(value));
    }

    internal sealed override void Parse(ParseType value, bool ignoreCase, ref byte result)
    {
        ref TUnderlying underlying = ref UnsafeUtility.As<byte, TUnderlying>(ref result);
        underlying = ParseInternal(value, ignoreCase);
    }

    public sealed override object Parse(ParseType value, bool ignoreCase) => EnumBridge.ToObjectUnchecked(ParseInternal(value, ignoreCase));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new TUnderlying ParseInternal(ParseType value, bool ignoreCase)
    {
        value = value.Trim();

        if (TryParseInternal(value, ignoreCase, out var result))
        {
            return result;
        }
        if (IsNumeric(value))
        {
            throw new OverflowException("value is outside the underlying type's value range");
        }
        throw new ArgumentException($"string was not recognized as being a member of {EnumType}", nameof(value));
    }

    public sealed override bool TryParse(
#if SPAN_PARSE
        ReadOnlySpan<char>
#else
        string?
#endif
        value, bool ignoreCase, ref byte result, ValueCollection<EnumFormat> formats)
    {
        if (value != null && TryParseInternal(value.Trim(), ignoreCase, out var r, out _, formats))
        {
            ref TUnderlying underlying = ref UnsafeUtility.As<byte, TUnderlying>(ref result);
            underlying = r;
            return true;
        }
        return false;
    }

    public sealed override bool TryParse(
#if SPAN_PARSE
        ReadOnlySpan<char>
#else
        string?
#endif
        value, bool ignoreCase, out object? result, ValueCollection<EnumFormat> formats)
    {
        if (value != null && TryParseInternal(value.Trim(), ignoreCase, out var r, out _, formats))
        {
            result = EnumBridge.ToObjectUnchecked(r);
            return true;
        }
        result = null;
        return false;
    }

    public sealed override bool TryParse(
#if SPAN_PARSE
        ReadOnlySpan<char>
#else
        string?
#endif
        value, bool ignoreCase, ref byte result)
    {
        if (value != null && TryParseInternal(value.Trim(), ignoreCase, out var r))
        {
            ref TUnderlying underlying = ref UnsafeUtility.As<byte, TUnderlying>(ref result);
            underlying = r;
            return true;
        }
        return false;
    }

    public sealed override bool TryParse(
#if SPAN_PARSE
        ReadOnlySpan<char>
#else
        string?
#endif
        value, bool ignoreCase, out object? result)
    {
        if (value != null && TryParseInternal(value.Trim(), ignoreCase, out var r))
        {
            result = EnumBridge.ToObjectUnchecked(r);
            return true;
        }
        result = null;
        return false;
    }
}

internal sealed class ContiguousStandardEnumCache<TUnderlying, TUnderlyingOperations> : StandardEnumCache<TUnderlying, TUnderlyingOperations>
    where TUnderlying : struct, IComparable<TUnderlying>, IEquatable<TUnderlying>, IConvertible
#if NET7_0_OR_GREATER
        , IBinaryInteger<TUnderlying>
#endif
    where TUnderlyingOperations : struct, IUnderlyingOperations<TUnderlying>
{
    private readonly EnumMemberInternal<TUnderlying, TUnderlyingOperations>[] _distinctMembers;

    public ContiguousStandardEnumCache(Type enumType, IEnumBridge<TUnderlying, TUnderlyingOperations> enumBridge, EnumMemberInternal<TUnderlying, TUnderlyingOperations>[] members, EnumMemberInternal<TUnderlying, TUnderlyingOperations>?[] buckets, TUnderlying allFlags, int distinctCount)
        : base(enumType, enumBridge, members, buckets, allFlags, distinctCount, isContiguous: true)
    {
        if (distinctCount == members.Length)
        {
            _distinctMembers = members;
        }
        else
        {
            var distinctMembers = new EnumMemberInternal<TUnderlying, TUnderlyingOperations>[distinctCount];
            var previous = members[0];
            distinctMembers[0] = previous;
            var i = 1;
            for (var j = 1; j < members.Length; ++j)
            {
                var next = members[j];
                if (!next.Value.Equals(previous.Value))
                {
                    distinctMembers[i++] = next;
                    previous = next;
                }
            }
            _distinctMembers = distinctMembers;
        }
    }

    public sealed override string AsString(ref byte value) => AsString(UnsafeUtility.As<byte, TUnderlying>(ref value));

    public sealed override string AsString(object value) => AsString(ToObject(value));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new string AsString(TUnderlying value)
    {
        var member = GetMember(value);
        return member != null ? member.Name : value.ToString()!;
    }

#if SPAN
    public override bool TryFormat(ref byte value, Span<char> destination, out int charsWritten) => TryFormat(UnsafeUtility.As<byte, TUnderlying>(ref value), destination, out charsWritten);

    public override bool TryFormat(object value, Span<char> destination, out int charsWritten) => TryFormat(ToObject(value), destination, out charsWritten);

    public bool TryFormat(TUnderlying value, Span<char> destination, out int charsWritten)
    {
        var member = GetMember(value);
        if (member != null)
        {
            return TryWriteNonNullableStringToSpan(member.Name, destination, out charsWritten);
        }
        return default(TUnderlyingOperations).TryFormat(value, destination, out charsWritten);
    }
#endif

    public override bool IsDefined(ref byte value) => IsDefined(UnsafeUtility.As<byte, TUnderlying>(ref value));

    public override bool IsDefined(object value) => IsDefined(ToObject(value));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new bool IsDefined(TUnderlying value) => default(TUnderlyingOperations).InRange(value, _minDefined, _maxDefined);

    public override EnumMemberInternal? GetMember(ref byte value) => GetMember(UnsafeUtility.As<byte, TUnderlying>(ref value));

    public override EnumMemberInternal? GetMember(object value) => GetMember(ToObject(value));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new EnumMemberInternal<TUnderlying, TUnderlyingOperations>? GetMember(TUnderlying value)
    {
        TUnderlyingOperations operations = default;
        if (operations.InRange(value, _minDefined, _maxDefined))
        {
#if NET7_0_OR_GREATER
            var index = value - _minDefined;
#else
            var index = operations.Subtract(value, _minDefined);
#endif
            return _distinctMembers[index.ToInt32(null)];
        }
        return null;
    }
}

internal sealed class NonContiguousStandardEnumCache<TUnderlying, TUnderlyingOperations> : StandardEnumCache<TUnderlying, TUnderlyingOperations>
    where TUnderlying : struct, IComparable<TUnderlying>, IEquatable<TUnderlying>, IConvertible
#if NET7_0_OR_GREATER
        , IBinaryInteger<TUnderlying>
#endif
    where TUnderlyingOperations : struct, IUnderlyingOperations<TUnderlying>
{
    public NonContiguousStandardEnumCache(Type enumType, IEnumBridge<TUnderlying, TUnderlyingOperations> enumBridge, EnumMemberInternal<TUnderlying, TUnderlyingOperations>[] members, EnumMemberInternal<TUnderlying, TUnderlyingOperations>?[] buckets, TUnderlying allFlags, int distinctCount)
        : base(enumType, enumBridge, members, buckets, allFlags, distinctCount, isContiguous: false)
    {
    }

    public sealed override string AsString(ref byte value) => AsString(UnsafeUtility.As<byte, TUnderlying>(ref value));

    public sealed override string AsString(object value) => AsString(ToObject(value));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new string AsString(TUnderlying value)
    {
        var member = GetMember(value);
        return member != null ? member.Name : value.ToString()!;
    }

#if SPAN
    public override bool TryFormat(ref byte value, Span<char> destination, out int charsWritten) => TryFormat(UnsafeUtility.As<byte, TUnderlying>(ref value), destination, out charsWritten);

    public override bool TryFormat(object value, Span<char> destination, out int charsWritten) => TryFormat(ToObject(value), destination, out charsWritten);

    public bool TryFormat(TUnderlying value, Span<char> destination, out int charsWritten)
    {
        var member = GetMember(value);
        if (member != null)
        {
            return TryWriteNonNullableStringToSpan(member.Name, destination, out charsWritten);
        }
        return default(TUnderlyingOperations).TryFormat(value, destination, out charsWritten);
    }
#endif

    public override bool IsDefined(ref byte value) => IsDefined(UnsafeUtility.As<byte, TUnderlying>(ref value));

    public override bool IsDefined(object value) => IsDefined(ToObject(value));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new bool IsDefined(TUnderlying value) => GetMember(value) != null;
}

internal sealed class FlagEnumCache<TUnderlying, TUnderlyingOperations> : EnumCache<TUnderlying, TUnderlyingOperations>
    where TUnderlying : struct, IComparable<TUnderlying>, IEquatable<TUnderlying>, IConvertible
#if NET7_0_OR_GREATER
        , IBinaryInteger<TUnderlying>
#endif
    where TUnderlyingOperations : struct, IUnderlyingOperations<TUnderlying>
{
    public FlagEnumCache(Type enumType, IEnumBridge<TUnderlying, TUnderlyingOperations> enumBridge, EnumMemberInternal<TUnderlying, TUnderlyingOperations>[] members, EnumMemberInternal<TUnderlying, TUnderlyingOperations>?[] buckets, TUnderlying allFlags, int distinctCount, bool isContiguous)
        : base(enumType, enumBridge, isFlagEnum: true, members, buckets, allFlags, distinctCount, isContiguous)
    {
    }

    public override string AsString(ref byte value) => AsString(UnsafeUtility.As<byte, TUnderlying>(ref value));

    public override string AsString(object value) => AsString(ToObject(value));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new string AsString(TUnderlying value)
    {
        var member = GetMember(value);
        return member != null ? member.Name : FormatFlagsInternal(value, null, null, Enums.DefaultFormats)!;
    }

#if SPAN
    public override bool TryFormat(ref byte value, Span<char> destination, out int charsWritten) => TryFormat(UnsafeUtility.As<byte, TUnderlying>(ref value), destination, out charsWritten);

    public override bool TryFormat(object value, Span<char> destination, out int charsWritten) => TryFormat(ToObject(value), destination, out charsWritten);

    public bool TryFormat(TUnderlying value, Span<char> destination, out int charsWritten) => TryFormatFlagsInternal(value, GetMember(value), destination, out charsWritten, default, Enums.DefaultFormats);
#endif

    public override bool IsDefined(ref byte value) => IsDefined(UnsafeUtility.As<byte, TUnderlying>(ref value));

    public override bool IsDefined(object value) => IsDefined(ToObject(value));

    public override void Parse(ParseType value, bool ignoreCase, ValueCollection<EnumFormat> formats, ref byte result)
    {
        ref TUnderlying underlying = ref UnsafeUtility.As<byte, TUnderlying>(ref result);
        underlying = ParseFlagsInternal(value, ignoreCase, null, formats);
    }

    public override object Parse(ParseType value, bool ignoreCase, ValueCollection<EnumFormat> formats) => EnumBridge.ToObjectUnchecked(ParseFlagsInternal(value, ignoreCase, null, formats));

    internal override void Parse(ParseType value, bool ignoreCase, ref byte result)
    {
        ref TUnderlying underlying = ref UnsafeUtility.As<byte, TUnderlying>(ref result);
        underlying = ParseFlagsInternal(value, ignoreCase);
    }

    public override object Parse(ParseType value, bool ignoreCase) => EnumBridge.ToObjectUnchecked(ParseFlagsInternal(value, ignoreCase));

    public override bool TryParse(
#if SPAN_PARSE
        ReadOnlySpan<char>
#else
        string?
#endif
        value, bool ignoreCase, ref byte result, ValueCollection<EnumFormat> formats)
    {
        if (TryParseFlags(value, ignoreCase, null, out var r, formats))
        {
            ref TUnderlying underlying = ref UnsafeUtility.As<byte, TUnderlying>(ref result);
            underlying = r;
            return true;
        }
        return false;
    }

    public override bool TryParse(
#if SPAN_PARSE
        ReadOnlySpan<char>
#else
        string?
#endif
        value, bool ignoreCase, out object? result, ValueCollection<EnumFormat> formats)
    {
        if (TryParseFlags(value, ignoreCase, null, out var r, formats))
        {
            result = EnumBridge.ToObjectUnchecked(r);
            return true;
        }
        result = null;
        return false;
    }

    public override bool TryParse(
#if SPAN_PARSE
        ReadOnlySpan<char>
#else
        string?
#endif
        value, bool ignoreCase, ref byte result)
    {
        if (TryParseFlags(value, ignoreCase, out var r))
        {
            ref TUnderlying underlying = ref UnsafeUtility.As<byte, TUnderlying>(ref result);
            underlying = r;
            return true;
        }
        return false;
    }

    public override bool TryParse(
#if SPAN_PARSE
        ReadOnlySpan<char>
#else
        string?
#endif
        value, bool ignoreCase, out object? result)
    {
        if (TryParseFlags(value, ignoreCase, out var r))
        {
            result = EnumBridge.ToObjectUnchecked(r);
            return true;
        }
        result = null;
        return false;
    }
}
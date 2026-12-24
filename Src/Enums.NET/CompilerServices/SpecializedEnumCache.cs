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
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace EnumsNET.CompilerServices;

/// <summary>
/// Base class of an enum's cache and of source generated specializations of it, which delegate everything to the enum's cache by default.
/// This type supports the Enums.NET source generator and is not intended to be used directly from your code.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public abstract class SpecializedEnumCache
{
    internal EnumCache Cache = null!; // Only used by specializations, set before they're used

    /// <summary>
    /// Sets the result and returns <c>true</c>.
    /// </summary>
    /// <typeparam name="TUnderlying">The enum's underlying type. It must be specified explicitly as a constant's type may be larger.</typeparam>
    /// <param name="result">A reference to the enum value.</param>
    /// <param name="value">The value.</param>
    /// <returns><c>true</c></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected static bool Set<TUnderlying>(ref byte result, TUnderlying value)
        where TUnderlying : struct
    {
        UnsafeUtility.As<byte, TUnderlying>(ref result) = value;
        return true;
    }

#if SPAN_PARSE
    /// <summary>
    /// Tries to parse <paramref name="value"/>. Overrides should call the base method for anything they don't handle.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="ignoreCase">Indicates if the operation is case-insensitive.</param>
    /// <param name="result">A reference to the enum value.</param>
    /// <returns>Indication whether it was successful.</returns>
    public virtual bool TryParse(ReadOnlySpan<char> value, bool ignoreCase, ref byte result) => Cache.TryParse(value, ignoreCase, ref result);

    /// <summary>
    /// Only exists for code generated against a target framework without spans, it's never called.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="ignoreCase">Indicates if the operation is case-insensitive.</param>
    /// <param name="result">A reference to the enum value.</param>
    /// <returns>Indication whether it was successful.</returns>
    public virtual bool TryParse(string? value, bool ignoreCase, ref byte result) => TryParse(value.AsSpan(), ignoreCase, ref result);

    internal virtual void Parse(ReadOnlySpan<char> value, bool ignoreCase, ref byte result)
#else
    /// <summary>
    /// Tries to parse <paramref name="value"/>. Overrides should call the base method for anything they don't handle.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="ignoreCase">Indicates if the operation is case-insensitive.</param>
    /// <param name="result">A reference to the enum value.</param>
    /// <returns>Indication whether it was successful.</returns>
    public virtual bool TryParse(string? value, bool ignoreCase, ref byte result) => Cache.TryParse(value, ignoreCase, ref result);

    internal virtual void Parse(string value, bool ignoreCase, ref byte result)
#endif
    {
        if (!TryParse(value, ignoreCase, ref result))
        {
            Cache.Parse(value, ignoreCase, ref result); // Throws the exception
        }
    }
}

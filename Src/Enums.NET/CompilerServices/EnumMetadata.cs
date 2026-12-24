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
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using EnumsNET.Numerics;
#if NET7_0_OR_GREATER
using System.Numerics;
#endif

namespace EnumsNET.CompilerServices;

/// <summary>
/// Enum metadata registered by code generated for <see cref="GenerateEnumMetadataAttribute"/>.
/// This type supports the Enums.NET source generator and is not intended to be used directly from your code.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class EnumMetadata
{
    private static readonly ConcurrentDictionary<Type, Registration> s_registrations = new();

    internal bool IsFlagEnum { get; }

    // An array of the enum's underlying type.
    internal Array Values { get; }

    internal string[] Names { get; }

    /// <summary>
    /// Creates a member's attributes given its definition index, <c>null</c> if no members have attributes.
    /// </summary>
    public Func<int, Attribute[]>? AttributesFactory { get; set; }

    /// <summary>
    /// The definition indexes of members with the <see cref="PrimaryEnumMemberAttribute"/>, <c>null</c> if there are none.
    /// </summary>
    public int[]? PrimaryMembers { get; set; }

    /// <summary>
    /// Creates the enum's <see cref="IEnumValidatorAttribute{TEnum}"/>, <c>null</c> if it doesn't have one.
    /// </summary>
    public Func<Attribute>? ValidatorFactory { get; set; }

    /// <summary>
    /// The specialized cache, <c>null</c> if there isn't one.
    /// </summary>
    public SpecializedEnumCache? GeneratedCache { get; set; }

    /// <summary>
    /// Creates the metadata with the members in definition order.
    /// </summary>
    /// <param name="isFlagEnum">Indicates if the enum has the <see cref="FlagsAttribute"/>.</param>
    /// <param name="values">The members' values as an array of the enum's underlying type.</param>
    /// <param name="names">The members' names.</param>
    /// <exception cref="ArgumentNullException"><paramref name="values"/> or <paramref name="names"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException"><paramref name="values"/> and <paramref name="names"/> have different lengths.</exception>
    public EnumMetadata(bool isFlagEnum, Array values, string[] names)
    {
        Preconditions.NotNull(values, nameof(values));
        Preconditions.NotNull(names, nameof(names));
        if (values.Length != names.Length)
        {
            throw new ArgumentException("names must have the same length as values", nameof(names));
        }

        IsFlagEnum = isFlagEnum;
        Values = values;
        Names = names;
    }

    internal AttributeCollection GetAttributes(int index) => AttributesFactory != null ? new AttributeCollection(AttributesFactory, index) : AttributeCollection.Empty;

    internal bool IsPrimary(int index) => PrimaryMembers != null && Array.IndexOf(PrimaryMembers, index) >= 0;

    // There's a method per underlying type so that everything needed is known statically. Going from an enum type to its underlying
    // type at runtime requires a generic virtual method call which is slow in AOT, about 140 us instead of 1.4 us for an enum's first use.
    // That's also why this isn't part of Enums.Cacher.Create.

    /// <summary>
    /// Registers a factory for the metadata of an enum with an underlying type of <see cref="SByte"/>. It's invoked when the enum is first used
    /// with Enums.NET. Has no effect if the enum is already registered or has already been used.
    /// </summary>
    /// <typeparam name="TEnum">The enum type.</typeparam>
    /// <param name="factory">The metadata factory.</param>
    /// <exception cref="ArgumentNullException"><paramref name="factory"/> is <c>null</c>.</exception>
    public static void RegisterSByte<TEnum>(Func<EnumMetadata> factory)
        where TEnum : struct, Enum => Register(typeof(TEnum), new Registration<TEnum, sbyte, UnderlyingOperations>(factory));

    /// <summary>
    /// Registers a factory for the metadata of an enum with an underlying type of <see cref="Byte"/>. It's invoked when the enum is first used
    /// with Enums.NET. Has no effect if the enum is already registered or has already been used.
    /// </summary>
    /// <typeparam name="TEnum">The enum type.</typeparam>
    /// <param name="factory">The metadata factory.</param>
    /// <exception cref="ArgumentNullException"><paramref name="factory"/> is <c>null</c>.</exception>
    public static void RegisterByte<TEnum>(Func<EnumMetadata> factory)
        where TEnum : struct, Enum => Register(typeof(TEnum), new Registration<TEnum, byte, UnderlyingOperations>(factory));

    /// <summary>
    /// Registers a factory for the metadata of an enum with an underlying type of <see cref="Int16"/>. It's invoked when the enum is first used
    /// with Enums.NET. Has no effect if the enum is already registered or has already been used.
    /// </summary>
    /// <typeparam name="TEnum">The enum type.</typeparam>
    /// <param name="factory">The metadata factory.</param>
    /// <exception cref="ArgumentNullException"><paramref name="factory"/> is <c>null</c>.</exception>
    public static void RegisterInt16<TEnum>(Func<EnumMetadata> factory)
        where TEnum : struct, Enum => Register(typeof(TEnum), new Registration<TEnum, short, UnderlyingOperations>(factory));

    /// <summary>
    /// Registers a factory for the metadata of an enum with an underlying type of <see cref="UInt16"/>. It's invoked when the enum is first used
    /// with Enums.NET. Has no effect if the enum is already registered or has already been used.
    /// </summary>
    /// <typeparam name="TEnum">The enum type.</typeparam>
    /// <param name="factory">The metadata factory.</param>
    /// <exception cref="ArgumentNullException"><paramref name="factory"/> is <c>null</c>.</exception>
    public static void RegisterUInt16<TEnum>(Func<EnumMetadata> factory)
        where TEnum : struct, Enum => Register(typeof(TEnum), new Registration<TEnum, ushort, UnderlyingOperations>(factory));

    /// <summary>
    /// Registers a factory for the metadata of an enum with an underlying type of <see cref="Int32"/>. It's invoked when the enum is first used
    /// with Enums.NET. Has no effect if the enum is already registered or has already been used.
    /// </summary>
    /// <typeparam name="TEnum">The enum type.</typeparam>
    /// <param name="factory">The metadata factory.</param>
    /// <exception cref="ArgumentNullException"><paramref name="factory"/> is <c>null</c>.</exception>
    public static void RegisterInt32<TEnum>(Func<EnumMetadata> factory)
        where TEnum : struct, Enum => Register(typeof(TEnum), new Registration<TEnum, int, UnderlyingOperations>(factory));

    /// <summary>
    /// Registers a factory for the metadata of an enum with an underlying type of <see cref="UInt32"/>. It's invoked when the enum is first used
    /// with Enums.NET. Has no effect if the enum is already registered or has already been used.
    /// </summary>
    /// <typeparam name="TEnum">The enum type.</typeparam>
    /// <param name="factory">The metadata factory.</param>
    /// <exception cref="ArgumentNullException"><paramref name="factory"/> is <c>null</c>.</exception>
    public static void RegisterUInt32<TEnum>(Func<EnumMetadata> factory)
        where TEnum : struct, Enum => Register(typeof(TEnum), new Registration<TEnum, uint, UnderlyingOperations>(factory));

    /// <summary>
    /// Registers a factory for the metadata of an enum with an underlying type of <see cref="Int64"/>. It's invoked when the enum is first used
    /// with Enums.NET. Has no effect if the enum is already registered or has already been used.
    /// </summary>
    /// <typeparam name="TEnum">The enum type.</typeparam>
    /// <param name="factory">The metadata factory.</param>
    /// <exception cref="ArgumentNullException"><paramref name="factory"/> is <c>null</c>.</exception>
    public static void RegisterInt64<TEnum>(Func<EnumMetadata> factory)
        where TEnum : struct, Enum => Register(typeof(TEnum), new Registration<TEnum, long, UnderlyingOperations>(factory));

    /// <summary>
    /// Registers a factory for the metadata of an enum with an underlying type of <see cref="UInt64"/>. It's invoked when the enum is first used
    /// with Enums.NET. Has no effect if the enum is already registered or has already been used.
    /// </summary>
    /// <typeparam name="TEnum">The enum type.</typeparam>
    /// <param name="factory">The metadata factory.</param>
    /// <exception cref="ArgumentNullException"><paramref name="factory"/> is <c>null</c>.</exception>
    public static void RegisterUInt64<TEnum>(Func<EnumMetadata> factory)
        where TEnum : struct, Enum => Register(typeof(TEnum), new Registration<TEnum, ulong, UnderlyingOperations>(factory));

    /// <summary>
    /// Registers a factory for the metadata of an enum with an underlying type of <see cref="Char"/>. It's invoked when the enum is first used
    /// with Enums.NET. Has no effect if the enum is already registered or has already been used.
    /// </summary>
    /// <typeparam name="TEnum">The enum type.</typeparam>
    /// <param name="factory">The metadata factory.</param>
    /// <exception cref="ArgumentNullException"><paramref name="factory"/> is <c>null</c>.</exception>
    public static void RegisterChar<TEnum>(Func<EnumMetadata> factory)
        where TEnum : struct, Enum => Register(typeof(TEnum), new Registration<TEnum, char, UnderlyingOperations>(factory));

    private static void Register(Type enumType, Registration registration) => s_registrations.TryAdd(enumType, registration);

    // Creates a new cache, should only be used to initialize Enums.Cache<TEnum>.
    internal static EnumCache? CreateCache(Type enumType) => s_registrations.TryGetValue(enumType, out var registration) ? registration.CreateCache() : null;

    internal static bool TryGetCache(Type enumType, [NotNullWhen(true)] out EnumCache? enumCache)
    {
        enumCache = s_registrations.TryGetValue(enumType, out var registration) ? registration.GetCache() : null;
        return enumCache != null;
    }

    private abstract class Registration
    {
        public abstract EnumCache CreateCache();

        public abstract EnumCache GetCache();
    }

    private sealed class Registration<TEnum, TUnderlying, TUnderlyingOperations> : Registration
        where TEnum : struct, Enum
        where TUnderlying : struct, IComparable<TUnderlying>, IEquatable<TUnderlying>, IConvertible
#if NET7_0_OR_GREATER
            , IBinaryInteger<TUnderlying>
#endif
        where TUnderlyingOperations : struct, IUnderlyingOperations<TUnderlying>
    {
        private readonly Func<EnumMetadata> _factory;

        public Registration(Func<EnumMetadata> factory)
        {
            Preconditions.NotNull(factory, nameof(factory));

            _factory = factory;
        }

        public override EnumCache CreateCache()
        {
            var metadata = _factory();
#pragma warning disable IL2087 // The enum's fields are not reflected over when there's metadata
            return new Enums.Cacher<TUnderlying, TUnderlyingOperations>(typeof(TEnum)).CreateCache(new EnumBridge<TEnum, TUnderlying, TUnderlyingOperations>(metadata), metadata);
#pragma warning restore IL2087
        }

        public override EnumCache GetCache() => Enums.Cache<TEnum>.Instance;
    }
}

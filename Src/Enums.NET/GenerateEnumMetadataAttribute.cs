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

namespace EnumsNET;

/// <summary>
/// Indicates that the Enums.NET source generator should generate the enum's metadata at compile time so that
/// it's not retrieved with reflection at runtime. This greatly improves an enum's first use in Native AOT and allows
/// the methods that take a <see cref="Type"/> to be used with the enum in Native AOT. A parser that
/// switches over the members' names is also generated and is used by the generic <c>Enums.Parse</c> and <c>Enums.TryParse</c> methods.
/// </summary>
/// <remarks>
/// Apply it to an enum, or to the assembly with the enum's type for enums defined elsewhere. For enums defined in another
/// assembly the members are captured when your code is compiled. If multiple assemblies generate the same enum's metadata the first
/// one registered is used by the whole process, and results can be wrong if it was compiled against a different version of the enum.
/// So prefer to only generate metadata for enums you don't own in applications, not in libraries.
/// </remarks>
[AttributeUsage(AttributeTargets.Enum | AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class GenerateEnumMetadataAttribute : Attribute
{
    /// <summary>
    /// The enum type to generate metadata for, <c>null</c> when applied to the enum itself.
    /// </summary>
    public Type? EnumType { get; }

    /// <summary>
    /// Generates metadata for the enum the attribute is applied to.
    /// </summary>
    public GenerateEnumMetadataAttribute()
    {
    }

    /// <summary>
    /// Generates metadata for <paramref name="enumType"/>.
    /// </summary>
    /// <param name="enumType">The enum type.</param>
    public GenerateEnumMetadataAttribute(Type enumType)
    {
        EnumType = enumType;
    }
}

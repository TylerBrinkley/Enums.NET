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
using System.Linq;
using Xunit;

namespace EnumsNET.Tests;

public class NameParsingTest
{
    [Fact]
    public void Parse_CollidingNames() => AssertParses<CollidingEnum>();

    [Fact]
    public void Parse_CollidingFlags() => AssertParses<CollidingFlags>();

    [Fact]
    public void Parse_NonAsciiNames() => AssertParses<NonAsciiNames>();

    [Fact]
    public void Parse_NamesDifferingByCase() => AssertParses<CaseNames>();

    [Fact]
    public void Parse_ManyFlags() => AssertParses<AttributeTargets>();

    [Fact]
    public void Parse_ManyNames() => AssertParses<ConsoleKey>();

    private static void AssertParses<TEnum>()
        where TEnum : struct, Enum
    {
        var members = Enums.GetMembers<TEnum>();
        var inputs = members.SelectMany(m => new[] { m.Name, m.Name.ToUpperInvariant(), m.Name.ToLowerInvariant(), m.Name + "x", m.Name.Substring(1), m.Name.Replace('0', '\u0660'), m.Name.Replace('s', '\u017F').Replace('k', '\u212A') })
            .Concat(["", "x", "\u0131", "\U00010428"]).Where(n => n.Length == 0 || !char.IsDigit(n[0])).Distinct(); // Numbers are parsed as values
        foreach (var input in inputs)
        {
            foreach (var ignoreCase in new[] { false, true })
            {
                var comparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
                // The last matching member is the one that's used
                var expected = members.LastOrDefault(m => string.Equals(m.Name, input, comparison));

                Assert.True((expected != null) == Enums.TryParse(input, ignoreCase, out TEnum result), $"{input} {ignoreCase}");
                Assert.Equal(expected?.Value ?? default, result);
                Assert.Equal(expected != null, Enums.TryParse(" " + input + " ", ignoreCase, out result));
                Assert.Equal(expected?.Value ?? default, result);
                if (expected != null)
                {
                    Assert.Equal(expected.Value, Enums.Parse<TEnum>(input, ignoreCase));
                    Assert.Equal(expected.Value, Enums.Parse(typeof(TEnum), input, ignoreCase));
                }
                else
                {
                    Assert.Throws<ArgumentException>(() => Enums.Parse<TEnum>(input, ignoreCase));
                }
            }
        }
    }

    [Fact]
    public void ParseFlags_DelimiterInName_IsSplit()
    {
        Assert.Equal(DelimiterFlags.A | DelimiterFlags.B, FlagEnums.ParseFlags<DelimiterFlags>("A_B", false, "_"));
        Assert.Equal(DelimiterFlags.A_B, Enums.Parse<DelimiterFlags>("A_B"));
        Assert.Equal(DelimiterFlags.A | DelimiterFlags.A_B, Enums.Parse<DelimiterFlags>("A, A_B"));
        Assert.Equal(DelimiterFlags.A | DelimiterFlags.B, Enums.Parse<DelimiterFlags>("a,2", ignoreCase: true));
        Assert.False(Enums.TryParse(null, out DelimiterFlags _));
    }

    [Flags]
    public enum DelimiterFlags
    {
        A = 1,
        B = 2,
        A_B = 8
    }

    public enum CaseNames
    {
        Red = 1,
        RED = 2,
        red = 3,
        Blue = 4
    }

    public enum NonAsciiNames
    {
        Été = 1,
        été = 2,
        ſun = 3,
        Sun = 4,
        日曜日 = 5,
        Kelvin = 6,
        Naïve = 7,
        NAÏVE = 8,
        Café = 9,
        Привет = 10,
        Пример = 11
    }

    [Flags]
    public enum CollidingFlags
    {
        FlagAAxValue = 1,
        FlagBBxValue = 2,
        FlagCCxValue = 4,
        FlagDDxValue = 8,
        FlagEExValue = 16,
        FlagFFxValue = 32
    }

    public enum CollidingEnum
    {
    Error0000 = 0,
    Error0001 = 1,
    Error0002 = 2,
    Error0003 = 3,
    Error0004 = 4,
    Error0005 = 5,
    Error0006 = 6,
    Error0007 = 7,
    Error0008 = 8,
    Error0009 = 9,
    Error0010 = 10,
    Error0011 = 11,
    Error0012 = 12,
    Error0013 = 13,
    Error0014 = 14,
    Error0015 = 15,
    Error0016 = 16,
    Error0017 = 17,
    Error0018 = 18,
    Error0019 = 19,
    Error0020 = 20,
    Error0021 = 21,
    Error0022 = 22,
    Error0023 = 23,
    Error0024 = 24,
    Error0025 = 25,
    Error0026 = 26,
    Error0027 = 27,
    Error0028 = 28,
    Error0029 = 29,
    Error0030 = 30,
    Error0031 = 31,
    Error0032 = 32,
    Error0033 = 33,
    Error0034 = 34,
    Error0035 = 35,
    Error0036 = 36,
    Error0037 = 37,
    Error0038 = 38,
    Error0039 = 39,
    Error0040 = 40,
    Error0041 = 41,
    Error0042 = 42,
    Error0043 = 43,
    Error0044 = 44,
    Error0045 = 45,
    Error0046 = 46,
    Error0047 = 47,
    Error0048 = 48,
    Error0049 = 49,
    Error0050 = 50,
    Error0051 = 51,
    Error0052 = 52,
    Error0053 = 53,
    Error0054 = 54,
    Error0055 = 55,
    Error0056 = 56,
    Error0057 = 57,
    Error0058 = 58,
    Error0059 = 59,
    Error0060 = 60,
    Error0061 = 61,
    Error0062 = 62,
    Error0063 = 63,
    Error0064 = 64,
    Error0065 = 65,
    Error0066 = 66,
    Error0067 = 67,
    Error0068 = 68,
    Error0069 = 69,
    Error0070 = 70,
    Error0071 = 71,
    Error0072 = 72,
    Error0073 = 73,
    Error0074 = 74,
    Error0075 = 75,
    Error0076 = 76,
    Error0077 = 77,
    Error0078 = 78,
    Error0079 = 79,
    Error0080 = 80,
    Error0081 = 81,
    Error0082 = 82,
    Error0083 = 83,
    Error0084 = 84,
    Error0085 = 85,
    Error0086 = 86,
    Error0087 = 87,
    Error0088 = 88,
    Error0089 = 89,
    Error0090 = 90,
    Error0091 = 91,
    Error0092 = 92,
    Error0093 = 93,
    Error0094 = 94,
    Error0095 = 95,
    Error0096 = 96,
    Error0097 = 97,
    Error0098 = 98,
    Error0099 = 99,
    Error0100 = 100,
    Error0101 = 101,
    Error0102 = 102,
    Error0103 = 103,
    Error0104 = 104,
    Error0105 = 105,
    Error0106 = 106,
    Error0107 = 107,
    Error0108 = 108,
    Error0109 = 109,
    Error0110 = 110,
    Error0111 = 111,
    Error0112 = 112,
    Error0113 = 113,
    Error0114 = 114,
    Error0115 = 115,
    Error0116 = 116,
    Error0117 = 117,
    Error0118 = 118,
    Error0119 = 119,
    Error0120 = 120,
    Error0121 = 121,
    Error0122 = 122,
    Error0123 = 123,
    Error0124 = 124,
    Error0125 = 125,
    Error0126 = 126,
    Error0127 = 127,
    Error0128 = 128,
    Error0129 = 129,
    Error0130 = 130,
    Error0131 = 131,
    Error0132 = 132,
    Error0133 = 133,
    Error0134 = 134,
    Error0135 = 135,
    Error0136 = 136,
    Error0137 = 137,
    Error0138 = 138,
    Error0139 = 139,
    Error0140 = 140,
    Error0141 = 141,
    Error0142 = 142,
    Error0143 = 143,
    Error0144 = 144,
    Error0145 = 145,
    Error0146 = 146,
    Error0147 = 147,
    Error0148 = 148,
    Error0149 = 149,
    Error0150 = 150,
    Error0151 = 151,
    Error0152 = 152,
    Error0153 = 153,
    Error0154 = 154,
    Error0155 = 155,
    Error0156 = 156,
    Error0157 = 157,
    Error0158 = 158,
    Error0159 = 159,
    Error0160 = 160,
    Error0161 = 161,
    Error0162 = 162,
    Error0163 = 163,
    Error0164 = 164,
    Error0165 = 165,
    Error0166 = 166,
    Error0167 = 167,
    Error0168 = 168,
    Error0169 = 169,
    Error0170 = 170,
    Error0171 = 171,
    Error0172 = 172,
    Error0173 = 173,
    Error0174 = 174,
    Error0175 = 175,
    Error0176 = 176,
    Error0177 = 177,
    Error0178 = 178,
    Error0179 = 179,
    Error0180 = 180,
    Error0181 = 181,
    Error0182 = 182,
    Error0183 = 183,
    Error0184 = 184,
    Error0185 = 185,
    Error0186 = 186,
    Error0187 = 187,
    Error0188 = 188,
    Error0189 = 189,
    Error0190 = 190,
    Error0191 = 191,
    Error0192 = 192,
    Error0193 = 193,
    Error0194 = 194,
    Error0195 = 195,
    Error0196 = 196,
    Error0197 = 197,
    Error0198 = 198,
    Error0199 = 199,
    Error0200 = 200,
    Error0201 = 201,
    Error0202 = 202,
    Error0203 = 203,
    Error0204 = 204,
    Error0205 = 205,
    Error0206 = 206,
    Error0207 = 207,
    Error0208 = 208,
    Error0209 = 209,
    Error0210 = 210,
    Error0211 = 211,
    Error0212 = 212,
    Error0213 = 213,
    Error0214 = 214,
    Error0215 = 215,
    Error0216 = 216,
    Error0217 = 217,
    Error0218 = 218,
    Error0219 = 219,
    Error0220 = 220,
    Error0221 = 221,
    Error0222 = 222,
    Error0223 = 223,
    Error0224 = 224,
    Error0225 = 225,
    Error0226 = 226,
    Error0227 = 227,
    Error0228 = 228,
    Error0229 = 229,
    Error0230 = 230,
    Error0231 = 231,
    Error0232 = 232,
    Error0233 = 233,
    Error0234 = 234,
    Error0235 = 235,
    Error0236 = 236,
    Error0237 = 237,
    Error0238 = 238,
    Error0239 = 239,
    Error0240 = 240,
    Error0241 = 241,
    Error0242 = 242,
    Error0243 = 243,
    Error0244 = 244,
    Error0245 = 245,
    Error0246 = 246,
    Error0247 = 247,
    Error0248 = 248,
    Error0249 = 249,
    Error0250 = 250,
    Error0251 = 251,
    Error0252 = 252,
    Error0253 = 253,
    Error0254 = 254,
    Error0255 = 255,
    Error0256 = 256,
    Error0257 = 257,
    Error0258 = 258,
    Error0259 = 259,
    Error0260 = 260,
    Error0261 = 261,
    Error0262 = 262,
    Error0263 = 263,
    Error0264 = 264,
    Error0265 = 265,
    Error0266 = 266,
    Error0267 = 267,
    Error0268 = 268,
    Error0269 = 269,
    Error0270 = 270,
    Error0271 = 271,
    Error0272 = 272,
    Error0273 = 273,
    Error0274 = 274,
    Error0275 = 275,
    Error0276 = 276,
    Error0277 = 277,
    Error0278 = 278,
    Error0279 = 279,
    Error0280 = 280,
    Error0281 = 281,
    Error0282 = 282,
    Error0283 = 283,
    Error0284 = 284,
    Error0285 = 285,
    Error0286 = 286,
    Error0287 = 287,
    Error0288 = 288,
    Error0289 = 289,
    Error0290 = 290,
    Error0291 = 291,
    Error0292 = 292,
    Error0293 = 293,
    Error0294 = 294,
    Error0295 = 295,
    Error0296 = 296,
    Error0297 = 297,
    Error0298 = 298,
    Error0299 = 299,
    }
}

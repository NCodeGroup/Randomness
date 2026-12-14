// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Neo.Cryptography.BLS12_381;

namespace NCode.Randomness.Drand.Bls;

/// <summary>
/// Hashes to the BLS12-381 G2 group as RFC 9380 section 8.8.2 specifies for <c>BLS12381G2_XMD:SHA-256_SSWU_RO_</c>.
/// </summary>
internal static class G2HashToCurve
{
    /// <summary>
    /// The bytes expanded for each coefficient of a field element, <c>L</c> of RFC 9380 section 5.
    /// </summary>
    private const int CoefficientLength = 64;

    /// <summary>
    /// The field elements hashed from each message, <c>count</c> of RFC 9380 section 5.2 for hash_to_curve.
    /// </summary>
    private const int ElementCount = 2;

    /// <summary>
    /// The coefficients of each field element, the extension degree <c>m</c> of Fp2.
    /// </summary>
    private const int Degree = 2;

    /// <summary>
    /// Gets the coefficient <c>A' = 240 * I</c> of the isogenous curve <c>E'</c>.
    /// </summary>
    private static Fp2 A { get; } = Fp2Elements.FromHex("0", "f0");

    /// <summary>
    /// Gets the coefficient <c>B' = 1012 * (1 + I)</c> of the isogenous curve <c>E'</c>.
    /// </summary>
    private static Fp2 B { get; } = Fp2Elements.FromHex("3f4", "3f4");

    /// <summary>
    /// Gets the non-square <c>Z = -(2 + I)</c> of the simplified SWU map.
    /// </summary>
    private static Fp2 Z { get; } = -Fp2Elements.FromHex("2", "1");

    /// <summary>
    /// Hashes a message to two elements of Fp2, RFC 9380 section 5.2 with <c>count</c> 2, <c>m</c> 2 and <c>L</c> 64.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="domain">The domain separation tag.</param>
    /// <returns>The two field elements.</returns>
    public static Fp2[] HashToField(ReadOnlySpan<byte> message, ReadOnlySpan<byte> domain)
    {
        Span<byte> bytes = stackalloc byte[ElementCount * Degree * CoefficientLength];
        ExpandMessageXmd.Expand(message, domain, bytes);
        var elements = new Fp2[ElementCount];
        for (var index = 0; index < ElementCount; index++)
        {
            var offset = index * Degree * CoefficientLength;
            var first = bytes.Slice(offset, CoefficientLength);
            var second = bytes.Slice(offset + CoefficientLength, CoefficientLength);
            var c0 = FieldElements.Reduce(first);
            var c1 = FieldElements.Reduce(second);
            elements[index] = new Fp2(c0, c1);
        }

        return elements;
    }

    /// <summary>
    /// Hashes a message to a point of the BLS12-381 G2 group, RFC 9380 section 3.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="domain">The domain separation tag.</param>
    /// <returns>The point in the G2 subgroup.</returns>
    public static G2Affine Hash(ReadOnlySpan<byte> message, ReadOnlySpan<byte> domain)
    {
        var u = HashToField(message, domain);
        var q0 = MapToCurve(u[0]);
        var q1 = MapToCurve(u[1]);
        var sum = new G2Projective(q0) + q1;
        var cleared = sum.ClearCofactor();
        return new G2Affine(cleared);
    }

    /// <summary>
    /// Maps a field element to a point of the BLS12-381 twist, by the simplified SWU map on <c>E'</c> and the
    /// 3-isogeny.
    /// </summary>
    /// <param name="u">The field element.</param>
    /// <returns>The point on the twist, not yet in the G2 subgroup.</returns>
    public static G2Affine MapToCurve(Fp2 u)
    {
        var zu2 = Z * u.Square();
        var tv1 = zu2.Square() + zu2;
        var x1 = tv1.IsZero ? B * (Z * A).Invert() : -B * A.Invert() * (Fp2.One + tv1.Invert());

        var gx1 = Curve(x1);
        Fp2 x;
        Fp2 y;
        if (Fp2Elements.IsSquare(gx1))
        {
            x = x1;
            y = gx1.Sqrt();
        }
        else
        {
            x = zu2 * x1;
            y = Curve(x).Sqrt();
        }

        if (Fp2Elements.Sign(u) != Fp2Elements.Sign(y))
        {
            y = -y;
        }

        return G2Isogeny.Map(x, y);
    }

    /// <summary>
    /// Evaluates the right-hand side of the isogenous curve <c>E'</c>: x³ + A'·x + B'.
    /// </summary>
    /// <param name="x">The x coordinate.</param>
    /// <returns>The value of x³ + A'·x + B'.</returns>
    private static Fp2 Curve(Fp2 x)
    {
        return x.Square() * x + A * x + B;
    }
}

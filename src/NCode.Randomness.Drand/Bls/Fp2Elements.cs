// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Neo.Cryptography.BLS12_381;

namespace NCode.Randomness.Drand.Bls;

/// <summary>
/// Helpers for elements of the quadratic extension field <c>Fp2 = Fp[I] / (I^2 + 1)</c>, over which RFC 9380 section
/// 8.8.2 hashes to the BLS12-381 G2 group.
/// </summary>
internal static class Fp2Elements
{
    /// <summary>
    /// Creates the element <c>c0 + c1 * I</c> from the big-endian hexadecimal digits of its coefficients.
    /// </summary>
    /// <param name="c0">The hexadecimal digits, at most 96 of them, of the coefficient of 1.</param>
    /// <param name="c1">The hexadecimal digits, at most 96 of them, of the coefficient of <c>I</c>.</param>
    /// <returns>The field element.</returns>
    public static Fp2 FromHex(string c0, string c1)
    {
        var real = FieldElements.FromHex(c0);
        var imaginary = FieldElements.FromHex(c1);
        return new Fp2(real, imaginary);
    }

    /// <summary>
    /// Determines whether an element is a square, by Euler's criterion on its norm: since <c>p = 3 (mod 4)</c>, an
    /// element of Fp2 is a square exactly when its norm <c>c0^2 + c1^2</c> is a square in Fp.
    /// </summary>
    /// <param name="value">The field element.</param>
    /// <returns><see langword="true"/> for zero or a quadratic residue; otherwise <see langword="false"/>.</returns>
    public static bool IsSquare(Fp2 value)
    {
        var norm = value.C0.Square() + value.C1.Square();
        return FieldElements.IsSquare(norm);
    }

    /// <summary>
    /// Gets the sign of an element, <c>sgn0</c> of RFC 9380 section 4.1 for <c>m = 2</c>: the sign of <c>c0</c>, or
    /// the sign of <c>c1</c> when <c>c0</c> is zero.
    /// </summary>
    /// <param name="value">The field element.</param>
    /// <returns><see langword="true"/> when the element's sign is 1; otherwise <see langword="false"/>.</returns>
    public static bool Sign(Fp2 value)
    {
        var sign0 = FieldElements.Sign(value.C0);
        var zero0 = value.C0.IsZero;
        var sign1 = FieldElements.Sign(value.C1);
        return sign0 || (zero0 && sign1);
    }
}

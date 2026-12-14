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
            var c0 = FieldElements.Reduce(bytes.Slice(offset, CoefficientLength));
            var c1 = FieldElements.Reduce(
                bytes.Slice(offset + CoefficientLength, CoefficientLength)
            );
            elements[index] = new Fp2(c0, c1);
        }

        return elements;
    }
}

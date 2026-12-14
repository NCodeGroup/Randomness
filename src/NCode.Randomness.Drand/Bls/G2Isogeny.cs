// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using Neo.Cryptography.BLS12_381;

namespace NCode.Randomness.Drand.Bls;

/// <summary>
/// The 3-isogeny from the curve <c>E'</c> to the BLS12-381 twist <c>E</c> over Fp2, from RFC 9380 appendix E.3.
/// </summary>
internal static class G2Isogeny
{
    /// <summary>
    /// Gets the coefficients <c>k(1,0)</c> to <c>k(1,3)</c> of the x numerator, where index <c>i</c> is the
    /// coefficient of <c>x'^i</c>.
    /// </summary>
    public static ImmutableArray<Fp2> XNumerator { get; } =
    [
        Fp2Elements.FromHex(
            "5c759507e8e333ebb5b7a9a47d7ed8532c52d39fd3a042a88b58423c50ae15d5c2638e343d9c71c6238aaaaaaaa97d6",
            "5c759507e8e333ebb5b7a9a47d7ed8532c52d39fd3a042a88b58423c50ae15d5c2638e343d9c71c6238aaaaaaaa97d6"
        ),
        Fp2Elements.FromHex(
            "0",
            "11560bf17baa99bc32126fced787c88f984f87adf7ae0c7f9a208c6b4f20a4181472aaa9cb8d555526a9ffffffffc71a"
        ),
        Fp2Elements.FromHex(
            "11560bf17baa99bc32126fced787c88f984f87adf7ae0c7f9a208c6b4f20a4181472aaa9cb8d555526a9ffffffffc71e",
            "8ab05f8bdd54cde190937e76bc3e447cc27c3d6fbd7063fcd104635a790520c0a395554e5c6aaaa9354ffffffffe38d"
        ),
        Fp2Elements.FromHex(
            "171d6541fa38ccfaed6dea691f5fb614cb14b4e7f4e810aa22d6108f142b85757098e38d0f671c7188e2aaaaaaaa5ed1",
            "0"
        ),
    ];

    /// <summary>
    /// Gets the coefficients <c>k(2,0)</c> and <c>k(2,1)</c> of the x denominator, which is monic: its top
    /// coefficient of one is not listed.
    /// </summary>
    public static ImmutableArray<Fp2> XDenominator { get; } =
    [
        Fp2Elements.FromHex(
            "0",
            "1a0111ea397fe69a4b1ba7b6434bacd764774b84f38512bf6730d2a0f6b0f6241eabfffeb153ffffb9feffffffffaa63"
        ),
        Fp2Elements.FromHex(
            "c",
            "1a0111ea397fe69a4b1ba7b6434bacd764774b84f38512bf6730d2a0f6b0f6241eabfffeb153ffffb9feffffffffaa9f"
        ),
    ];

    /// <summary>
    /// Gets the coefficients <c>k(3,0)</c> to <c>k(3,3)</c> of the y numerator, where index <c>i</c> is the
    /// coefficient of <c>x'^i</c>.
    /// </summary>
    public static ImmutableArray<Fp2> YNumerator { get; } =
    [
        Fp2Elements.FromHex(
            "1530477c7ab4113b59a4c18b076d11930f7da5d4a07f649bf54439d87d27e500fc8c25ebf8c92f6812cfc71c71c6d706",
            "1530477c7ab4113b59a4c18b076d11930f7da5d4a07f649bf54439d87d27e500fc8c25ebf8c92f6812cfc71c71c6d706"
        ),
        Fp2Elements.FromHex(
            "0",
            "5c759507e8e333ebb5b7a9a47d7ed8532c52d39fd3a042a88b58423c50ae15d5c2638e343d9c71c6238aaaaaaaa97be"
        ),
        Fp2Elements.FromHex(
            "11560bf17baa99bc32126fced787c88f984f87adf7ae0c7f9a208c6b4f20a4181472aaa9cb8d555526a9ffffffffc71c",
            "8ab05f8bdd54cde190937e76bc3e447cc27c3d6fbd7063fcd104635a790520c0a395554e5c6aaaa9354ffffffffe38f"
        ),
        Fp2Elements.FromHex(
            "124c9ad43b6cf79bfbf7043de3811ad0761b0f37a1e26286b0e977c69aa274524e79097a56dc4bd9e1b371c71c718b10",
            "0"
        ),
    ];

    /// <summary>
    /// Gets the coefficients <c>k(4,0)</c> to <c>k(4,2)</c> of the y denominator, which is monic: its top
    /// coefficient of one is not listed.
    /// </summary>
    public static ImmutableArray<Fp2> YDenominator { get; } =
    [
        Fp2Elements.FromHex(
            "1a0111ea397fe69a4b1ba7b6434bacd764774b84f38512bf6730d2a0f6b0f6241eabfffeb153ffffb9feffffffffa8fb",
            "1a0111ea397fe69a4b1ba7b6434bacd764774b84f38512bf6730d2a0f6b0f6241eabfffeb153ffffb9feffffffffa8fb"
        ),
        Fp2Elements.FromHex(
            "0",
            "1a0111ea397fe69a4b1ba7b6434bacd764774b84f38512bf6730d2a0f6b0f6241eabfffeb153ffffb9feffffffffa9d3"
        ),
        Fp2Elements.FromHex(
            "12",
            "1a0111ea397fe69a4b1ba7b6434bacd764774b84f38512bf6730d2a0f6b0f6241eabfffeb153ffffb9feffffffffaa99"
        ),
    ];

    /// <summary>
    /// Maps a point of <c>E'</c> to the BLS12-381 twist <c>E</c>.
    /// </summary>
    /// <param name="x">The affine x coordinate on <c>E'</c>.</param>
    /// <param name="y">The affine y coordinate on <c>E'</c>.</param>
    /// <returns>The point on <c>E</c>.</returns>
    public static G2Affine Map(Fp2 x, Fp2 y)
    {
        var xNumerator = Horner(Fp2.Zero, XNumerator, x);
        var xDenominator = Horner(Fp2.One, XDenominator, x);
        var yNumerator = Horner(Fp2.Zero, YNumerator, x);
        var yDenominator = Horner(Fp2.One, YDenominator, x);

        var mappedX = xNumerator * xDenominator.Invert();
        var mappedY = y * yNumerator * yDenominator.Invert();
        return new G2Affine(mappedX, mappedY);
    }

    /// <summary>
    /// Evaluates a polynomial with Horner's method.
    /// </summary>
    /// <param name="leading">
    /// The top coefficient to start from: zero when every coefficient is listed, one for a monic polynomial.
    /// </param>
    /// <param name="coefficients">The listed coefficients, where index <c>i</c> is the coefficient of <c>x^i</c>.
    /// </param>
    /// <param name="x">The point at which to evaluate.</param>
    /// <returns>The value of the polynomial at <paramref name="x"/>.</returns>
    private static Fp2 Horner(Fp2 leading, ImmutableArray<Fp2> coefficients, Fp2 x)
    {
        var result = leading;
        for (var index = coefficients.Length - 1; index >= 0; index--)
        {
            result = result * x + coefficients[index];
        }

        return result;
    }
}

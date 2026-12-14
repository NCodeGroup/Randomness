// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using NCode.Randomness.Drand.Bls;
using Neo.Cryptography.BLS12_381;

namespace NCode.Randomness.Drand.Tests.Bls;

public class Fp2ElementsTests
{
    private static Fp2 Element(int c0, int c1)
    {
        var real = FieldElements.FromInteger(c0);
        var imaginary = FieldElements.FromInteger(c1);
        return new Fp2(real, imaginary);
    }

    #region FromHex Tests

    [Fact]
    public void FromHex_WithCoefficients_ReturnsTheElement()
    {
        var expected = Element(12, 3);

        var actual = Fp2Elements.FromHex("c", "3");

        Assert.Equal(expected, actual);
    }

    #endregion

    #region IsSquare Tests

    [Fact]
    public void IsSquare_WithZero_ReturnsTrue()
    {
        var actual = Fp2Elements.IsSquare(Fp2.Zero);

        Assert.True(actual);
    }

    [Fact]
    public void IsSquare_WithASquare_ReturnsTrue()
    {
        var square = Element(3, 5).Square();

        var actual = Fp2Elements.IsSquare(square);

        Assert.True(actual);
    }

    // Z = -(2 + I) is the non-square of RFC 9380 section 8.8.2's simplified SWU map.
    [Fact]
    public void IsSquare_WithTheMapsZ_ReturnsFalse()
    {
        var z = -Element(2, 1);

        var actual = Fp2Elements.IsSquare(z);

        Assert.False(actual);
    }

    #endregion

    #region Sign Tests

    [Theory]
    [InlineData(1, 0, true)]
    [InlineData(2, 0, false)]
    [InlineData(0, 1, true)]
    [InlineData(0, 2, false)]
    [InlineData(2, 1, false)]
    [InlineData(1, 2, true)]
    public void Sign_WithElement_ReturnsSgn0(int c0, int c1, bool expected)
    {
        var element = Element(c0, c1);

        var actual = Fp2Elements.Sign(element);

        Assert.Equal(expected, actual);
    }

    #endregion
}

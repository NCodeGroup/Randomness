// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using NCode.Randomness.Drand.Bls;
using Neo.Cryptography.BLS12_381;

namespace NCode.Randomness.Drand.Tests.Bls;

public class G2IsogenyTests
{
    // E' of RFC 9380 section 8.8.2: y'^2 = x'^3 + A' * x' + B', with A' = 240 * I and B' = 1012 * (1 + I).
    private static Fp2 A { get; } = Fp2Elements.FromHex("0", "f0");

    private static Fp2 B { get; } = Fp2Elements.FromHex("3f4", "3f4");

    #region Map Tests

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Map_WithPointOfTheIsogenousCurve_ReturnsPointOnTheCurve(int start)
    {
        var real = FieldElements.FromInteger(start);
        var x = new Fp2(real, Fp.One);
        var gx = x.Square() * x + A * x + B;
        while (!Fp2Elements.IsSquare(gx))
        {
            x += Fp2.One;
            gx = x.Square() * x + A * x + B;
        }

        var y = gx.Sqrt();

        var point = G2Isogeny.Map(x, y);

        Assert.True(point.IsOnCurve);
        Assert.False(point.IsIdentity);
    }

    #endregion
}

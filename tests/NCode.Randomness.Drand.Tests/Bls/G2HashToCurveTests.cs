// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Text;
using NCode.Randomness.Drand.Bls;
using Neo.Cryptography.BLS12_381;

namespace NCode.Randomness.Drand.Tests.Bls;

public class G2HashToCurveTests
{
    // RFC 9380 appendix J.10.1: BLS12381G2_XMD:SHA-256_SSWU_RO_ test vectors. Each element of Fp2 is written as its c0
    // and its c1, the coefficients of 1 and I.
    private static ReadOnlySpan<byte> Domain =>
        "QUUX-V01-CS02-with-BLS12381G2_XMD:SHA-256_SSWU_RO_"u8;

    private static string Hex(Fp value) => Convert.ToHexStringLower(value.ToArray());

    #region HashToField Tests

    [Theory]
    [InlineData(
        "",
        "03dbc2cce174e91ba93cbb08f26b917f98194a2ea08d1cce75b2b9cc9f21689d80bd79b594a613d0a68eb807dfdc1cf8",
        "05a2acec64114845711a54199ea339abd125ba38253b70a92c876df10598bd1986b739cad67961eb94f7076511b3b39a",
        "02f99798e8a5acdeed60d7e18e9120521ba1f47ec090984662846bc825de191b5b7641148c0dbc237726a334473eee94",
        "145a81e418d4010cc027a68f14391b30074e89e60ee7a22f87217b2f6eb0c4b94c9115b436e6fa4607e95a98de30a435"
    )]
    [InlineData(
        "abc",
        "15f7c0aa8f6b296ab5ff9c2c7581ade64f4ee6f1bf18f55179ff44a2cf355fa53dd2a2158c5ecb17d7c52f63e7195771",
        "01c8067bf4c0ba709aa8b9abc3d1cef589a4758e09ef53732d670fd8739a7274e111ba2fcaa71b3d33df2a3a0c8529dd",
        "187111d5e088b6b9acfdfad078c4dacf72dcd17ca17c82be35e79f8c372a693f60a033b461d81b025864a0ad051a06e4",
        "08b852331c96ed983e497ebc6dee9b75e373d923b729194af8e72a051ea586f3538a6ebb1e80881a082fa2b24df9f566"
    )]
    public void HashToField_WithRfcVector_ReturnsTheElements(
        string message,
        string u0c0,
        string u0c1,
        string u1c0,
        string u1c1
    )
    {
        var bytes = Encoding.UTF8.GetBytes(message);

        var u = G2HashToCurve.HashToField(bytes, Domain);

        Assert.Equal(2, u.Length);
        Assert.Equal(u0c0, Hex(u[0].C0));
        Assert.Equal(u0c1, Hex(u[0].C1));
        Assert.Equal(u1c0, Hex(u[1].C0));
        Assert.Equal(u1c1, Hex(u[1].C1));
    }

    #endregion
}

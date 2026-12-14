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

    private static string Hex(Fp value)
    {
        var bytes = value.ToArray();
        return Convert.ToHexStringLower(bytes);
    }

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

        var actualU0c0 = Hex(u[0].C0);
        var actualU0c1 = Hex(u[0].C1);
        var actualU1c0 = Hex(u[1].C0);
        var actualU1c1 = Hex(u[1].C1);
        Assert.Equal(2, u.Length);
        Assert.Equal(u0c0, actualU0c0);
        Assert.Equal(u0c1, actualU0c1);
        Assert.Equal(u1c0, actualU1c0);
        Assert.Equal(u1c1, actualU1c1);
    }

    #endregion

    #region MapToCurve Tests

    [Theory]
    [InlineData(
        "03dbc2cce174e91ba93cbb08f26b917f98194a2ea08d1cce75b2b9cc9f21689d80bd79b594a613d0a68eb807dfdc1cf8",
        "05a2acec64114845711a54199ea339abd125ba38253b70a92c876df10598bd1986b739cad67961eb94f7076511b3b39a",
        "019ad3fc9c72425a998d7ab1ea0e646a1f6093444fc6965f1cad5a3195a7b1e099c050d57f45e3fa191cc6d75ed7458c",
        "171c88b0b0efb5eb2b88913a9e74fe111a4f68867b59db252ce5868af4d1254bfab77ebde5d61cd1a86fb2fe4a5a1c1d",
        "0ba10604e62bdd9eeeb4156652066167b72c8d743b050fb4c1016c31b505129374f76e03fa127d6a156213576910fef3",
        "0eb22c7a543d3d376e9716a49b72e79a89c9bfe9feee8533ed931cbb5373dde1fbcd7411d8052e02693654f71e15410a"
    )]
    [InlineData(
        "02f99798e8a5acdeed60d7e18e9120521ba1f47ec090984662846bc825de191b5b7641148c0dbc237726a334473eee94",
        "145a81e418d4010cc027a68f14391b30074e89e60ee7a22f87217b2f6eb0c4b94c9115b436e6fa4607e95a98de30a435",
        "113d2b9cd4bd98aee53470b27abc658d91b47a78a51584f3d4b950677cfb8a3e99c24222c406128c91296ef6b45608be",
        "13855912321c5cb793e9d1e88f6f8d342d49c0b0dbac613ee9e17e3c0b3c97dfbb5a49cc3fb45102fdbaf65e0efe2632",
        "0fd3def0b7574a1d801be44fde617162aa2e89da47f464317d9bb5abc3a7071763ce74180883ad7ad9a723a9afafcdca",
        "056f617902b3c0d0f78a9a8cbda43a26b65f602f8786540b9469b060db7b38417915b413ca65f875c130bebfaa59790c"
    )]
    [InlineData(
        "15f7c0aa8f6b296ab5ff9c2c7581ade64f4ee6f1bf18f55179ff44a2cf355fa53dd2a2158c5ecb17d7c52f63e7195771",
        "01c8067bf4c0ba709aa8b9abc3d1cef589a4758e09ef53732d670fd8739a7274e111ba2fcaa71b3d33df2a3a0c8529dd",
        "12b2e525281b5f4d2276954e84ac4f42cf4e13b6ac4228624e17760faf94ce5706d53f0ca1952f1c5ef75239aeed55ad",
        "05d8a724db78e570e34100c0bc4a5fa84ad5839359b40398151f37cff5a51de945c563463c9efbdda569850ee5a53e77",
        "02eacdc556d0bdb5d18d22f23dcb086dd106cad713777c7e6407943edbe0b3d1efe391eedf11e977fac55f9b94f2489c",
        "04bbe48bfd5814648d0b9e30f0717b34015d45a861425fabc1ee06fdfce36384ae2c808185e693ae97dcde118f34de41"
    )]
    [InlineData(
        "187111d5e088b6b9acfdfad078c4dacf72dcd17ca17c82be35e79f8c372a693f60a033b461d81b025864a0ad051a06e4",
        "08b852331c96ed983e497ebc6dee9b75e373d923b729194af8e72a051ea586f3538a6ebb1e80881a082fa2b24df9f566",
        "19f18cc5ec0c2f055e47c802acc3b0e40c337256a208001dde14b25afced146f37ea3d3ce16834c78175b3ed61f3c537",
        "15b0dadc256a258b4c68ea43605dffa6d312eef215c19e6474b3e101d33b661dfee43b51abbf96fee68fc6043ac56a58",
        "05e47c1781286e61c7ade887512bd9c2cb9f640d3be9cf87ea0bad24bd0ebfe946497b48a581ab6c7d4ca74b5147287f",
        "19f98db2f4a1fcdf56a9ced7b320ea9deecf57c8e59236b0dc21f6ee7229aa9705ce9ac7fe7a31c72edca0d92370c096"
    )]
    public void MapToCurve_WithRfcVector_ReturnsTheExpectedPoint(
        string uc0,
        string uc1,
        string xc0,
        string xc1,
        string yc0,
        string yc1
    )
    {
        var u = Fp2Elements.FromHex(uc0, uc1);

        var point = G2HashToCurve.MapToCurve(u);

        var actualXc0 = Hex(point.X.C0);
        var actualXc1 = Hex(point.X.C1);
        var actualYc0 = Hex(point.Y.C0);
        var actualYc1 = Hex(point.Y.C1);
        Assert.Equal(xc0, actualXc0);
        Assert.Equal(xc1, actualXc1);
        Assert.Equal(yc0, actualYc0);
        Assert.Equal(yc1, actualYc1);
    }

    // u = 0 makes tv1 zero, the exceptional case of RFC 9380 section 6.6.2. The expected point, map_to_curve(0) with
    // its cofactor cleared, comes from @noble/curves 2.4.0, whose hashToCurve gives RFC 9380 J.10.1's P for msg "": node
    // --input-type=module -e "import { bls12_381 } from '@noble/curves/bls12-381.js'; const p =
    // bls12_381.G2.mapToCurve([0n, 0n]).toAffine(); for (const v of [p.x.c0, p.x.c1, p.y.c0, p.y.c1])
    // console.log(v.toString(16).padStart(96, '0'));"
    [Fact]
    public void MapToCurve_WithZero_ClearsToTheReferencePoint()
    {
        var point = G2HashToCurve.MapToCurve(Fp2.Zero);
        var projective = new G2Projective(point);
        var cleared = projective.ClearCofactor();
        var affine = new G2Affine(cleared);
        var xc0 = Hex(affine.X.C0);
        var xc1 = Hex(affine.X.C1);
        var yc0 = Hex(affine.Y.C0);
        var yc1 = Hex(affine.Y.C1);

        Assert.Equal(
            "018320896ec9eef9d5e619848dc29ce266f413d02dd31d9b9d44ec0c79cd61f18b075ddba6d7bd20b7ff27a4b324bfce",
            xc0
        );
        Assert.Equal(
            "0a67d12118b5a35bb02d2e86b3ebfa7e23410db93de39fb06d7025fa95e96ffa428a7a27c3ae4dd4b40bd251ac658892",
            xc1
        );
        Assert.Equal(
            "0260e03644d1a2c321256b3246bad2b895cad13890cbe6f85df55106a0d334604fb143c7a042d878006271865bc35941",
            yc0
        );
        Assert.Equal(
            "04c69777a43f0bda07679d5805e63f18cf4e0e7c6112ac7f70266d199b4f76ae27c6269a3ceebdae30806e9a76aadf5c",
            yc1
        );
    }

    #endregion

    #region Hash Tests

    // The messages q128_ and a512_ are their prefix followed by 128 q or 512 a: repeat names how many of the prefix's
    // first character follow it.
    [Theory]
    [InlineData(
        "",
        0,
        "0141ebfbdca40eb85b87142e130ab689c673cf60f1a3e98d69335266f30d9b8d4ac44c1038e9dcdd5393faf5c41fb78a",
        "05cb8437535e20ecffaef7752baddf98034139c38452458baeefab379ba13dff5bf5dd71b72418717047f5b0f37da03d",
        "0503921d7f6a12805e72940b963c0cf3471c7b2a524950ca195d11062ee75ec076daf2d4bc358c4b190c0c98064fdd92",
        "12424ac32561493f3fe3c260708a12b7c620e7be00099a974e259ddc7d1f6395c3c811cdd19f1e8dbf3e9ecfdcbab8d6"
    )]
    [InlineData(
        "abc",
        0,
        "02c2d18e033b960562aae3cab37a27ce00d80ccd5ba4b7fe0e7a210245129dbec7780ccc7954725f4168aff2787776e6",
        "139cddbccdc5e91b9623efd38c49f81a6f83f175e80b06fc374de9eb4b41dfe4ca3a230ed250fbe3a2acf73a41177fd8",
        "1787327b68159716a37440985269cf584bcb1e621d3a7202be6ea05c4cfe244aeb197642555a0645fb87bf7466b2ba48",
        "00aa65dae3c8d732d10ecd2c50f8a1baf3001578f71c694e03866e9f3d49ac1e1ce70dd94a733534f106d4cec0eddd16"
    )]
    [InlineData(
        "abcdef0123456789",
        0,
        "121982811d2491fde9ba7ed31ef9ca474f0e1501297f68c298e9f4c0028add35aea8bb83d53c08cfc007c1e005723cd0",
        "190d119345b94fbd15497bcba94ecf7db2cbfd1e1fe7da034d26cbba169fb3968288b3fafb265f9ebd380512a71c3f2c",
        "05571a0f8d3c08d094576981f4a3b8eda0a8e771fcdcc8ecceaf1356a6acf17574518acb506e435b639353c2e14827c8",
        "0bb5e7572275c567462d91807de765611490205a941a5a6af3b1691bfe596c31225d3aabdf15faff860cb4ef17c7c3be"
    )]
    [InlineData(
        "q128_",
        128,
        "19a84dd7248a1066f737cc34502ee5555bd3c19f2ecdb3c7d9e24dc65d4e25e50d83f0f77105e955d78f4762d33c17da",
        "0934aba516a52d8ae479939a91998299c76d39cc0c035cd18813bec433f587e2d7a4fef038260eef0cef4d02aae3eb91",
        "14f81cd421617428bc3b9fe25afbb751d934a00493524bc4e065635b0555084dd54679df1536101b2c979c0152d09192",
        "09bcccfa036b4847c9950780733633f13619994394c23ff0b32fa6b795844f4a0673e20282d07bc69641cee04f5e5662"
    )]
    [InlineData(
        "a512_",
        512,
        "01a6ba2f9a11fa5598b2d8ace0fbe0a0eacb65deceb476fbbcb64fd24557c2f4b18ecfc5663e54ae16a84f5ab7f62534",
        "11fca2ff525572795a801eed17eb12785887c7b63fb77a42be46ce4a34131d71f7a73e95fee3f812aea3de78b4d01569",
        "0b6798718c8aed24bc19cb27f866f1c9effcdbf92397ad6448b5c9db90d2b9da6cbabf48adc1adf59a1a28344e79d57e",
        "03a47f8e6d1763ba0cad63d6114c0accbef65707825a511b251a660a9b3994249ae4e63fac38b23da0c398689ee2ab52"
    )]
    public void Hash_WithRfcVector_ReturnsTheExpectedPoint(
        string prefix,
        int repeat,
        string xc0,
        string xc1,
        string yc0,
        string yc1
    )
    {
        var message = repeat == 0 ? prefix : prefix + new string(prefix[0], repeat);
        var bytes = Encoding.UTF8.GetBytes(message);

        var point = G2HashToCurve.Hash(bytes, Domain);

        var actualXc0 = Hex(point.X.C0);
        var actualXc1 = Hex(point.X.C1);
        var actualYc0 = Hex(point.Y.C0);
        var actualYc1 = Hex(point.Y.C1);
        Assert.True(point.IsTorsionFree);
        Assert.Equal(xc0, actualXc0);
        Assert.Equal(xc1, actualXc1);
        Assert.Equal(yc0, actualYc0);
        Assert.Equal(yc1, actualYc1);
    }

    #endregion
}

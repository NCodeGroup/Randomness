// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Text;
using System.Text.Json;
using NCode.Randomness.Drand.Tests.Fixtures;
using NCode.Randomness.Drand.Tests.TestDrand;

namespace NCode.Randomness.Drand.Tests;

public class DrandRoundVerifierTests
{
    private static byte[] Utf8(string json) => Encoding.UTF8.GetBytes(json);

    private static void AssertInvalid(BeaconException exception, string fragment) =>
        AssertInvalid(exception, DrandDefaults.BeaconName, fragment);

    private static void AssertInvalid(BeaconException exception, string beacon, string fragment)
    {
        Assert.Equal(BeaconError.InvalidPulse, exception.Error);
        Assert.Equal(beacon, exception.Beacon);
        Assert.Contains(fragment, exception.Message, StringComparison.Ordinal);
    }

    private static string DefaultChainMember(long round, string name)
    {
        var json = DrandFixtures.DefaultRound(round);
        var document = JsonElement.Parse(json);
        return document.GetProperty(name).GetString() ?? string.Empty;
    }

    #region Verify Tests

    [Fact]
    public void Verify_WithDrandRound_ReturnsTheVerifiedPulse()
    {
        var json = DrandFixtures.Round(DrandFixtures.LatestRound);
        var round = Utf8(json);
        var signature = JsonElement.Parse(json).GetProperty("signature").GetString();

        var pulse = new DrandRoundVerifier().Verify(round);

        var randomness = Convert.ToHexStringLower(pulse.Randomness);
        Assert.Equal(DrandDefaults.BeaconName, pulse.Beacon);
        Assert.Equal(DrandDefaults.ChainHash, pulse.Chain);
        Assert.Equal(DrandFixtures.LatestRound, pulse.Round);
        Assert.Equal(signature, pulse.Id);
        Assert.Equal(DrandFixtures.LatestTimestamp, pulse.Timestamp);
        Assert.Equal(DrandFixtures.LatestRandomness, randomness);
    }

    [Fact]
    public void Verify_WithTamperedRound_IsInvalid()
    {
        var tampered = DrandFixtures
            .Round(DrandFixtures.LatestRound)
            .Replace("\"round\":34271222", "\"round\":34271223", StringComparison.Ordinal);
        var round = Utf8(tampered);
        var verifier = new DrandRoundVerifier();

        var exception = Assert.Throws<BeaconException>(() => verifier.Verify(round));

        AssertInvalid(exception, "does not verify");
    }

    [Fact]
    public void Verify_WhenTheRoundIsNotTheChains_IsInvalid()
    {
        var json = DrandTestChain.Json(5);
        var round = Utf8(json);
        var verifier = new DrandRoundVerifier();

        var exception = Assert.Throws<BeaconException>(() => verifier.Verify(round));

        AssertInvalid(exception, "does not verify");
    }

    [Fact]
    public void Verify_WithMalformedJson_IsInvalid()
    {
        var round = "{"u8.ToArray();
        var verifier = new DrandRoundVerifier();

        var exception = Assert.Throws<BeaconException>(() => verifier.Verify(round));

        AssertInvalid(exception, "not valid JSON");
    }

    [Fact]
    public void Verify_WithAnotherPinnedChain_AcceptsItsRounds()
    {
        var json = DrandTestChain.Json(5);
        var round = Utf8(json);

        var pulse = new DrandRoundVerifier(DrandTestChain.Chain).Verify(round);

        var timestamp = DrandTestChain.Chain.TimeOf(5);
        Assert.Equal(5, pulse.Round);
        Assert.Equal(DrandTestChain.Chain.Hash, pulse.Chain);
        Assert.Equal(timestamp, pulse.Timestamp);
    }

    [Fact]
    public void Verify_WithDefaultChainRound_ReturnsTheVerifiedPulse()
    {
        var json = DrandFixtures.DefaultRound(DrandFixtures.DefaultLatestRound);
        var round = Utf8(json);
        var signature = DefaultChainMember(DrandFixtures.DefaultLatestRound, "signature");

        var pulse = new DrandRoundVerifier(DrandDefaultChain.ChainHash).Verify(round);

        var randomness = Convert.ToHexStringLower(pulse.Randomness);
        Assert.Equal(DrandDefaultChain.BeaconName, pulse.Beacon);
        Assert.Equal(DrandDefaultChain.ChainHash, pulse.Chain);
        Assert.Equal(DrandFixtures.DefaultLatestRound, pulse.Round);
        Assert.Equal(signature, pulse.Id);
        Assert.Equal(DrandFixtures.DefaultLatestTimestamp, pulse.Timestamp);
        Assert.Equal(DrandFixtures.DefaultLatestRandomness, randomness);
    }

    [Fact]
    public void Verify_WithDefaultChainRoundOne_ReturnsItsPulse()
    {
        var json = DrandFixtures.DefaultRound(1);
        var round = Utf8(json);

        var pulse = new DrandRoundVerifier(DrandDefaultChain.ChainHash).Verify(round);

        var randomness = Convert.ToHexStringLower(pulse.Randomness);
        Assert.Equal(1, pulse.Round);
        Assert.Equal(DrandFixtures.DefaultFirstRandomness, randomness);
    }

    [Fact]
    public void Verify_WithWrongPreviousSignatureOnTheDefaultChain_IsInvalid()
    {
        var previous = DefaultChainMember(2, "previous_signature");
        var wrong = DefaultChainMember(DrandFixtures.DefaultLatestRound, "previous_signature");
        var json = DrandFixtures.DefaultRound(2).Replace(previous, wrong, StringComparison.Ordinal);
        var round = Utf8(json);
        var verifier = new DrandRoundVerifier(DrandDefaultChain.ChainHash);

        var exception = Assert.Throws<BeaconException>(() => verifier.Verify(round));

        AssertInvalid(exception, DrandDefaultChain.BeaconName, "does not verify");
    }

    [Fact]
    public void Verify_WithSignatureOffG2_IsInvalid()
    {
        var signature = DefaultChainMember(2, "signature");
        var offG2 = "80" + new string('0', 190);
        var json = DrandFixtures
            .DefaultRound(2)
            .Replace(signature, offG2, StringComparison.Ordinal);
        var round = Utf8(json);
        var verifier = new DrandRoundVerifier(DrandDefaultChain.ChainHash);

        var exception = Assert.Throws<BeaconException>(() => verifier.Verify(round));

        AssertInvalid(exception, DrandDefaultChain.BeaconName, "not a point of G2");
    }

    [Fact]
    public void Verify_WithAnotherChainsSignatureOnTheDefaultChain_IsInvalid()
    {
        var previousHex = DefaultChainMember(2, "previous_signature");
        var previous = Convert.FromHexString(previousHex);
        var json = DrandTestChain.ChainedJson(2, previous);
        var round = Utf8(json);
        var verifier = new DrandRoundVerifier(DrandDefaultChain.ChainHash);

        var exception = Assert.Throws<BeaconException>(() => verifier.Verify(round));

        AssertInvalid(exception, DrandDefaultChain.BeaconName, "does not verify");
    }

    [Fact]
    public void Verify_WithQuicknetRoundOnTheDefaultChain_IsInvalid()
    {
        var json = DrandFixtures.Round(DrandFixtures.LatestRound);
        var round = Utf8(json);
        var verifier = new DrandRoundVerifier(DrandDefaultChain.ChainHash);

        var exception = Assert.Throws<BeaconException>(() => verifier.Verify(round));

        AssertInvalid(exception, DrandDefaultChain.BeaconName, "96 bytes of hexadecimal");
    }

    [Fact]
    public void Verify_WithDefaultChainRoundOnQuicknet_IsInvalid()
    {
        var json = DrandFixtures.DefaultRound(DrandFixtures.DefaultLatestRound);
        var round = Utf8(json);
        var verifier = new DrandRoundVerifier();

        var exception = Assert.Throws<BeaconException>(() => verifier.Verify(round));

        AssertInvalid(exception, "48 bytes of hexadecimal");
    }

    #endregion

    #region Constructor Tests

    [Fact]
    public void Constructor_WithQuicknetHash_PinsQuicknet()
    {
        var json = DrandFixtures.Round(DrandFixtures.LatestRound);
        var round = Utf8(json);

        var pulse = new DrandRoundVerifier(DrandDefaults.ChainHash).Verify(round);

        Assert.Equal(DrandDefaults.BeaconName, pulse.Beacon);
        Assert.Equal(DrandDefaults.ChainHash, pulse.Chain);
    }

    [Fact]
    public void Constructor_WithUnknownHash_Throws()
    {
        var hash = new string('0', 64);

        var exception = Assert.Throws<ArgumentException>(() => new DrandRoundVerifier(hash));

        Assert.Equal("chainHash", exception.ParamName);
    }

    [Fact]
    public void Constructor_WithNullHash_Throws()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
            new DrandRoundVerifier((string)null!)
        );

        Assert.Equal("chainHash", exception.ParamName);
    }

    #endregion
}

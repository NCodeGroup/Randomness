// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;
using NCode.Randomness.Drand.Bls;
using NCode.Randomness.Drand.Rounds;
using NCode.Randomness.Drand.Tests.Fixtures;
using NCode.Randomness.Drand.Tests.TestDrand;

namespace NCode.Randomness.Drand.Tests.Rounds;

// ChainedG2Scheme is tested through DrandRound.Verify, its only caller, with round documents of the default chain:
// DrandRound reads the signature at the scheme's length and hands the scheme the document, so these tests cover both.
public class ChainedG2SchemeTests
{
    private static JsonElement Parse(string json)
    {
        var options = new JsonDocumentOptions { MaxDepth = 16, AllowDuplicateProperties = false };
        return JsonElement.Parse(json, options);
    }

    private static string MemberOf(long round, string name)
    {
        var text = DrandFixtures.DefaultRound(round);
        var document = Parse(text);
        var member = document.GetProperty(name);
        return member.GetString() ?? string.Empty;
    }

    private static string RoundJson(long round, string signature, string previousSignature) =>
        $$"""{"round":{{round}},"signature":"{{signature}}","previous_signature":"{{previousSignature}}"}""";

    private static DrandFormatException AssertRejected(string text, DrandChain chain)
    {
        var json = Parse(text);
        return Assert.Throws<DrandFormatException>(() => DrandRound.Verify(json, chain));
    }

    #region Verify Tests

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(DrandFixtures.DefaultLatestRound)]
    public void Verify_WithFixtureRound_ReturnsRound(long number)
    {
        var text = DrandFixtures.DefaultRound(number);
        var json = Parse(text);

        var round = DrandRound.Verify(json, DrandChain.Default);
        var signature = Convert.ToHexStringLower(round.Signature);
        var randomness = Convert.ToHexStringLower(round.Randomness);
        var timestamp = DrandChain.Default.TimeOf(number);
        var expectedSignature = MemberOf(number, "signature");
        var expectedRandomness = MemberOf(number, "randomness");

        Assert.Equal(number, round.Round);
        Assert.Equal(expectedSignature, signature);
        Assert.Equal(expectedRandomness, randomness);
        Assert.Equal(timestamp, round.Timestamp);
    }

    [Fact]
    public void Verify_WithLatestFixtureRound_HasItsTimestampAndRandomness()
    {
        var text = DrandFixtures.DefaultRound(DrandFixtures.DefaultLatestRound);
        var json = Parse(text);

        var round = DrandRound.Verify(json, DrandChain.Default);
        var randomness = Convert.ToHexStringLower(round.Randomness);

        Assert.Equal(DrandFixtures.DefaultLatestTimestamp, round.Timestamp);
        Assert.Equal(DrandFixtures.DefaultLatestRandomness, randomness);
    }

    [Fact]
    public void Verify_WithWrongPreviousSignature_Throws()
    {
        var signature = MemberOf(2, "signature");
        var wrong = MemberOf(DrandFixtures.DefaultLatestRound, "previous_signature");
        var text = RoundJson(2, signature, wrong);

        var exception = AssertRejected(text, DrandChain.Default);

        Assert.Contains("does not verify", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Verify_WithSignatureOfAnotherRound_Throws()
    {
        var signature = MemberOf(2, "signature");
        var previous = MemberOf(2, "previous_signature");
        var text = RoundJson(3, signature, previous);

        var exception = AssertRejected(text, DrandChain.Default);

        Assert.Contains("does not verify", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Verify_WithPointOutsideG2_Throws()
    {
        var previous = MemberOf(2, "previous_signature");
        var signature = "80" + new string('0', 190);
        var text = RoundJson(2, signature, previous);

        var exception = AssertRejected(text, DrandChain.Default);

        Assert.Contains("not a point of G2", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Verify_WithPointOfTheCurveOutsideG2_Throws()
    {
        var u = Fp2Elements.FromHex("1", "0");
        var point = G2HashToCurve.MapToCurve(u);
        var compressed = point.ToCompressed();
        var signature = Convert.ToHexStringLower(compressed);
        var previous = MemberOf(2, "previous_signature");
        var text = RoundJson(2, signature, previous);

        var exception = AssertRejected(text, DrandChain.Default);

        Assert.True(point.IsOnCurve);
        Assert.False(point.IsTorsionFree);
        Assert.Contains("not a point of G2", exception.Message, StringComparison.Ordinal);
    }

    // The library refuses the identity's encoding as it decodes it, with ArithmeticException, so the scheme has no
    // identity check of its own. Were a later version of the library to decode it, the pairing would refuse it
    // instead, and this test would fail on the message.
    [Fact]
    public void Verify_WithIdentityEncoding_ThrowsNotAPointOfG2()
    {
        var previous = MemberOf(2, "previous_signature");
        var signature = "c0" + new string('0', 190);
        var text = RoundJson(2, signature, previous);

        var exception = AssertRejected(text, DrandChain.Default);

        Assert.Equal("The signature of round 2 is not a point of G2.", exception.Message);
        Assert.IsType<ArithmeticException>(exception.InnerException);
    }

    [Fact]
    public void Verify_WithTestChainRound_VerifiesOnItsChain()
    {
        var previousHex = MemberOf(2, "previous_signature");
        var previous = Convert.FromHexString(previousHex);
        var text = DrandTestChain.ChainedJson(2, previous);
        var json = Parse(text);

        var round = DrandRound.Verify(json, DrandTestChain.ChainedChain);

        Assert.Equal(2, round.Round);
    }

    [Fact]
    public void Verify_WithAnotherChainsSignature_Throws()
    {
        var previousHex = MemberOf(2, "previous_signature");
        var previous = Convert.FromHexString(previousHex);
        var text = DrandTestChain.ChainedJson(2, previous);

        var exception = AssertRejected(text, DrandChain.Default);

        Assert.Contains("does not verify", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Verify_WithQuicknetRound_Throws()
    {
        var text = DrandFixtures.Round(DrandFixtures.LatestRound);

        var exception = AssertRejected(text, DrandChain.Default);

        Assert.Contains("96 bytes of hexadecimal", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Verify_WithDefaultChainRoundOnQuicknet_Throws()
    {
        var text = DrandFixtures.DefaultRound(2);

        var exception = AssertRejected(text, DrandChain.Quicknet);

        Assert.Contains("48 bytes of hexadecimal", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Verify_WithoutPreviousSignature_Throws()
    {
        var signature = MemberOf(2, "signature");
        var text = $$"""{"round":2,"signature":"{{signature}}"}""";

        var exception = AssertRejected(text, DrandChain.Default);

        Assert.Contains(
            "'previous_signature' is missing",
            exception.Message,
            StringComparison.Ordinal
        );
    }

    [Theory]
    [InlineData(1, 96)]
    [InlineData(2, 32)]
    public void Verify_WithPreviousSignatureOfTheWrongLength_Throws(long number, int length)
    {
        var signature = MemberOf(number, "signature");
        var previous = new string('a', length * 2);
        var text = RoundJson(number, signature, previous);

        var exception = AssertRejected(text, DrandChain.Default);

        Assert.Contains("'previous_signature'", exception.Message, StringComparison.Ordinal);
        Assert.Contains("bytes of hexadecimal", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Verify_WithNonHexPreviousSignature_Throws()
    {
        var signature = MemberOf(2, "signature");
        var previous = new string('z', 192);
        var text = RoundJson(2, signature, previous);

        var exception = AssertRejected(text, DrandChain.Default);

        Assert.Contains("96 bytes of hexadecimal", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Verify_WithNonStringPreviousSignature_Throws()
    {
        var signature = MemberOf(2, "signature");
        var text = $$"""{"round":2,"signature":"{{signature}}","previous_signature":5}""";

        var exception = AssertRejected(text, DrandChain.Default);

        Assert.Contains("96 bytes of hexadecimal", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Verify_WithWrongRandomness_Throws()
    {
        var signature = MemberOf(2, "signature");
        var previous = MemberOf(2, "previous_signature");
        var zeros = new string('0', 64);
        var text =
            $$"""{"round":2,"randomness":"{{zeros}}","signature":"{{signature}}","previous_signature":"{{previous}}"}""";

        var exception = AssertRejected(text, DrandChain.Default);

        Assert.Contains("not the hash", exception.Message, StringComparison.Ordinal);
    }

    #endregion
}

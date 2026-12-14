// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;
using NCode.Randomness.Drand.Rounds;
using NCode.Randomness.Drand.Tests.Fixtures;

namespace NCode.Randomness.Drand.Tests.Rounds;

public class DrandChainTests
{
    #region Quicknet Property Tests

    [Fact]
    public void Quicknet_Defaults_MatchTheSavedInfoDocument()
    {
        var info = JsonElement.Parse(DrandFixtures.Info);
        var publicKey = info.GetProperty("public_key").GetString();
        var hash = info.GetProperty("hash").GetString();
        var period = info.GetProperty("period").GetInt32();
        var genesisTime = info.GetProperty("genesis_time").GetInt64();
        var scheme = info.GetProperty("schemeID").GetString();

        Assert.Equal(DrandDefaults.PublicKey, publicKey);
        Assert.Equal(DrandDefaults.ChainHash, hash);
        Assert.Equal(DrandDefaults.Period, period);
        Assert.Equal(DrandDefaults.GenesisTime, genesisTime);
        Assert.Equal("bls-unchained-g1-rfc9380", scheme);
    }

    [Fact]
    public void Quicknet_PublicKey_IsNotIdentityAndIsInSubgroup()
    {
        var scheme = Assert.IsType<UnchainedG1Scheme>(DrandChain.Quicknet.Scheme);
        var key = scheme.PublicKey;

        Assert.False(key.IsIdentity);
        Assert.True(key.IsTorsionFree);
    }

    [Fact]
    public void Quicknet_Constants_MatchDefaults()
    {
        var chain = DrandChain.Quicknet;

        Assert.Equal(DrandDefaults.BeaconName, chain.BeaconName);
        Assert.Equal(DrandDefaults.ChainHash, chain.Hash);
        Assert.Equal(DrandDefaults.GenesisTime, chain.GenesisTime);
        Assert.Equal(DrandDefaults.Period, chain.Period);
    }

    #endregion

    #region Default Property Tests

    [Fact]
    public void Default_Constants_MatchDrandDefaultChain()
    {
        var chain = DrandChain.Default;

        Assert.Equal(DrandDefaultChain.BeaconName, chain.BeaconName);
        Assert.Equal(DrandDefaultChain.ChainHash, chain.Hash);
        Assert.Equal(DrandDefaultChain.GenesisTime, chain.GenesisTime);
        Assert.Equal(DrandDefaultChain.Period, chain.Period);
    }

    [Fact]
    public void Default_PublicKey_IsNotIdentityAndIsInSubgroup()
    {
        var scheme = Assert.IsType<ChainedG2Scheme>(DrandChain.Default.Scheme);
        var key = scheme.PublicKey;

        Assert.False(key.IsIdentity);
        Assert.True(key.IsTorsionFree);
    }

    [Fact]
    public void Default_Scheme_IsTheChainedSchemeTheSavedInfoDocumentNames()
    {
        var info = JsonElement.Parse(DrandFixtures.DefaultInfo);
        var schemeId = info.GetProperty("schemeID").GetString();

        Assert.Equal("pedersen-bls-chained", schemeId);
        Assert.IsType<ChainedG2Scheme>(DrandChain.Default.Scheme);
    }

    [Fact]
    public void Default_TimeOfLatestFixtureRound_ReturnsItsTimestamp()
    {
        var actual = DrandChain.Default.TimeOf(DrandFixtures.DefaultLatestRound);

        Assert.Equal(DrandFixtures.DefaultLatestTimestamp, actual);
    }

    #endregion

    #region FromHash Tests

    [Fact]
    public void FromHash_WithQuicknetHash_ReturnsQuicknet()
    {
        var actual = DrandChain.FromHash(DrandDefaults.ChainHash);

        Assert.Same(DrandChain.Quicknet, actual);
    }

    [Fact]
    public void FromHash_WithDefaultChainHash_ReturnsDefault()
    {
        var actual = DrandChain.FromHash(DrandDefaultChain.ChainHash);

        Assert.Same(DrandChain.Default, actual);
    }

    [Fact]
    public void FromHash_WithUppercaseHash_ReturnsTheChain()
    {
        var hash = DrandDefaultChain.ChainHash.ToUpperInvariant();

        var actual = DrandChain.FromHash(hash);

        Assert.Same(DrandChain.Default, actual);
    }

    [Fact]
    public void FromHash_WithUnknownHash_Throws()
    {
        var hash = new string('0', 64);

        var exception = Assert.Throws<ArgumentException>(() => DrandChain.FromHash(hash));

        Assert.Equal("chainHash", exception.ParamName);
    }

    [Fact]
    public void FromHash_WithNull_Throws()
    {
        var exception = Assert.Throws<ArgumentNullException>(() => DrandChain.FromHash(null!));

        Assert.Equal("chainHash", exception.ParamName);
    }

    #endregion

    #region MaxRound Property Tests

    [Fact]
    public void MaxRound_OfQuicknet_IsTheLastRepresentableRound()
    {
        Assert.Equal(83_903_165_811L, DrandChain.Quicknet.MaxRound);
    }

    #endregion

    #region TimeOf Tests

    [Fact]
    public void TimeOf_WithFirstRound_ReturnsGenesis()
    {
        var expected = new DateTimeOffset(2023, 8, 23, 15, 9, 27, TimeSpan.Zero);

        var actual = DrandChain.Quicknet.TimeOf(1);

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void TimeOf_WithLatestRound_ReturnsLatestTimestamp()
    {
        var actual = DrandChain.Quicknet.TimeOf(DrandFixtures.LatestRound);

        Assert.Equal(DrandFixtures.LatestTimestamp, actual);
    }

    [Fact]
    public void TimeOf_WithMaxRound_ReturnsItsTime()
    {
        var expected = new DateTimeOffset(9999, 12, 31, 23, 59, 57, TimeSpan.Zero);
        var chain = DrandChain.Quicknet;

        var actual = chain.TimeOf(chain.MaxRound);

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void TimeOf_WithZero_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DrandChain.Quicknet.TimeOf(0));
    }

    [Fact]
    public void TimeOf_WithRoundAfterMax_Throws()
    {
        var chain = DrandChain.Quicknet;

        Assert.Throws<ArgumentOutOfRangeException>(() => chain.TimeOf(chain.MaxRound + 1));
    }

    #endregion

    #region RoundAt Tests

    [Fact]
    public void RoundAt_WithGenesis_ReturnsFirstRound()
    {
        var genesis = new DateTimeOffset(2023, 8, 23, 15, 9, 27, TimeSpan.Zero);

        var actual = DrandChain.Quicknet.RoundAt(genesis);

        Assert.Equal(1, actual);
    }

    [Fact]
    public void RoundAt_WithLastTickBeforeNextRound_ReturnsEarlierRound()
    {
        var time = DrandFixtures.LatestTimestamp.AddSeconds(DrandDefaults.Period).AddTicks(-1);

        var actual = DrandChain.Quicknet.RoundAt(time);

        Assert.Equal(DrandFixtures.LatestRound, actual);
    }

    [Fact]
    public void RoundAt_WithTimeOfNextRound_ReturnsNextRound()
    {
        var time = DrandFixtures.LatestTimestamp.AddSeconds(DrandDefaults.Period);

        var actual = DrandChain.Quicknet.RoundAt(time);

        Assert.Equal(DrandFixtures.LatestRound + 1, actual);
    }

    [Fact]
    public void RoundAt_WithOffset_ReturnsRoundOfSameInstant()
    {
        var offset = TimeSpan.FromHours(2);
        var time = new DateTimeOffset(2026, 11, 25, 16, 30, 31, offset);

        var actual = DrandChain.Quicknet.RoundAt(time);

        Assert.Equal(DrandFixtures.LatestRound, actual);
    }

    [Fact]
    public void RoundAt_WithMaxValue_ReturnsMaxRound()
    {
        var chain = DrandChain.Quicknet;

        var actual = chain.RoundAt(DateTimeOffset.MaxValue);

        Assert.Equal(chain.MaxRound, actual);
    }

    [Fact]
    public void RoundAt_WithTickBeforeGenesis_Throws()
    {
        var genesis = new DateTimeOffset(2023, 8, 23, 15, 9, 27, TimeSpan.Zero);
        var time = genesis.AddTicks(-1);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            DrandChain.Quicknet.RoundAt(time)
        );

        Assert.Equal("time", exception.ParamName);
    }

    #endregion
}

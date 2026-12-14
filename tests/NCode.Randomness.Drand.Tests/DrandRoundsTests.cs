// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using NCode.Randomness.Drand.Tests.Fixtures;

namespace NCode.Randomness.Drand.Tests;

public class DrandRoundsTests
{
    #region RoundAt Tests

    [Fact]
    public void RoundAt_WithTimeOfRound_ReturnsThatRound()
    {
        var actual = DrandRounds.RoundAt(DrandFixtures.LatestTimestamp);

        Assert.Equal(DrandFixtures.LatestRound, actual);
    }

    [Fact]
    public void RoundAt_WithTimeBetweenRounds_ReturnsEarlierRound()
    {
        var time = DrandFixtures.LatestTimestamp.AddSeconds(1);

        var actual = DrandRounds.RoundAt(time);

        Assert.Equal(DrandFixtures.LatestRound, actual);
    }

    [Fact]
    public void RoundAt_WithTimeBeforeGenesis_Throws()
    {
        var time = new DateTimeOffset(2023, 8, 23, 15, 9, 26, TimeSpan.Zero);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => DrandRounds.RoundAt(time));

        Assert.Equal("time", exception.ParamName);
    }

    [Fact]
    public void RoundAt_WithFutureTime_ReturnsRoundDueThen()
    {
        var time = new DateTimeOffset(2100, 1, 1, 0, 0, 1, TimeSpan.Zero);

        var actual = DrandRounds.RoundAt(time);

        Assert.Equal(803_213_812L, actual);
    }

    [Fact]
    public void RoundAt_WithDefaultChainHash_ReturnsTheDefaultChainsRound()
    {
        var time = DrandFixtures.DefaultLatestTimestamp.AddSeconds(29);

        var actual = DrandRounds.RoundAt(DrandDefaultChain.ChainHash, time);

        Assert.Equal(DrandFixtures.DefaultLatestRound, actual);
    }

    [Fact]
    public void RoundAt_WithQuicknetHash_ReturnsTheQuicknetRound()
    {
        var actual = DrandRounds.RoundAt(DrandDefaults.ChainHash, DrandFixtures.LatestTimestamp);

        Assert.Equal(DrandFixtures.LatestRound, actual);
    }

    [Fact]
    public void RoundAt_WithTimeBeforeTheDefaultChainsGenesis_Throws()
    {
        var time = new DateTimeOffset(2020, 7, 22, 15, 17, 29, TimeSpan.Zero);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            DrandRounds.RoundAt(DrandDefaultChain.ChainHash, time)
        );

        Assert.Equal("time", exception.ParamName);
    }

    [Fact]
    public void RoundAt_WithUnknownChainHash_Throws()
    {
        var hash = new string('0', 64);

        var exception = Assert.Throws<ArgumentException>(() =>
            DrandRounds.RoundAt(hash, DrandFixtures.LatestTimestamp)
        );

        Assert.Equal("chainHash", exception.ParamName);
    }

    [Fact]
    public void RoundAt_WithNullChainHash_Throws()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
            DrandRounds.RoundAt(null!, DrandFixtures.LatestTimestamp)
        );

        Assert.Equal("chainHash", exception.ParamName);
    }

    #endregion

    #region TimeOf Tests

    [Fact]
    public void TimeOf_WithLatestRound_ReturnsLatestTimestamp()
    {
        var actual = DrandRounds.TimeOf(DrandFixtures.LatestRound);

        Assert.Equal(DrandFixtures.LatestTimestamp, actual);
    }

    [Fact]
    public void TimeOf_WithFutureRound_ReturnsItsTime()
    {
        var expected = new DateTimeOffset(2100, 1, 1, 0, 0, 0, TimeSpan.Zero);

        var actual = DrandRounds.TimeOf(803_213_812L);

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void TimeOf_WithZero_Throws()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => DrandRounds.TimeOf(0));

        Assert.Equal("round", exception.ParamName);
    }

    [Fact]
    public void TimeOf_WithDefaultChainHash_ReturnsTheDefaultChainsTime()
    {
        var actual = DrandRounds.TimeOf(
            DrandDefaultChain.ChainHash,
            DrandFixtures.DefaultLatestRound
        );

        Assert.Equal(DrandFixtures.DefaultLatestTimestamp, actual);
    }

    [Fact]
    public void TimeOf_WithDefaultChainsFirstRound_ReturnsItsGenesis()
    {
        var expected = new DateTimeOffset(2020, 7, 22, 15, 17, 30, TimeSpan.Zero);

        var actual = DrandRounds.TimeOf(DrandDefaultChain.ChainHash, 1);

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void TimeOf_WithUnknownChainHash_Throws()
    {
        var hash = new string('0', 64);

        var exception = Assert.Throws<ArgumentException>(() => DrandRounds.TimeOf(hash, 1));

        Assert.Equal("chainHash", exception.ParamName);
    }

    [Fact]
    public void TimeOf_WithNullChainHash_Throws()
    {
        var exception = Assert.Throws<ArgumentNullException>(() => DrandRounds.TimeOf(null!, 1));

        Assert.Equal("chainHash", exception.ParamName);
    }

    #endregion
}

// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;
using NCode.Randomness.Drand.Tests.Fixtures;

namespace NCode.Randomness.Drand.Tests;

public class DrandDefaultChainTests
{
    private static JsonElement InfoMember(string name)
    {
        var info = JsonElement.Parse(DrandFixtures.DefaultInfo);
        return info.GetProperty(name);
    }

    #region BeaconName Property Tests

    [Fact]
    public void BeaconName_Always_IsDrandDefault()
    {
        Assert.Equal("drand-default", DrandDefaultChain.BeaconName);
    }

    #endregion

    #region ChainHash Property Tests

    [Fact]
    public void ChainHash_Always_MatchesTheSavedInfoDocumentOfTheDefaultBeacon()
    {
        var metadata = InfoMember("metadata");
        var beaconId = metadata.GetProperty("beaconID").GetString();
        var hash = InfoMember("hash").GetString();

        Assert.Equal("default", beaconId);
        Assert.Equal(DrandDefaultChain.ChainHash, hash);
    }

    #endregion

    #region PublicKey Property Tests

    [Fact]
    public void PublicKey_Always_MatchesTheSavedInfoDocument()
    {
        var publicKey = InfoMember("public_key").GetString();

        Assert.Equal(DrandDefaultChain.PublicKey, publicKey);
    }

    #endregion

    #region GenesisTime Property Tests

    [Fact]
    public void GenesisTime_Always_MatchesTheSavedInfoDocument()
    {
        var genesisTime = InfoMember("genesis_time").GetInt64();

        Assert.Equal(DrandDefaultChain.GenesisTime, genesisTime);
    }

    #endregion

    #region Period Property Tests

    [Fact]
    public void Period_Always_MatchesTheSavedInfoDocument()
    {
        var period = InfoMember("period").GetInt32();

        Assert.Equal(DrandDefaultChain.Period, period);
    }

    #endregion
}

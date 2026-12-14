// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;
using NCode.Randomness.Drand.Tests.Fixtures;

namespace NCode.Randomness.Drand.Tests;

public class DrandDefaultChainTests
{
    #region Constants Tests

    [Fact]
    public void Constants_MatchTheSavedInfoDocument()
    {
        var info = JsonElement.Parse(DrandFixtures.DefaultInfo);
        var publicKey = info.GetProperty("public_key").GetString();
        var hash = info.GetProperty("hash").GetString();
        var period = info.GetProperty("period").GetInt32();
        var genesisTime = info.GetProperty("genesis_time").GetInt64();
        var scheme = info.GetProperty("schemeID").GetString();
        var beaconId = info.GetProperty("metadata").GetProperty("beaconID").GetString();

        Assert.Equal(DrandDefaultChain.PublicKey, publicKey);
        Assert.Equal(DrandDefaultChain.ChainHash, hash);
        Assert.Equal(DrandDefaultChain.Period, period);
        Assert.Equal(DrandDefaultChain.GenesisTime, genesisTime);
        Assert.Equal("pedersen-bls-chained", scheme);
        Assert.Equal("default", beaconId);
        Assert.Equal("drand-default", DrandDefaultChain.BeaconName);
    }

    #endregion
}

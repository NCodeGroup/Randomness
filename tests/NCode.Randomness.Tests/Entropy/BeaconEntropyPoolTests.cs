// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using NCode.Randomness.Entropy;
using NCode.Randomness.Tests.TestDoubles;

namespace NCode.Randomness.Tests.Entropy;

public class BeaconEntropyPoolTests
{
    #region Mix Tests

    [Fact]
    public void Current_BeforeAnyPulse_IsEmpty()
    {
        var pool = new BeaconEntropyPool();

        Assert.Equal(0, pool.Current.Epoch);
        var emptyDigest = pool.Current.Digest.ToArray();
        Assert.Equal(new byte[BeaconEntropySnapshot.DigestLength], emptyDigest);
    }

    [Fact]
    public void Mix_WithPulse_AdvancesTheEpochAndDigest()
    {
        var pool = new BeaconEntropyPool();

        var firstPulse = Pulses.Create("a", 1, Pulses.Epoch);
        var first = pool.Mix(firstPulse);
        var secondPulse = Pulses.Create("a", 2, Pulses.Epoch);
        var second = pool.Mix(secondPulse);

        Assert.Equal(2, second.Epoch);
        Assert.Same(second, pool.Current);
        var firstDigest = first.Digest.ToArray();
        var secondDigest = second.Digest.ToArray();
        Assert.NotEqual(firstDigest, secondDigest);
    }

    [Fact]
    public void Mix_WithSamePulses_IsDeterministic()
    {
        var first = new BeaconEntropyPool();
        var second = new BeaconEntropyPool();

        var firstPulse = Pulses.Create("a", 1, Pulses.Epoch);
        first.Mix(firstPulse);
        var secondPulse = Pulses.Create("a", 1, Pulses.Epoch);
        second.Mix(secondPulse);

        var firstDigest = first.Current.Digest.ToArray();
        var secondDigest = second.Current.Digest.ToArray();
        Assert.Equal(firstDigest, secondDigest);
    }

    [Fact]
    public void Mix_WithFieldsThatConcatenateAlike_DiffersByLengthPrefix()
    {
        var first = new BeaconEntropyPool();
        var second = new BeaconEntropyPool();

        var firstPulse = Pulses.Create("ab", 1, Pulses.Epoch, chain: "c");
        first.Mix(firstPulse);
        var secondPulse = Pulses.Create("a", 1, Pulses.Epoch, chain: "bc");
        second.Mix(secondPulse);

        var firstDigest = first.Current.Digest.ToArray();
        var secondDigest = second.Current.Digest.ToArray();
        Assert.NotEqual(firstDigest, secondDigest);
    }

    [Fact]
    public void Mix_WithNull_Throws()
    {
        var pool = new BeaconEntropyPool();

        Assert.Throws<ArgumentNullException>(() => pool.Mix(null!));
    }

    #endregion
}

// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Neo.Cryptography.BLS12_381;

namespace NCode.Randomness.Drand.Rounds;

/// <summary>
/// A drand chain pinned by the name of the beacon that follows it, its hash, its signature scheme with the group public
/// key, its genesis time and its period.
/// </summary>
/// <param name="beaconName">The name of the beacon that follows the chain.</param>
/// <param name="hash">The chain hash, in lowercase hex.</param>
/// <param name="scheme">The signature scheme, which holds the group public key every round is verified against.</param>
/// <param name="genesisTime">The time of round 1, in Unix seconds.</param>
/// <param name="period">The seconds between rounds.</param>
internal sealed class DrandChain(
    string beaconName,
    string hash,
    DrandScheme scheme,
    long genesisTime,
    int period
)
{
    /// <summary>
    /// Gets the quicknet chain, pinned from <see cref="DrandDefaults"/>.
    /// </summary>
    public static DrandChain Quicknet { get; } = CreateQuicknet();

    /// <summary>
    /// Creates the quicknet chain from <see cref="DrandDefaults"/>.
    /// </summary>
    /// <returns>The quicknet chain.</returns>
    private static DrandChain CreateQuicknet()
    {
        var publicKeyBytes = Convert.FromHexString(DrandDefaults.PublicKey);
        var publicKey = G2Affine.FromCompressed(publicKeyBytes);
        var scheme = new UnchainedG1Scheme(publicKey);
        return new DrandChain(
            DrandDefaults.BeaconName,
            DrandDefaults.ChainHash,
            scheme,
            DrandDefaults.GenesisTime,
            DrandDefaults.Period
        );
    }

    /// <summary>
    /// Gets the name of the beacon that follows the chain, which names its pulses.
    /// </summary>
    public string BeaconName { get; } = beaconName;

    /// <summary>
    /// Gets the chain hash, in lowercase hex.
    /// </summary>
    public string Hash { get; } = hash;

    /// <summary>
    /// Gets the signature scheme, which holds the group public key every round is verified against.
    /// </summary>
    public DrandScheme Scheme { get; } = scheme;

    /// <summary>
    /// Gets the time of round 1, in Unix seconds.
    /// </summary>
    public long GenesisTime { get; } = genesisTime;

    /// <summary>
    /// Gets the seconds between rounds.
    /// </summary>
    public int Period { get; } = period;

    /// <summary>
    /// Gets the last round whose time <see cref="DateTimeOffset"/> can represent.
    /// </summary>
    public long MaxRound =>
        (DateTimeOffset.MaxValue.ToUnixTimeSeconds() - GenesisTime) / Period + 1;

    /// <summary>
    /// Gets the time a round is due: the genesis time plus the periods before it.
    /// </summary>
    /// <param name="round">The round, from 1 to <see cref="MaxRound"/>.</param>
    /// <returns>The round's time.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The round is not in 1 to <see cref="MaxRound"/>.</exception>
    public DateTimeOffset TimeOf(long round)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(round, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(round, MaxRound);

        return DateTimeOffset.FromUnixTimeSeconds(GenesisTime + (round - 1) * Period);
    }

    /// <summary>
    /// Gets the round due at a time: the last round whose time is at or before it,
    /// floor((time - genesis) / period) + 1, computed from the instant's ticks, whatever the time's offset.
    /// </summary>
    /// <param name="time">The time, at or after the genesis time.</param>
    /// <returns>The round due at <paramref name="time"/>, from 1 to <see cref="MaxRound"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="time"/> is before the genesis time.</exception>
    public long RoundAt(DateTimeOffset time)
    {
        var genesis = DateTimeOffset.FromUnixTimeSeconds(GenesisTime);
        ArgumentOutOfRangeException.ThrowIfLessThan(time, genesis);

        var elapsedTicks = time.UtcTicks - genesis.UtcTicks;
        return elapsedTicks / (Period * TimeSpan.TicksPerSecond) + 1;
    }
}

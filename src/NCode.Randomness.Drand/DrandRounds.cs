// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using NCode.Randomness.Drand.Rounds;

namespace NCode.Randomness.Drand;

/// <summary>
/// The schedule of the drand chains' rounds: round 1 is due at the chain's genesis time, and each later round a period
/// after the one before, <see cref="DrandDefaults.GenesisTime"/> and <see cref="DrandDefaults.Period"/> for the
/// quicknet chain, which the members without a chain hash take, and <see cref="DrandDefaultChain.GenesisTime"/> and
/// <see cref="DrandDefaultChain.Period"/> for drand's default chain. Fetch a round found by its time as any round by
/// number, such as with
/// <c>IVerifiableRandomFactory.CreateAsync("drand", DrandRounds.RoundAt(time), context, cancellationToken)</c>.
/// </summary>
/// <seealso href="/guides/run-a-public-draw/"/>
public static class DrandRounds
{
    /// <summary>
    /// Gets the quicknet round due at a time: the last round whose time is at or before it, computed from the
    /// instant, whatever the time's offset. A time in the future gives the round that will be due then, which the
    /// beacon reports as <see cref="BeaconError.PulseNotFound"/> until drand publishes it.
    /// </summary>
    /// <param name="time">The time, at or after the genesis time.</param>
    /// <returns>The round due at <paramref name="time"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="time"/> is before the genesis time, when no round was due.
    /// </exception>
    public static long RoundAt(DateTimeOffset time) => DrandChain.Quicknet.RoundAt(time);

    /// <summary>
    /// Gets the time a quicknet round is due, which is its pulse's <see cref="BeaconPulse.Timestamp"/>: the genesis
    /// time plus the period for each round before it.
    /// </summary>
    /// <param name="round">The round, from 1.</param>
    /// <returns>The time <paramref name="round"/> is due.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="round"/> is below 1, or past the last round whose time <see cref="DateTimeOffset"/> can hold.
    /// </exception>
    public static DateTimeOffset TimeOf(long round) => DrandChain.Quicknet.TimeOf(round);

    /// <summary>
    /// Gets the round of a pinned chain due at a time: the last round whose time is at or before it, computed from the
    /// instant, whatever the time's offset. A time in the future gives the round that will be due then, which the
    /// chain's beacon reports as <see cref="BeaconError.PulseNotFound"/> until drand publishes it.
    /// </summary>
    /// <param name="chainHash">
    /// The chain's hash, <see cref="DrandDefaults.ChainHash"/> or <see cref="DrandDefaultChain.ChainHash"/>, compared
    /// ignoring case.
    /// </param>
    /// <param name="time">The time, at or after the chain's genesis time.</param>
    /// <returns>The round due at <paramref name="time"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="chainHash"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The package pins no chain with that hash.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="time"/> is before the chain's genesis time, when no round was due.
    /// </exception>
    public static long RoundAt(string chainHash, DateTimeOffset time) =>
        DrandChain.FromHash(chainHash).RoundAt(time);

    /// <summary>
    /// Gets the time a round of a pinned chain is due, which is its pulse's <see cref="BeaconPulse.Timestamp"/>: the
    /// chain's genesis time plus its period for each round before it.
    /// </summary>
    /// <param name="chainHash">
    /// The chain's hash, <see cref="DrandDefaults.ChainHash"/> or <see cref="DrandDefaultChain.ChainHash"/>, compared
    /// ignoring case.
    /// </param>
    /// <param name="round">The round, from 1.</param>
    /// <returns>The time <paramref name="round"/> is due.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="chainHash"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The package pins no chain with that hash.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="round"/> is below 1, or past the last round whose time <see cref="DateTimeOffset"/> can hold.
    /// </exception>
    public static DateTimeOffset TimeOf(string chainHash, long round) =>
        DrandChain.FromHash(chainHash).TimeOf(round);
}

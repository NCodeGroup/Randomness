// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using NCode.Randomness.Drand.Rounds;

namespace NCode.Randomness.Drand;

/// <summary>
/// Verifies drand round documents that a caller supplies, without the network, by every check the drand beacon of
/// the pinned chain makes: the round's signature must be a point of the chain's signature group other than the
/// identity and verify against the chain's pinned group public key, and a <c>randomness</c> member, when present, must
/// be the SHA-256 of the signature. It pins the quicknet chain, or drand's default chain chosen by its hash. An
/// instance is immutable and thread-safe.
/// </summary>
/// <seealso href="/concepts/trust-anchors/"/>
public sealed class DrandRoundVerifier
{
    /// <summary>
    /// Returns a verified round as the pinned chain's beacon returns it: named for the chain's beacon.
    /// </summary>
    /// <param name="chain">The pinned chain the round was verified against.</param>
    /// <param name="round">The verified round.</param>
    /// <returns>The beacon pulse.</returns>
    internal static BeaconPulse ToBeaconPulse(DrandChain chain, DrandRound round)
    {
        var id = Convert.ToHexStringLower(round.Signature);
        return new BeaconPulse(
            chain.BeaconName,
            chain.Hash,
            round.Round,
            id,
            round.Timestamp,
            round.Randomness
        );
    }

    /// <summary>
    /// Initializes the verifier to pin the quicknet chain.
    /// </summary>
    public DrandRoundVerifier()
        : this(DrandChain.Quicknet) { }

    /// <summary>
    /// Initializes the verifier to pin the chain with a hash, such as the <see cref="BeaconPulse.Chain"/> of a
    /// published pulse: <see cref="DrandDefaults.ChainHash"/> for quicknet, or <see cref="DrandDefaultChain.ChainHash"/>
    /// for drand's default chain, compared ignoring case.
    /// </summary>
    /// <param name="chainHash">The hash of the chain to pin, in hex.</param>
    /// <exception cref="ArgumentNullException"><paramref name="chainHash"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The package pins no chain with that hash.</exception>
    public DrandRoundVerifier(string chainHash)
    {
        Chain = DrandChain.FromHash(chainHash);
    }

    /// <summary>
    /// Initializes the verifier to pin a chain, which lets tests pin a chain the package doesn't.
    /// </summary>
    /// <param name="chain">The pinned chain whose group public key verifies the round.</param>
    internal DrandRoundVerifier(DrandChain chain)
    {
        ArgumentNullException.ThrowIfNull(chain);
        Chain = chain;
    }

    private DrandChain Chain { get; }

    /// <summary>
    /// Verifies a round against the pinned chain and returns it as the chain's beacon returns it.
    /// </summary>
    /// <param name="round">The round document, as the drand API serves it, in UTF-8 JSON.</param>
    /// <returns>The verified pulse.</returns>
    /// <exception cref="BeaconException">The document is malformed or a check fails.</exception>
    public BeaconPulse Verify(ReadOnlySpan<byte> round)
    {
        try
        {
            var verified = DrandRound.Verify(round, Chain);
            return ToBeaconPulse(Chain, verified);
        }
        catch (Exception exception) when (exception is not BeaconException)
        {
            throw new BeaconException(
                BeaconError.InvalidPulse,
                Chain.BeaconName,
                $"The drand round fails verification: {exception.Message}",
                exception
            );
        }
    }
}

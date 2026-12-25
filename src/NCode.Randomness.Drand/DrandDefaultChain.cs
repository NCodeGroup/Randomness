// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Randomness.Drand;

/// <summary>
/// The published constants of drand's default chain, which the beacon <c>drand-default</c> follows: a chain whose
/// rounds are chained, each signing the one before it, with a round every 30 seconds since 2020-07-22.
/// </summary>
/// <seealso href="/guides/run-a-public-draw/"/>
public static class DrandDefaultChain
{
    /// <summary>
    /// The name the beacon of drand's default chain is registered under: <c>drand-default</c>.
    /// </summary>
    public const string BeaconName = "drand-default";

    /// <summary>
    /// The hash of the default chain, in lowercase hex: its identifier in the HTTP API.
    /// </summary>
    public const string ChainHash =
        "8990e7a9aaed2ffed73dbd7092123d6f289930540d7651336225dc172e51b2ce";

    /// <summary>
    /// The default chain's pinned group public key: a compressed G1 point in lowercase hex. Every round is verified
    /// against it, so no server or mirror can substitute another.
    /// </summary>
    public const string PublicKey =
        "868f005eb8e6e4ca0a47c8a77ceaa5309a47978a7c71bc5cce96366b5d7a569937c529eeda66c7293784a9402801af31";

    /// <summary>
    /// The time of round 1, in Unix seconds.
    /// </summary>
    public const long GenesisTime = 1595431050;

    /// <summary>
    /// The seconds between rounds.
    /// </summary>
    public const int Period = 30;
}

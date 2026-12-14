// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using NCode.Randomness.Drand.Http;
using NCode.Randomness.Drand.Rounds;

namespace NCode.Randomness.Drand;

/// <summary>
/// The beacon of drand's default chain, <c>drand-default</c>: the drand beacon over <see cref="DrandChain.Default"/>,
/// a type of its own so the container registers it beside the quicknet beacon.
/// </summary>
/// <param name="api">The client for the drand API, which both beacons share.</param>
internal sealed class DrandDefaultChainBeacon(DrandApi api) : DrandBeacon(api, DrandChain.Default);

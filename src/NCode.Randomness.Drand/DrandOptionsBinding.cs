// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Configuration;

namespace NCode.Randomness.Drand;

/// <summary>
/// Marks a configuration the drand registrations bound to <see cref="DrandBeaconOptions"/>, so registering both drand
/// beacons with one section binds it once.
/// </summary>
/// <param name="configuration">The bound configuration.</param>
internal sealed class DrandOptionsBinding(IConfiguration configuration)
{
    /// <summary>
    /// Gets the bound configuration.
    /// </summary>
    public IConfiguration Configuration { get; } = configuration;
}

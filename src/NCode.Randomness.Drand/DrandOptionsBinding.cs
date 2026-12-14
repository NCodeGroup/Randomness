// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Configuration;

namespace NCode.Randomness.Drand;

/// <summary>
/// Records the configurations the drand registrations bound to <see cref="DrandBeaconOptions"/>, so registering both
/// drand beacons with one section binds it once. One instance per service collection holds them all.
/// </summary>
internal sealed class DrandOptionsBinding
{
    /// <summary>
    /// Gets the paths of the bound sections, compared ignoring case as configuration keys are, so two
    /// <c>GetSection</c> calls for one path, which return two instances, name one section.
    /// </summary>
    public HashSet<string> SectionPaths { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets the bound configurations that are not sections, such as a configuration root, compared by reference.
    /// </summary>
    public HashSet<IConfiguration> Configurations { get; } =
        new(ReferenceEqualityComparer.Instance);
}

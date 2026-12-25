// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Randomness.Curby;

/// <summary>
/// Settings for the CURBy and CURBy-Q beacons, which share them, bound from the <c>RandomnessBeacons:Curby</c> configuration section, beside the <c>Randomness</c> section of the core options, whose strict binding refuses any key it does not know.
/// </summary>
/// <seealso href="/reference/configuration/"/>
public sealed class CurbyBeaconOptions
{
    /// <summary>
    /// The configuration section these options bind from by convention.
    /// </summary>
    public const string SectionName = "RandomnessBeacons:Curby";

    /// <summary>
    /// Gets or sets the base address of the Twine HTTP API, an absolute <c>https</c> URL ending in <c>/</c>, with no
    /// user info, query or fragment. The default is <see cref="CurbyDefaults.BaseAddress"/>. A mirror serves the same
    /// data: every document is verified against <see cref="ChainId"/>, so a mirror can withhold pulses but never forge
    /// one.
    /// </summary>
    public Uri BaseAddress { get; set; } = new(CurbyDefaults.BaseAddress);

    /// <summary>
    /// Gets or sets the content identifier of the chain to trust. The default is <see cref="CurbyDefaults.RngChainId"/>.
    /// </summary>
    public string ChainId { get; set; } = CurbyDefaults.RngChainId;

    /// <summary>
    /// Gets or sets the content identifier of the CURBy-Q chain to trust. The default is <see cref="CurbyDefaults.QuantumChainId"/>.
    /// </summary>
    public string QuantumChainId { get; set; } = CurbyDefaults.QuantumChainId;

    /// <summary>
    /// Gets or sets the content identifier of the Bell chain to trust, on which the Bell experiment answers each CURBy-Q request. The default is <see cref="CurbyDefaults.BellChainId"/>.
    /// </summary>
    public string BellChainId { get; set; } = CurbyDefaults.BellChainId;

    /// <summary>
    /// Gets or sets the largest response body read, in bytes. The default is 256 KiB; a pulse is about 4 KiB.
    /// </summary>
    public int MaxResponseBytes { get; set; } = 256 * 1024;

    /// <summary>
    /// Gets or sets how long a failed chain fetch is remembered: until it passes, a pulse on that chain fails at once,
    /// without another request. The default is 1 minute; it must be from 1 second to 1 day.
    /// </summary>
    public TimeSpan ChainRetryDelay { get; set; } = TimeSpan.FromMinutes(1);
}

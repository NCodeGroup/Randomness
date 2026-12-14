// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using NCode.Randomness;
using NCode.Randomness.Drand;

namespace Recorded;

/// <summary>
/// A drand beacon over the recorded quicknet round, so a draw sample runs the real round verification without the
/// network. It serves round 34271222, verified by <see cref="DrandRoundVerifier"/>.
/// </summary>
public sealed class RecordedDrandBeacon : IRandomnessBeacon
{
    private const long RecordedRound = 34271222;

    /// <inheritdoc/>
    public string Name => DrandDefaults.BeaconName;

    /// <inheritdoc/>
    public ValueTask<BeaconPulse> GetLatestPulseAsync(CancellationToken cancellationToken) =>
        GetPulseAsync(RecordedRound, cancellationToken);

    /// <inheritdoc/>
    public ValueTask<BeaconPulse> GetPulseAsync(long round, CancellationToken cancellationToken)
    {
        if (round == RecordedRound)
        {
            var document = RecordedDocuments.Drand($"public-{round}.json");
            var pulse = new DrandRoundVerifier().Verify(document);
            return ValueTask.FromResult(pulse);
        }

        var error = new BeaconException(
            BeaconError.PulseNotFound,
            Name,
            $"Round {round} is not recorded."
        );
        return ValueTask.FromException<BeaconPulse>(error);
    }
}

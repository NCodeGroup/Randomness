// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using NCode.Randomness.Drand.Http;
using NCode.Randomness.Drand.Rounds;

namespace NCode.Randomness.Drand;

/// <summary>
/// A drand beacon: rounds of a pinned chain, each checked before any byte is used, named for the chain's beacon. The
/// round's BLS12-381 signature must verify against the chain's pinned group public key. The randomness is the SHA-256
/// hash of the signature. The beacon asks drand's relays one at a time, in order, and returns the first round that
/// verifies. Registered as it is, it follows quicknet; <see cref="DrandDefaultChainBeacon"/> follows the default chain.
/// </summary>
/// <param name="api">The client for the drand API.</param>
/// <param name="chain">The pinned chain whose group public key verifies every round.</param>
internal class DrandBeacon(DrandApi api, DrandChain chain) : IRandomnessBeacon
{
    /// <inheritdoc/>
    public string Name => Chain.BeaconName;

    /// <summary>
    /// Gets the client that fetches rounds from the drand API.
    /// </summary>
    private DrandApi Api { get; } = api;

    /// <summary>
    /// Gets the pinned chain: its hash, period, genesis time and group public key.
    /// </summary>
    private DrandChain Chain { get; } = chain;

    /// <inheritdoc/>
    public ValueTask<BeaconPulse> GetLatestPulseAsync(CancellationToken cancellationToken) =>
        FetchAsync("latest", null, cancellationToken);

    /// <inheritdoc/>
    public ValueTask<BeaconPulse> GetPulseAsync(long round, CancellationToken cancellationToken)
    {
        if (round < 1)
        {
            var exception = new BeaconException(
                BeaconError.PulseNotFound,
                Name,
                $"Round {round} of drand does not exist; rounds start at 1."
            );
            return ValueTask.FromException<BeaconPulse>(exception);
        }

        var selector = round.ToString(CultureInfo.InvariantCulture);
        return FetchAsync(selector, round, cancellationToken);
    }

    /// <summary>
    /// Fetches a round of the pinned chain from each relay in turn, in the order <see cref="DrandApi.Relays"/> lists
    /// them, and returns the first that verifies, mapped to a pulse. Any answer short of a verified round of the round
    /// asked moves to the next relay; only the caller's cancellation, or a disposed client, stops the walk.
    /// </summary>
    /// <param name="selector">The round selector of the path: <c>latest</c> or a round number.</param>
    /// <param name="round">The round the caller asked for, or <see langword="null"/> for the latest.</param>
    /// <param name="cancellationToken">The token that cancels the requests.</param>
    /// <returns>The verified pulse.</returns>
    /// <exception cref="BeaconException">
    /// No relay served a verified round: a relay served data that fails verification, no relay has published the round
    /// asked for, or no relay is available.
    /// </exception>
    private async ValueTask<BeaconPulse> FetchAsync(
        string selector,
        long? round,
        CancellationToken cancellationToken
    )
    {
        var path = $"{Chain.Hash}/public/{selector}";
        List<BeaconException>? failures = null;
        foreach (var relay in Api.Relays)
        {
            try
            {
                var document = await Api.GetAsync(relay, path, cancellationToken)
                    .ConfigureAwait(false);
                if (document is null)
                {
                    var notServed = NotServed(relay, round);
                    failures ??= new List<BeaconException>(Api.Relays.Length);
                    failures.Add(notServed);
                    continue;
                }

                var verified = DrandRound.Verify(document.Value, Chain);
                if (round is { } expected && verified.Round != expected)
                {
                    throw new DrandFormatException(
                        $"drand answered round {expected} with round {verified.Round}."
                    );
                }

                return DrandRoundVerifier.ToBeaconPulse(Chain, verified);
            }
            catch (Exception exception)
                when (DrandErrors.ToBeaconException(exception, Name, cancellationToken)
                        is { } translated
                )
            {
                var message = $"{relay}: {translated.Message}";
                failures ??= new List<BeaconException>(Api.Relays.Length);
                var failure = new BeaconException(translated.Error, Name, message, exception);
                failures.Add(failure);
            }
        }

        throw NoRelayServed(round, failures ?? (IReadOnlyList<BeaconException>)[]);
    }

    /// <summary>
    /// Describes a relay that answered 404 or 425: it has not published the round asked for.
    /// </summary>
    /// <param name="relay">The relay that did not serve the round.</param>
    /// <param name="round">The round the caller asked for, or <see langword="null"/> for the latest.</param>
    /// <returns>The failure of that relay, which starts with its address.</returns>
    private BeaconException NotServed(Uri relay, long? round) =>
        round is null
            ? new BeaconException(
                BeaconError.Unavailable,
                Name,
                $"{relay}: drand has no latest round."
            )
            : new BeaconException(
                BeaconError.PulseNotFound,
                Name,
                $"{relay}: drand has not published round {round}."
            );

    /// <summary>
    /// Builds the exception for a walk that no relay ended: <c>InvalidPulse</c> when a relay served data that fails
    /// verification, else <c>PulseNotFound</c> when every relay lacks the round asked for, else <c>Unavailable</c>.
    /// </summary>
    /// <param name="round">The round the caller asked for, or <see langword="null"/> for the latest.</param>
    /// <param name="failures">The failure of each relay, in order.</param>
    /// <returns>The exception, whose inner exception is an <see cref="AggregateException"/> of the failures.</returns>
    private BeaconException NoRelayServed(long? round, IReadOnlyList<BeaconException> failures)
    {
        var relays = new AggregateException(failures);

        var invalid = failures.FirstOrDefault(static failure =>
            failure.Error == BeaconError.InvalidPulse
        );
        if (invalid is not null)
        {
            return new BeaconException(
                BeaconError.InvalidPulse,
                Name,
                $"A drand relay served data that fails verification: {invalid.Message}",
                relays
            );
        }

        if (
            round is not null
            && failures.All(static failure => failure.Error == BeaconError.PulseNotFound)
        )
        {
            return new BeaconException(
                BeaconError.PulseNotFound,
                Name,
                $"drand has not published round {round} on any relay.",
                relays
            );
        }

        var messages = failures.Select(static failure => failure.Message);
        var detail = string.Join(" ", messages);
        return new BeaconException(
            BeaconError.Unavailable,
            Name,
            $"No drand relay served a round: {detail}",
            relays
        );
    }
}

// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.DependencyInjection;
using NCode.Randomness;
using NCode.Randomness.Drand;
using Recorded;

namespace SiteSamples.Guides;

// `dotnet mdsnippets` and the site copy each sample between begin-snippet and end-snippet (ADR-1016).
public sealed class RunAPublicDrawSamples
{
    [Fact]
    public async Task SiteRunAPublicDrawPublishSample_Runs()
    {
        var services = new ServiceCollection();
        services.AddRandomness().AddBeacon<RecordedCurbyBeacon>();
        await using var provider = services.BuildServiceProvider();
        var draws = provider.GetRequiredService<IVerifiableRandomFactory>();
        using var draw = await draws.CreateAsync(
            "curby",
            round: 1620423,
            context: "example-raffle-2026-11-25",
            CancellationToken.None
        );

        // begin-snippet: SiteRunAPublicDrawPublish
        // The record to publish with the result: the beacon,
        // the round, the pulse's ID, the context and the algorithm's
        // name, which is all anyone needs to recompute it.
        var record = string.Join(
            ", ",
            $"{draw.Pulse.Beacon} round {draw.Pulse.Round}",
            $"pulse {draw.Pulse.Id}",
            $"context {draw.Context}",
            $"algorithm {VerifiableRandom.Algorithm}"
        );
        // end-snippet

        Assert.StartsWith("curby round 1620423, pulse bafyriqbtxzd22", record);
        Assert.EndsWith(
            $"context example-raffle-2026-11-25, algorithm {VerifiableRandom.Algorithm}",
            record
        );
    }

    [Fact]
    public void SiteRunAPublicDrawFromPulseSample_Runs()
    {
        var pulse = RecordedDocuments.CurbyPulse(1620423);

        // begin-snippet: SiteRunAPublicDrawFromPulse
        var context = "example-raffle-2026-11-25";
        using var draw = VerifiableRandom.Create(pulse, context);
        var bytes = draw.GetBytes(32);
        var first = Convert.ToHexStringLower(bytes);
        // first is e43e360c…986e, the bytes that docs/draws.md's
        // reference implementation prints.
        // end-snippet

        Assert.Equal(
            "e43e360c9e2b9cd6a094e04a64e65922a3581ba6864da1cb1490244522f9986e",
            first
        );
    }

    [Fact]
    public async Task SiteRunAPublicDrawDrandRoundSample_Runs()
    {
        var services = new ServiceCollection();
        services.AddRandomness().AddBeacon<RecordedDrandBeacon>();
        await using var provider = services.BuildServiceProvider();
        var draws = provider.GetRequiredService<IVerifiableRandomFactory>();
        var cancellationToken = CancellationToken.None;

        // begin-snippet: SiteRunAPublicDrawDrandRound
        // The drand round due at the committed time is the last
        // round due at or before it: here 34271222, due at 14:30:30.
        var time = new DateTimeOffset(2026, 11, 25, 14, 30, 31, TimeSpan.Zero);
        var round = DrandRounds.RoundAt(time);
        var due = DrandRounds.TimeOf(round);
        using var draw = await draws.CreateAsync(
            "drand",
            round,
            context: "example-raffle-2026-11-25",
            cancellationToken
        );
        // end-snippet

        Assert.Equal(34271222, round);
        var expectedDue = new DateTimeOffset(2026, 11, 25, 14, 30, 30, TimeSpan.Zero);
        Assert.Equal(expectedDue, due);
        Assert.Equal(round, draw.Pulse.Round);
        Assert.Equal(due, draw.Pulse.Timestamp);
    }
}

// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;
using NCode.Randomness.Drand.Http;
using NCode.Randomness.Drand.Tests.Fixtures;
using NCode.Randomness.Drand.Tests.TestDrand;

namespace NCode.Randomness.Drand.Tests;

public sealed class DrandDefaultChainBeaconTests : IDisposable
{
    private const string ChainPath = $"/{DrandDefaultChain.ChainHash}/public/";

    private StubDrandServer Server { get; } = new();

    // One relay, so a test of how the beacon treats an answer sees that answer alone.
    private DrandBeaconOptions Options { get; } = new() { Mirrors = [] };

    public void Dispose() => Server.Dispose();

    private static string MemberOf(long round, string name)
    {
        var json = DrandFixtures.DefaultRound(round);
        var document = JsonElement.Parse(json);
        return document.GetProperty(name).GetString() ?? string.Empty;
    }

    private DrandDefaultChainBeacon Create()
    {
        var options = Microsoft.Extensions.Options.Options.Create(Options);
        var api = new DrandApi(Server, options);
        return new DrandDefaultChainBeacon(api);
    }

    #region Name Property Tests

    [Fact]
    public void Name_Always_IsTheDefaultChainsBeaconName()
    {
        var beacon = Create();

        Assert.Equal(DrandDefaultChain.BeaconName, beacon.Name);
    }

    #endregion

    #region GetLatestPulseAsync Tests

    [Fact]
    public async Task GetLatestPulseAsync_WithDrandData_ReturnsTheVerifiedPulse()
    {
        var json = DrandFixtures.DefaultRound(DrandFixtures.DefaultLatestRound);
        Server.Serve(ChainPath + "latest", json);
        var beacon = Create();

        var pulse = await beacon.GetLatestPulseAsync(CancellationToken.None);

        var signature = MemberOf(DrandFixtures.DefaultLatestRound, "signature");
        var randomness = Convert.ToHexStringLower(pulse.Randomness);
        Assert.Equal(DrandDefaultChain.BeaconName, pulse.Beacon);
        Assert.Equal(DrandDefaultChain.ChainHash, pulse.Chain);
        Assert.Equal(DrandFixtures.DefaultLatestRound, pulse.Round);
        Assert.Equal(signature, pulse.Id);
        Assert.Equal(DrandFixtures.DefaultLatestTimestamp, pulse.Timestamp);
        Assert.Equal(DrandFixtures.DefaultLatestRandomness, randomness);
        Assert.Equal([ChainPath + "latest"], Server.Requests);
    }

    #endregion

    #region GetPulseAsync Tests

    [Fact]
    public async Task GetPulseAsync_WithRoundOne_ReturnsItsPulse()
    {
        var json = DrandFixtures.DefaultRound(1);
        Server.Serve(ChainPath + "1", json);
        var beacon = Create();

        var pulse = await beacon.GetPulseAsync(1, CancellationToken.None);

        var randomness = Convert.ToHexStringLower(pulse.Randomness);
        Assert.Equal(1, pulse.Round);
        Assert.Equal(DrandFixtures.DefaultFirstRandomness, randomness);
    }

    [Fact]
    public async Task GetPulseAsync_WithWrongPreviousSignature_IsInvalid()
    {
        var previous = MemberOf(2, "previous_signature");
        var wrong = MemberOf(DrandFixtures.DefaultLatestRound, "previous_signature");
        var json = DrandFixtures.DefaultRound(2).Replace(previous, wrong, StringComparison.Ordinal);
        Server.Serve(ChainPath + "2", json);
        var beacon = Create();

        var exception = await BeaconAssert.AssertBeaconErrorAsync(
            cancellationToken => beacon.GetPulseAsync(2, cancellationToken),
            DrandDefaultChain.BeaconName,
            BeaconError.InvalidPulse,
            CancellationToken.None
        );

        Assert.Contains("does not verify", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetPulseAsync_WithSignatureOffG2_IsInvalid()
    {
        var signature = MemberOf(2, "signature");
        var offG2 = "80" + new string('0', 190);
        var json = DrandFixtures
            .DefaultRound(2)
            .Replace(signature, offG2, StringComparison.Ordinal);
        Server.Serve(ChainPath + "2", json);
        var beacon = Create();

        var exception = await BeaconAssert.AssertBeaconErrorAsync(
            cancellationToken => beacon.GetPulseAsync(2, cancellationToken),
            DrandDefaultChain.BeaconName,
            BeaconError.InvalidPulse,
            CancellationToken.None
        );

        Assert.Contains("not a point of G2", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetPulseAsync_WithAnotherChainsSignature_IsInvalid()
    {
        var previousHex = MemberOf(2, "previous_signature");
        var previous = Convert.FromHexString(previousHex);
        var json = DrandTestChain.ChainedJson(2, previous);
        Server.Serve(ChainPath + "2", json);
        var beacon = Create();

        var exception = await BeaconAssert.AssertBeaconErrorAsync(
            cancellationToken => beacon.GetPulseAsync(2, cancellationToken),
            DrandDefaultChain.BeaconName,
            BeaconError.InvalidPulse,
            CancellationToken.None
        );

        Assert.Contains("does not verify", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetPulseAsync_WithQuicknetRound_IsInvalid()
    {
        var json = DrandFixtures.Round(DrandFixtures.LatestRound);
        Server.Serve(ChainPath + "2", json);
        var beacon = Create();

        var exception = await BeaconAssert.AssertBeaconErrorAsync(
            cancellationToken => beacon.GetPulseAsync(2, cancellationToken),
            DrandDefaultChain.BeaconName,
            BeaconError.InvalidPulse,
            CancellationToken.None
        );

        Assert.Contains("96 bytes of hexadecimal", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetPulseAsync_WhenTheRoundIsNotPublished_IsNotFound()
    {
        var beacon = Create();

        await BeaconAssert.AssertBeaconErrorAsync(
            cancellationToken => beacon.GetPulseAsync(99999999, cancellationToken),
            DrandDefaultChain.BeaconName,
            BeaconError.PulseNotFound,
            CancellationToken.None
        );

        Assert.Equal([ChainPath + "99999999"], Server.Requests);
    }

    #endregion
}

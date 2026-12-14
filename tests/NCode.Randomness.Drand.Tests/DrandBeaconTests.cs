// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Text.Json;
using NCode.Randomness.Drand.Http;
using NCode.Randomness.Drand.Rounds;
using NCode.Randomness.Drand.Tests.Fixtures;
using NCode.Randomness.Drand.Tests.TestDrand;
using Polly.CircuitBreaker;

namespace NCode.Randomness.Drand.Tests;

public sealed class DrandBeaconTests : IDisposable
{
    // HttpStatusCode has no member for 425 Too Early.
    private const HttpStatusCode TooEarly = (HttpStatusCode)425;

    private const string FirstRelay = "https://relay-1.example/";

    private const string SecondRelay = "https://relay-2.example/";

    private static string QuicknetPath { get; } = $"/{DrandDefaults.ChainHash}/public/";

    private StubDrandServer Server { get; } = new();

    // One relay, so a test of how the beacon treats an answer sees that answer alone.
    private DrandBeaconOptions Options { get; } = new() { Mirrors = [] };

    public void Dispose() => Server.Dispose();

    #region GetLatestPulseAsync Tests

    [Fact]
    public async Task GetLatestPulseAsync_WithDrandData_ReturnsTheVerifiedPulse()
    {
        var json = DrandFixtures.Round(DrandFixtures.LatestRound);
        Server.Serve(QuicknetPath + "latest", json);
        var beacon = Create();

        var pulse = await beacon.GetLatestPulseAsync(CancellationToken.None);

        var document = JsonElement.Parse(json);
        var signature = document.GetProperty("signature").GetString();
        var randomness = Convert.ToHexStringLower(pulse.Randomness);
        Assert.Equal(DrandDefaults.BeaconName, pulse.Beacon);
        Assert.Equal(DrandDefaults.ChainHash, pulse.Chain);
        Assert.Equal(DrandFixtures.LatestRound, pulse.Round);
        Assert.Equal(signature, pulse.Id);
        Assert.Equal(DrandFixtures.LatestTimestamp, pulse.Timestamp);
        Assert.Equal(DrandFixtures.LatestRandomness, randomness);
        Assert.Equal([QuicknetPath + "latest"], Server.Requests);
    }

    [Fact]
    public async Task GetLatestPulseAsync_WithRoundOfTheTestChain_ReturnsIt()
    {
        var path = $"/{DrandTestChain.Chain.Hash}/public/";
        var json = DrandTestChain.Json(5);
        Server.Serve(path + "latest", json);
        var beacon = Create(DrandTestChain.Chain);

        var pulse = await beacon.GetLatestPulseAsync(CancellationToken.None);

        var timestamp = DrandTestChain.Chain.TimeOf(5);
        Assert.Equal(5, pulse.Round);
        Assert.Equal(DrandTestChain.Chain.Hash, pulse.Chain);
        Assert.Equal(timestamp, pulse.Timestamp);
    }

    [Fact]
    public async Task GetLatestPulseAsync_WhenTheSignatureIsNotTheChains_IsInvalid()
    {
        var json = DrandTestChain.Json(5);
        Server.Serve(QuicknetPath + "latest", json);
        var beacon = Create();

        var exception = await BeaconAssert.AssertBeaconErrorAsync(
            beacon.GetLatestPulseAsync,
            DrandDefaults.BeaconName,
            BeaconError.InvalidPulse,
            CancellationToken.None
        );

        Assert.Contains("does not verify", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetLatestPulseAsync_WhenThereIsNoLatestRound_IsUnavailable()
    {
        var beacon = Create();

        await BeaconAssert.AssertBeaconErrorAsync(
            beacon.GetLatestPulseAsync,
            DrandDefaults.BeaconName,
            BeaconError.Unavailable,
            CancellationToken.None
        );
    }

    [Fact]
    public async Task GetLatestPulseAsync_WhenTheServerFails_IsUnavailable()
    {
        Server.Answer(QuicknetPath + "latest", HttpStatusCode.ServiceUnavailable);
        var beacon = Create();

        var exception = await BeaconAssert.AssertBeaconErrorAsync(
            beacon.GetLatestPulseAsync,
            DrandDefaults.BeaconName,
            BeaconError.Unavailable,
            CancellationToken.None
        );

        var relays = Assert.IsType<AggregateException>(exception.InnerException);
        var failure = Assert.IsType<BeaconException>(Assert.Single(relays.InnerExceptions));
        Assert.IsType<HttpRequestException>(failure.InnerException);
    }

    [Fact]
    public async Task GetLatestPulseAsync_WhenTheConnectionFails_IsUnavailable()
    {
        Server.Fail(QuicknetPath + "latest", new HttpRequestException("connection refused"));
        var beacon = Create();

        await BeaconAssert.AssertBeaconErrorAsync(
            beacon.GetLatestPulseAsync,
            DrandDefaults.BeaconName,
            BeaconError.Unavailable,
            CancellationToken.None
        );
    }

    [Fact]
    public async Task GetLatestPulseAsync_WhenTheRequestTimesOut_IsUnavailable()
    {
        Server.Fail(QuicknetPath + "latest", new TaskCanceledException("timeout"));
        var beacon = Create();

        await BeaconAssert.AssertBeaconErrorAsync(
            beacon.GetLatestPulseAsync,
            DrandDefaults.BeaconName,
            BeaconError.Unavailable,
            CancellationToken.None
        );
    }

    [Fact]
    public async Task GetLatestPulseAsync_WhenTheCircuitIsOpen_IsUnavailable()
    {
        Server.Fail(QuicknetPath + "latest", new BrokenCircuitException("open"));
        var beacon = Create();

        await BeaconAssert.AssertBeaconErrorAsync(
            beacon.GetLatestPulseAsync,
            DrandDefaults.BeaconName,
            BeaconError.Unavailable,
            CancellationToken.None
        );
    }

    [Fact]
    public async Task GetLatestPulseAsync_WhenTheCallerCancels_PropagatesTheCancellation()
    {
        var json = DrandFixtures.Round(DrandFixtures.LatestRound);
        Server.Serve(QuicknetPath + "latest", json);
        var beacon = Create();
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await beacon.GetLatestPulseAsync(cancellation.Token)
        );
    }

    [Fact]
    public async Task GetLatestPulseAsync_WhenTheAnswerIsNotJson_IsInvalid()
    {
        var json = DrandFixtures.Round(DrandFixtures.LatestRound);
        Server.Serve(QuicknetPath + "latest", json, "text/html");
        var beacon = Create();

        var exception = await BeaconAssert.AssertBeaconErrorAsync(
            beacon.GetLatestPulseAsync,
            DrandDefaults.BeaconName,
            BeaconError.InvalidPulse,
            CancellationToken.None
        );

        Assert.Contains("text/html", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetLatestPulseAsync_WhenTheAnswerIsTooLarge_IsInvalid()
    {
        Options.MaxResponseBytes = 100;
        var json = DrandFixtures.Round(DrandFixtures.LatestRound);
        Server.Serve(QuicknetPath + "latest", json);
        var beacon = Create();

        var exception = await BeaconAssert.AssertBeaconErrorAsync(
            beacon.GetLatestPulseAsync,
            DrandDefaults.BeaconName,
            BeaconError.InvalidPulse,
            CancellationToken.None
        );

        Assert.Contains("100 bytes", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetLatestPulseAsync_WhenTheServerThrowsUnexpectedly_IsInvalid()
    {
        var boom = new InvalidOperationException("boom");
        Server.Fail(QuicknetPath + "latest", boom);
        var beacon = Create();

        var exception = await BeaconAssert.AssertBeaconErrorAsync(
            beacon.GetLatestPulseAsync,
            DrandDefaults.BeaconName,
            BeaconError.InvalidPulse,
            CancellationToken.None
        );

        Assert.Contains("cannot be read", exception.Message, StringComparison.Ordinal);
        var relays = Assert.IsType<AggregateException>(exception.InnerException);
        var failure = Assert.IsType<BeaconException>(Assert.Single(relays.InnerExceptions));
        Assert.Same(boom, failure.InnerException);
    }

    [Fact]
    public async Task GetLatestPulseAsync_WhenTheBodyIsCorrupt_IsUnavailable()
    {
        var corrupt = new InvalidDataException("corrupt");
        Server.Fail(QuicknetPath + "latest", corrupt);
        var beacon = Create();

        var exception = await BeaconAssert.AssertBeaconErrorAsync(
            beacon.GetLatestPulseAsync,
            DrandDefaults.BeaconName,
            BeaconError.Unavailable,
            CancellationToken.None
        );

        var relays = Assert.IsType<AggregateException>(exception.InnerException);
        var failure = Assert.IsType<BeaconException>(Assert.Single(relays.InnerExceptions));
        Assert.Same(corrupt, failure.InnerException);
    }

    [Fact]
    public async Task GetLatestPulseAsync_WhenTheClientIsDisposed_PropagatesIt()
    {
        var disposed = new ObjectDisposedException("client");
        Server.Fail(QuicknetPath + "latest", disposed);
        var beacon = Create();

        var exception = await Assert.ThrowsAsync<ObjectDisposedException>(async () =>
            await beacon.GetLatestPulseAsync(CancellationToken.None)
        );

        Assert.Same(disposed, exception);
    }

    [Fact]
    public async Task GetLatestPulseAsync_WhenTheFirstRelayIsDown_ReturnsTheSecondRelaysVerifiedRound()
    {
        UseTwoRelays();
        var json = DrandFixtures.Round(DrandFixtures.LatestRound);
        Server.Fail(AddressOf(FirstRelay, "latest"), new HttpRequestException("refused"));
        Server.Serve(AddressOf(SecondRelay, "latest"), json);
        var beacon = Create();

        var pulse = await beacon.GetLatestPulseAsync(CancellationToken.None);

        var randomness = Convert.ToHexStringLower(pulse.Randomness);
        string[] expected = [AddressOf(FirstRelay, "latest"), AddressOf(SecondRelay, "latest")];
        Assert.Equal(DrandFixtures.LatestRound, pulse.Round);
        Assert.Equal(DrandFixtures.LatestRandomness, randomness);
        Assert.Equal(expected, Server.Addresses);
    }

    [Fact]
    public async Task GetLatestPulseAsync_WhenTheFirstRelayServesAForgedRound_ReturnsTheSecondRelaysVerifiedRound()
    {
        UseTwoRelays();
        var json = DrandFixtures.Round(DrandFixtures.LatestRound);
        Server.Serve(AddressOf(FirstRelay, "latest"), DrandTestChain.Json(5));
        Server.Serve(AddressOf(SecondRelay, "latest"), json);
        var beacon = Create();

        var pulse = await beacon.GetLatestPulseAsync(CancellationToken.None);

        var randomness = Convert.ToHexStringLower(pulse.Randomness);
        Assert.Equal(DrandFixtures.LatestRound, pulse.Round);
        Assert.Equal(DrandFixtures.LatestRandomness, randomness);
    }

    [Fact]
    public async Task GetLatestPulseAsync_WhenTheOnlyRoundServedIsForged_IsInvalidNamingItsRelay()
    {
        UseTwoRelays();
        Server.Answer(AddressOf(FirstRelay, "latest"), HttpStatusCode.ServiceUnavailable);
        Server.Serve(AddressOf(SecondRelay, "latest"), DrandTestChain.Json(5));
        var beacon = Create();

        var exception = await BeaconAssert.AssertBeaconErrorAsync(
            beacon.GetLatestPulseAsync,
            DrandDefaults.BeaconName,
            BeaconError.InvalidPulse,
            CancellationToken.None
        );

        var relays = Assert.IsType<AggregateException>(exception.InnerException);
        var errors = relays.InnerExceptions.Select(static failure =>
            Assert.IsType<BeaconException>(failure).Error
        );
        Assert.Contains(SecondRelay, exception.Message, StringComparison.Ordinal);
        Assert.Contains("does not verify", exception.Message, StringComparison.Ordinal);
        Assert.Equal([BeaconError.Unavailable, BeaconError.InvalidPulse], errors);
    }

    [Fact]
    public async Task GetLatestPulseAsync_WhenEveryRelayIsDown_IsUnavailable()
    {
        UseTwoRelays();
        Server.Answer(AddressOf(FirstRelay, "latest"), HttpStatusCode.ServiceUnavailable);
        Server.Fail(AddressOf(SecondRelay, "latest"), new TaskCanceledException("timeout"));
        var beacon = Create();

        var exception = await BeaconAssert.AssertBeaconErrorAsync(
            beacon.GetLatestPulseAsync,
            DrandDefaults.BeaconName,
            BeaconError.Unavailable,
            CancellationToken.None
        );

        var relays = Assert.IsType<AggregateException>(exception.InnerException);
        Assert.Equal(2, relays.InnerExceptions.Count);
    }

    [Fact]
    public async Task GetLatestPulseAsync_WithDefaultRelays_AsksEachOfDrandsRelaysInOrder()
    {
        Options.Mirrors = null;
        var beacon = Create();

        await BeaconAssert.AssertBeaconErrorAsync(
            beacon.GetLatestPulseAsync,
            DrandDefaults.BeaconName,
            BeaconError.Unavailable,
            CancellationToken.None
        );

        string[] expected =
        [
            AddressOf("https://api.drand.sh/", "latest"),
            AddressOf("https://api2.drand.sh/", "latest"),
            AddressOf("https://api3.drand.sh/", "latest"),
            AddressOf("https://drand.cloudflare.com/", "latest"),
        ];
        Assert.Equal(expected, Server.Addresses);
    }

    [Fact]
    public async Task GetLatestPulseAsync_WhenTheCallerCancelsDuringARelay_AsksNoOtherRelay()
    {
        UseTwoRelays();
        using var cancellation = new CancellationTokenSource();
        Server.Respond(AddressOf(FirstRelay, "latest"), () =>
        {
            cancellation.Cancel();
            throw new OperationCanceledException(cancellation.Token);
        });
        Server.Serve(
            AddressOf(SecondRelay, "latest"),
            DrandFixtures.Round(DrandFixtures.LatestRound)
        );
        var beacon = Create();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await beacon.GetLatestPulseAsync(cancellation.Token)
        );

        Assert.Equal([AddressOf(FirstRelay, "latest")], Server.Addresses);
    }

    #endregion

    #region GetPulseAsync Tests

    [Fact]
    public async Task GetPulseAsync_WithPublishedRound_ReturnsIt()
    {
        var json = DrandFixtures.Round(1000);
        Server.Serve(QuicknetPath + "1000", json);
        var beacon = Create();

        var pulse = await beacon.GetPulseAsync(1000, CancellationToken.None);

        var randomness = Convert.ToHexStringLower(pulse.Randomness);
        var timestamp = DrandChain.Quicknet.TimeOf(1000);
        Assert.Equal(1000, pulse.Round);
        Assert.Equal(DrandFixtures.FirstRandomness, randomness);
        Assert.Equal(timestamp, pulse.Timestamp);
        Assert.Equal([QuicknetPath + "1000"], Server.Requests);
    }

    [Fact]
    public async Task GetPulseAsync_WhenServerAnswersAnotherRound_IsInvalid()
    {
        var json = DrandFixtures.Round(DrandFixtures.LatestRound);
        Server.Serve(QuicknetPath + "1000", json);
        var beacon = Create();

        var exception = await BeaconAssert.AssertBeaconErrorAsync(
            token => beacon.GetPulseAsync(1000, token),
            DrandDefaults.BeaconName,
            BeaconError.InvalidPulse,
            CancellationToken.None
        );

        Assert.Contains("round 34271222", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetPulseAsync_WhenTheSignatureIsOfAnotherRound_IsInvalid()
    {
        var fixture = DrandFixtures.Round(1000);
        var forged = fixture.Replace("\"round\":1000", "\"round\":1001", StringComparison.Ordinal);
        Server.Serve(QuicknetPath + "1001", forged);
        var beacon = Create();

        var exception = await BeaconAssert.AssertBeaconErrorAsync(
            token => beacon.GetPulseAsync(1001, token),
            DrandDefaults.BeaconName,
            BeaconError.InvalidPulse,
            CancellationToken.None
        );

        Assert.Contains("does not verify", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(TooEarly)]
    public async Task GetPulseAsync_WithUnpublishedRound_IsNotFound(HttpStatusCode status)
    {
        Server.Answer(QuicknetPath + "99999999", status);
        var beacon = Create();

        var exception = await BeaconAssert.AssertBeaconErrorAsync(
            token => beacon.GetPulseAsync(99_999_999, token),
            DrandDefaults.BeaconName,
            BeaconError.PulseNotFound,
            CancellationToken.None
        );

        Assert.Contains("has not published round", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    public async Task GetPulseAsync_WithRoundBelowOne_IsNotFound(long round)
    {
        var beacon = Create();

        var exception = await BeaconAssert.AssertBeaconErrorAsync(
            token => beacon.GetPulseAsync(round, token),
            DrandDefaults.BeaconName,
            BeaconError.PulseNotFound,
            CancellationToken.None
        );

        Assert.Contains("start at 1", exception.Message, StringComparison.Ordinal);
        Assert.Empty(Server.Requests);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(TooEarly)]
    public async Task GetPulseAsync_WhenTheFirstRelayHasNotPublishedTheRound_ReturnsTheSecondRelaysVerifiedRound(
        HttpStatusCode status
    )
    {
        UseTwoRelays();
        Server.Answer(AddressOf(FirstRelay, "1000"), status);
        Server.Serve(AddressOf(SecondRelay, "1000"), DrandFixtures.Round(1000));
        var beacon = Create();

        var pulse = await beacon.GetPulseAsync(1000, CancellationToken.None);

        var randomness = Convert.ToHexStringLower(pulse.Randomness);
        string[] expected = [AddressOf(FirstRelay, "1000"), AddressOf(SecondRelay, "1000")];
        Assert.Equal(1000, pulse.Round);
        Assert.Equal(DrandFixtures.FirstRandomness, randomness);
        Assert.Equal(expected, Server.Addresses);
    }

    [Fact]
    public async Task GetPulseAsync_WhenTheFirstRelayAnswersAnotherRound_ReturnsTheSecondRelaysVerifiedRound()
    {
        UseTwoRelays();
        var other = DrandFixtures.Round(DrandFixtures.LatestRound);
        Server.Serve(AddressOf(FirstRelay, "1000"), other);
        Server.Serve(AddressOf(SecondRelay, "1000"), DrandFixtures.Round(1000));
        var beacon = Create();

        var pulse = await beacon.GetPulseAsync(1000, CancellationToken.None);

        var randomness = Convert.ToHexStringLower(pulse.Randomness);
        Assert.Equal(1000, pulse.Round);
        Assert.Equal(DrandFixtures.FirstRandomness, randomness);
    }

    [Fact]
    public async Task GetPulseAsync_WhenNoRelayHasPublishedTheRound_IsNotFound()
    {
        UseTwoRelays();
        Server.Answer(AddressOf(FirstRelay, "99999999"), TooEarly);
        Server.Answer(AddressOf(SecondRelay, "99999999"), HttpStatusCode.NotFound);
        var beacon = Create();

        var exception = await BeaconAssert.AssertBeaconErrorAsync(
            token => beacon.GetPulseAsync(99_999_999, token),
            DrandDefaults.BeaconName,
            BeaconError.PulseNotFound,
            CancellationToken.None
        );

        var relays = Assert.IsType<AggregateException>(exception.InnerException);
        Assert.Equal(2, relays.InnerExceptions.Count);
    }

    [Fact]
    public async Task GetPulseAsync_WhenARelayIsDownAndNoneHasTheRound_IsUnavailable()
    {
        UseTwoRelays();
        Server.Answer(AddressOf(FirstRelay, "99999999"), HttpStatusCode.ServiceUnavailable);
        Server.Answer(AddressOf(SecondRelay, "99999999"), HttpStatusCode.NotFound);
        var beacon = Create();

        await BeaconAssert.AssertBeaconErrorAsync(
            token => beacon.GetPulseAsync(99_999_999, token),
            DrandDefaults.BeaconName,
            BeaconError.Unavailable,
            CancellationToken.None
        );
    }

    #endregion

    private static string AddressOf(string relay, string selector) =>
        $"{relay}{DrandDefaults.ChainHash}/public/{selector}";

    private void UseTwoRelays()
    {
        Options.BaseAddress = new Uri(FirstRelay);
        Options.Mirrors = [new Uri(SecondRelay)];
    }

    private DrandBeacon Create(DrandChain? chain = null)
    {
        var options = Microsoft.Extensions.Options.Options.Create(Options);
        var api = new DrandApi(Server, options);
        return new DrandBeacon(api, chain ?? DrandChain.Quicknet);
    }
}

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

    private const string ChainPath = $"{DrandDefaults.ChainHash}/public/";

    private const string FirstLatest = $"{FirstRelay}{ChainPath}latest";

    private const string SecondLatest = $"{SecondRelay}{ChainPath}latest";

    private const string FirstRound = $"{FirstRelay}{ChainPath}1000";

    private const string SecondRound = $"{SecondRelay}{ChainPath}1000";

    private const string FirstUnpublished = $"{FirstRelay}{ChainPath}99999999";

    private const string SecondUnpublished = $"{SecondRelay}{ChainPath}99999999";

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
        var single = Assert.Single(relays.InnerExceptions);
        var failure = Assert.IsType<BeaconException>(single);
        Assert.IsType<HttpRequestException>(failure.InnerException);
    }

    [Fact]
    public async Task GetLatestPulseAsync_WhenTheConnectionFails_IsUnavailable()
    {
        var connectionFailure = new HttpRequestException("connection refused");
        Server.Fail(QuicknetPath + "latest", connectionFailure);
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
        var timeout = new TaskCanceledException("timeout");
        Server.Fail(QuicknetPath + "latest", timeout);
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
        var openCircuit = new BrokenCircuitException("open");
        Server.Fail(QuicknetPath + "latest", openCircuit);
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
        var single = Assert.Single(relays.InnerExceptions);
        var failure = Assert.IsType<BeaconException>(single);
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
        var single = Assert.Single(relays.InnerExceptions);
        var failure = Assert.IsType<BeaconException>(single);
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
        var refused = new HttpRequestException("refused");
        Server.Fail(FirstLatest, refused);
        Server.Serve(SecondLatest, json);
        var beacon = Create();

        var pulse = await beacon.GetLatestPulseAsync(CancellationToken.None);

        var randomness = Convert.ToHexStringLower(pulse.Randomness);
        string[] expected = [FirstLatest, SecondLatest];
        Assert.Equal(DrandFixtures.LatestRound, pulse.Round);
        Assert.Equal(DrandFixtures.LatestRandomness, randomness);
        Assert.Equal(expected, Server.Addresses);
    }

    [Fact]
    public async Task GetLatestPulseAsync_WhenTheFirstRelayHasNoLatestRound_ReturnsTheSecondRelaysVerifiedRound()
    {
        UseTwoRelays();
        var json = DrandFixtures.Round(DrandFixtures.LatestRound);
        Server.Answer(FirstLatest, HttpStatusCode.NotFound);
        Server.Serve(SecondLatest, json);
        var beacon = Create();

        var pulse = await beacon.GetLatestPulseAsync(CancellationToken.None);

        var randomness = Convert.ToHexStringLower(pulse.Randomness);
        string[] expected = [FirstLatest, SecondLatest];
        Assert.Equal(DrandFixtures.LatestRound, pulse.Round);
        Assert.Equal(DrandFixtures.LatestRandomness, randomness);
        Assert.Equal(expected, Server.Addresses);
    }

    [Fact]
    public async Task GetLatestPulseAsync_WhenTheFirstRelayServesAForgedRound_ReturnsTheSecondRelaysVerifiedRound()
    {
        UseTwoRelays();
        var json = DrandFixtures.Round(DrandFixtures.LatestRound);
        var forged = DrandTestChain.Json(5);
        Server.Serve(FirstLatest, forged);
        Server.Serve(SecondLatest, json);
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
        var forged = DrandTestChain.Json(5);
        Server.Answer(FirstLatest, HttpStatusCode.ServiceUnavailable);
        Server.Serve(SecondLatest, forged);
        var beacon = Create();

        var exception = await BeaconAssert.AssertBeaconErrorAsync(
            beacon.GetLatestPulseAsync,
            DrandDefaults.BeaconName,
            BeaconError.InvalidPulse,
            CancellationToken.None
        );

        var relays = Assert.IsType<AggregateException>(exception.InnerException);
        var failures = relays.InnerExceptions.Cast<BeaconException>();
        var errors = failures.Select(static failure => failure.Error);
        Assert.Contains(SecondRelay, exception.Message, StringComparison.Ordinal);
        Assert.Contains("does not verify", exception.Message, StringComparison.Ordinal);
        Assert.Equal([BeaconError.Unavailable, BeaconError.InvalidPulse], errors);
    }

    [Fact]
    public async Task GetLatestPulseAsync_WhenEveryRelayIsDown_IsUnavailable()
    {
        UseTwoRelays();
        var timeout = new TaskCanceledException("timeout");
        Server.Answer(FirstLatest, HttpStatusCode.ServiceUnavailable);
        Server.Fail(SecondLatest, timeout);
        var beacon = Create();

        var exception = await BeaconAssert.AssertBeaconErrorAsync(
            beacon.GetLatestPulseAsync,
            DrandDefaults.BeaconName,
            BeaconError.Unavailable,
            CancellationToken.None
        );

        var relays = Assert.IsType<AggregateException>(exception.InnerException);
        Assert.Collection(
            relays.InnerExceptions,
            static first =>
            {
                var failure = AssertRelayFailure(first, FirstRelay, BeaconError.Unavailable);
                Assert.IsType<HttpRequestException>(failure.InnerException);
            },
            second =>
            {
                var failure = AssertRelayFailure(second, SecondRelay, BeaconError.Unavailable);
                Assert.Same(timeout, failure.InnerException);
            }
        );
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
            $"https://api.drand.sh/{ChainPath}latest",
            $"https://api2.drand.sh/{ChainPath}latest",
            $"https://api3.drand.sh/{ChainPath}latest",
            $"https://drand.cloudflare.com/{ChainPath}latest",
        ];
        Assert.Equal(expected, Server.Addresses);
    }

    [Fact]
    public async Task GetLatestPulseAsync_WhenTheCallerCancelsDuringARelay_AsksNoOtherRelay()
    {
        UseTwoRelays();
        using var cancellation = new CancellationTokenSource();
        var json = DrandFixtures.Round(DrandFixtures.LatestRound);
        Server.Respond(FirstLatest, () =>
        {
            cancellation.Cancel();
            throw new OperationCanceledException(cancellation.Token);
        });
        Server.Serve(SecondLatest, json);
        var beacon = Create();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await beacon.GetLatestPulseAsync(cancellation.Token)
        );

        Assert.Equal([FirstLatest], Server.Addresses);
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

    [Fact]
    public async Task GetPulseAsync_WhenTheFirstRelayIsDown_ReturnsTheSecondRelaysVerifiedRound()
    {
        UseTwoRelays();
        var json = DrandFixtures.Round(1000);
        var refused = new HttpRequestException("refused");
        Server.Fail(FirstRound, refused);
        Server.Serve(SecondRound, json);
        var beacon = Create();

        var pulse = await beacon.GetPulseAsync(1000, CancellationToken.None);

        var randomness = Convert.ToHexStringLower(pulse.Randomness);
        string[] expected = [FirstRound, SecondRound];
        Assert.Equal(1000, pulse.Round);
        Assert.Equal(DrandFixtures.FirstRandomness, randomness);
        Assert.Equal(expected, Server.Addresses);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(TooEarly)]
    public async Task GetPulseAsync_WhenTheFirstRelayHasNotPublishedTheRound_ReturnsTheSecondRelaysVerifiedRound(
        HttpStatusCode status
    )
    {
        UseTwoRelays();
        var json = DrandFixtures.Round(1000);
        Server.Answer(FirstRound, status);
        Server.Serve(SecondRound, json);
        var beacon = Create();

        var pulse = await beacon.GetPulseAsync(1000, CancellationToken.None);

        var randomness = Convert.ToHexStringLower(pulse.Randomness);
        string[] expected = [FirstRound, SecondRound];
        Assert.Equal(1000, pulse.Round);
        Assert.Equal(DrandFixtures.FirstRandomness, randomness);
        Assert.Equal(expected, Server.Addresses);
    }

    [Fact]
    public async Task GetPulseAsync_WhenTheFirstRelayAnswersAnotherRound_ReturnsTheSecondRelaysVerifiedRound()
    {
        UseTwoRelays();
        var other = DrandFixtures.Round(DrandFixtures.LatestRound);
        var json = DrandFixtures.Round(1000);
        Server.Serve(FirstRound, other);
        Server.Serve(SecondRound, json);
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
        Server.Answer(FirstUnpublished, TooEarly);
        Server.Answer(SecondUnpublished, HttpStatusCode.NotFound);
        var beacon = Create();

        var exception = await BeaconAssert.AssertBeaconErrorAsync(
            token => beacon.GetPulseAsync(99_999_999, token),
            DrandDefaults.BeaconName,
            BeaconError.PulseNotFound,
            CancellationToken.None
        );

        var relays = Assert.IsType<AggregateException>(exception.InnerException);
        Assert.Collection(
            relays.InnerExceptions,
            static first => AssertRelayFailure(first, FirstRelay, BeaconError.PulseNotFound),
            static second => AssertRelayFailure(second, SecondRelay, BeaconError.PulseNotFound)
        );
    }

    [Fact]
    public async Task GetPulseAsync_WhenARelayIsDownAndNoneHasTheRound_IsUnavailable()
    {
        UseTwoRelays();
        Server.Answer(FirstUnpublished, HttpStatusCode.ServiceUnavailable);
        Server.Answer(SecondUnpublished, HttpStatusCode.NotFound);
        var beacon = Create();

        await BeaconAssert.AssertBeaconErrorAsync(
            token => beacon.GetPulseAsync(99_999_999, token),
            DrandDefaults.BeaconName,
            BeaconError.Unavailable,
            CancellationToken.None
        );
    }

    #endregion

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

    private static BeaconException AssertRelayFailure(
        Exception exception,
        string relay,
        BeaconError error
    )
    {
        var failure = Assert.IsType<BeaconException>(exception);
        Assert.Equal(error, failure.Error);
        Assert.StartsWith($"{relay}: ", failure.Message, StringComparison.Ordinal);
        return failure;
    }
}

// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Diagnostics.Metrics.Testing;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NCode.Randomness.Diagnostics;
using NCode.Randomness.Entropy;
using NCode.Randomness.Generation;
using NCode.Randomness.Tests.TestDoubles;

namespace NCode.Randomness.Tests.Generation;

public sealed class DefaultSecureRandomTests : IDisposable
{
    private Telemetry Telemetry { get; } = new();

    private FakeTimeProvider Time { get; } = new(Pulses.Epoch);

    private BeaconEntropyPool Pool { get; } = new();

    private CountingEntropyInput Entropy { get; } = new();

    public void Dispose() => Telemetry.Dispose();

    #region Fill Tests

    [Fact]
    public void Fill_WithEmptyBuffer_DrawsNothing()
    {
        using var random = Create();
        var calls = Entropy.Calls;

        random.Fill([]);

        Assert.Equal(calls, Entropy.Calls);
    }

    [Fact]
    public void Fill_OnRepeatedCalls_NeverRepeatsABlock()
    {
        using var random = Create();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        for (var i = 0; i < 1000; i++)
        {
            var bytes = random.GetBytes(16);
            var hex = Convert.ToHexString(bytes);
            var added = seen.Add(hex);
            Assert.True(added);
        }
    }

    [Fact]
    public void Fill_WithSameEntropy_IsReproducible()
    {
        using var first = Create();
        var secondEntropy = new CountingEntropyInput();
        var secondPool = new BeaconEntropyPool();
        var secondOptions = Options();
        using var second = new DefaultSecureRandom(
            secondEntropy,
            secondPool,
            secondOptions,
            Time,
            Telemetry.Metrics
        );

        var firstBytes = first.GetBytes(100);
        var secondBytes = second.GetBytes(100);
        Assert.Equal(firstBytes, secondBytes);
    }

    [Fact]
    public void Fill_WithBeaconEntropy_DiffersFromWithout()
    {
        var mixed = new BeaconEntropyPool();
        var pulse = Pulses.Create("test", 1, Pulses.Epoch);
        mixed.Mix(pulse);
        using var plain = Create();
        var diversifiedEntropy = new CountingEntropyInput();
        var diversifiedOptions = Options();
        using var diversified = new DefaultSecureRandom(
            diversifiedEntropy,
            mixed,
            diversifiedOptions,
            Time,
            Telemetry.Metrics
        );

        var plainBytes = plain.GetBytes(64);
        var diversifiedBytes = diversified.GetBytes(64);
        Assert.NotEqual(plainBytes, diversifiedBytes);
    }

    [Fact]
    public void Fill_AfterPulseIsMixed_ReseedsForTheBeacon()
    {
        using var reseeds = CreateReseedCollector();
        using var random = Create();
        random.GetBytes(8);
        var calls = Entropy.Calls;

        var pulse = Pulses.Create("test", 1, Pulses.Epoch);
        Pool.Mix(pulse);
        random.GetBytes(8);

        Assert.Equal(calls + 1, Entropy.Calls);
        AssertReseed(reseeds, ReseedReasons.Beacon);
    }

    [Fact]
    public void Fill_AfterReseed_DiscardsBufferedBytes()
    {
        using var reference = Create();
        var reseededEntropy = new CountingEntropyInput();
        var reseededOptions = Options();
        using var reseeded = new DefaultSecureRandom(
            reseededEntropy,
            Pool,
            reseededOptions,
            Time,
            Telemetry.Metrics
        );
        var expected = reference.GetBytes(16);
        reference.GetBytes(16);
        var buffered = reference.GetBytes(16);
        var firstReseeded = reseeded.GetBytes(16);
        Assert.Equal(expected, firstReseeded);

        var pulse = Pulses.Create("test", 1, Pulses.Epoch);
        Pool.Mix(pulse);
        reseeded.GetBytes(16);

        var secondReseeded = reseeded.GetBytes(16);
        Assert.NotEqual(buffered, secondReseeded);
    }

    [Fact]
    public void Fill_AfterInterval_ReseedsForTheInterval()
    {
        using var reseeds = CreateReseedCollector();
        using var random = Create();
        random.GetBytes(8);

        var interval = TimeSpan.FromMinutes(1);
        Time.Advance(interval);
        random.GetBytes(8);

        AssertReseed(reseeds, ReseedReasons.Interval);
    }

    [Fact]
    public void Fill_BeforeInterval_DoesNotReseed()
    {
        using var reseeds = CreateReseedCollector();
        using var random = Create();
        random.GetBytes(8);

        var shortInterval = TimeSpan.FromSeconds(59);
        Time.Advance(shortInterval);
        random.GetBytes(8);

        var measurements = reseeds.GetMeasurementSnapshot();
        Assert.Empty(measurements);
    }

    [Fact]
    public void Fill_AfterVolume_ReseedsForTheVolume()
    {
        using var reseeds = CreateReseedCollector();
        using var random = Create(options => options.ReseedAfterBytes = 100);

        random.GetBytes(64);
        random.GetBytes(64);
        var measurements = reseeds.GetMeasurementSnapshot();
        Assert.Empty(measurements);
        random.GetBytes(1);

        AssertReseed(reseeds, ReseedReasons.Volume);
    }

    [Fact]
    public void Fill_WithRequestLargerThanOneGenerate_FillsEveryByte()
    {
        using var random = Create(options => options.ReseedAfterBytes = int.MaxValue);
        var bytes = new byte[(3 * HmacDrbg.MaxBytesPerRequest) + 17];

        random.Fill(bytes);

        Assert.Contains(bytes[^17..], value => value != 0);
        Assert.NotEqual(
            bytes[..64],
            bytes[HmacDrbg.MaxBytesPerRequest..(HmacDrbg.MaxBytesPerRequest + 64)]
        );
    }

    [Fact]
    public void Fill_FromManyThreads_Succeeds()
    {
        using var random = Create();

        Parallel.For(0, 64, _ => random.GetBytes(DrbgShard.BufferLength + 3));

        var bytes = random.GetBytes(1);
        Assert.NotEmpty(bytes);
    }

    [Fact]
    public void Fill_WhenDisposed_Throws()
    {
        var random = Create();
        random.Dispose();
        random.Dispose();

        Assert.Throws<ObjectDisposedException>(() => random.GetBytes(1));
    }

    [Fact]
    public void Fill_OnShardDisposedWithBytesBuffered_ThrowsInsteadOfServingZeros()
    {
        using var shard = new DrbgShard(0, Entropy, Pool, Time);
        var options = new RandomnessOptions();
        var policy = ReseedPolicy.From(options);
        shard.Fill(new byte[1], policy);

        shard.Dispose();

        Assert.Throws<ObjectDisposedException>(() => shard.Fill(new byte[1], policy));
    }

    #endregion

    private static IOptions<RandomnessOptions> Options(Action<RandomnessOptions>? configure = null)
    {
        var options = new RandomnessOptions();
        configure?.Invoke(options);
        return Microsoft.Extensions.Options.Options.Create(options);
    }

    private static void AssertReseed(MetricCollector<long> reseeds, string reason)
    {
        var measurements = reseeds.GetMeasurementSnapshot();
        var measurement = Assert.Single(measurements);
        Assert.Equal(reason, measurement.Tags[RandomnessMetrics.ReasonTag]);
    }

    private DefaultSecureRandom Create(Action<RandomnessOptions>? configure = null)
    {
        var options = Options(configure);
        return new(Entropy, Pool, options, Time, Telemetry.Metrics);
    }

    private MetricCollector<long> CreateReseedCollector() =>
        new(
            Telemetry.MeterFactory,
            RandomnessDiagnostics.MeterName,
            "ncode.randomness.generator.reseeds"
        );
}

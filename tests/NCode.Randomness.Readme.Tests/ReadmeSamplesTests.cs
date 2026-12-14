// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NCode.Randomness;
using NCode.Randomness.Curby;
using NCode.Randomness.Drand;
using NCode.Randomness.Nist;
using Recorded;

namespace ReadmeSamples;

// `dotnet mdsnippets` copies each sample between begin-snippet and end-snippet into the READMEs (ADR-1014).
public sealed class ReadmeSamplesTests
{
    [Fact]
    public void QuickStartSample_Runs()
    {
        string[] args = [];

        // begin-snippet: QuickStart
        var builder = Host.CreateApplicationBuilder(args);
        var configuration = builder.Configuration;
        var randomness = configuration.GetSection(RandomnessOptions.SectionName);
        var curby = configuration.GetSection(CurbyBeaconOptions.SectionName);
        var nist = configuration.GetSection(NistBeaconOptions.SectionName);
        var drand = configuration.GetSection(DrandBeaconOptions.SectionName);
        builder
            .Services.AddRandomness(randomness)
            .AddCurbyBeacon(curby)
            .AddNistBeacon(nist)
            .AddDrandBeacon(drand);
        builder.Services.AddHealthChecks().AddRandomnessBeacons("ready");
        // end-snippet

        using var host = builder.Build();
        var names = host
            .Services.GetServices<IRandomnessBeacon>()
            .Select(beacon => beacon.Name);
        Assert.Equal(["curby", "nist", "drand"], names);
    }

    [Fact]
    public void TokenServiceSample_Runs()
    {
        var service = new TokenService(SystemRandomSource.Instance);

        var code = service.NewRecoveryCode();
        var die = service.RollDie();

        Assert.Equal(16, code.Length);
        Assert.All(code, c => Assert.Contains(c, "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"));
        Assert.InRange(die, 1, 6);
    }

    [Fact]
    public void FillKeySample_Runs()
    {
        var random = SystemRandomSource.Instance;
        byte[] message = [1, 2, 3, 4];
        var mac = new byte[32];

        // begin-snippet: FillKey
        Span<byte> key = stackalloc byte[32];
        try
        {
            random.Fill(key);
            HMACSHA256.HashData(key, message, mac);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
        // The key is all zeros again, and mac holds the code.
        // end-snippet

        var firstNonZeroKeyByte = key.IndexOfAnyExcept((byte)0);
        var firstNonZeroMacByte = mac.AsSpan().IndexOfAnyExcept((byte)0);
        Assert.Equal(-1, firstNonZeroKeyByte);
        Assert.NotEqual(-1, firstNonZeroMacByte);
    }

    [Fact]
    public void TypedValuesSample_Runs()
    {
        var random = SystemRandomSource.Instance;
        var deck = Enumerable.Range(1, 52).ToArray();

        // begin-snippet: TypedValues
        var roll = random.NextInteger(1, 7); // int in [1, 7)
        long offset = random.NextInteger(-1_000L, 1_000L); // long in [-1000, 1000)
        UInt128 id = random.NextInteger<UInt128>(); // all 128 bits
        double ratio = random.NextDouble(); // [0, 1), 53 random bits
        Guid token = random.NextGuid(); // RFC 9562 version 4
        random.Shuffle<int>(deck); // Fisher–Yates
        var color = random.GetItem<string>(["red", "green", "blue"]);
        Random legacy = random.AsRandom(); // for APIs that take a System.Random
        // end-snippet

        Assert.InRange(roll, 1, 6);
        Assert.InRange(offset, -1_000L, 999L);
        Assert.InRange(ratio, 0d, 1d);
        Assert.NotEqual(1d, ratio);
        Assert.Equal(4, token.Version);
        var expectedDeck = Enumerable.Range(1, 52);
        var sortedDeck = deck.Order();
        Assert.Equal(expectedDeck, sortedDeck);
        Assert.Contains(color, new[] { "red", "green", "blue" });
        var legacyRoll = legacy.Next(10);
        Assert.InRange(legacyRoll, 0, 9);
        var otherId = random.NextInteger<UInt128>();
        Assert.NotEqual(otherId, id);
    }

    [Fact]
    public async Task WithoutDependencyInjectionSample_Runs()
    {
        var settings = new Dictionary<string, string?>
        {
            ["Randomness:Mode"] = "Offline",
        };
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();
        var cancellationToken = CancellationToken.None;

        // begin-snippet: WithoutDependencyInjection
        // The Randomness section of any IConfiguration.
        var section = configuration.GetSection(RandomnessOptions.SectionName);
        var builder = RandomnessHost.CreateBuilder(section);
        builder.AddCurbyBeacon().AddNistBeacon().AddDrandBeacon();
        await using var randomness = await builder.BuildAsync(cancellationToken);

        Guid id = randomness.SecureRandom.NextGuid();
        // end-snippet

        Assert.Equal(4, id.Version);
        Assert.Equal(BeaconMode.Offline, randomness.BeaconStatus.Mode);
    }

    [Fact]
    public async Task PublicDrawSample_Runs()
    {
        var services = new ServiceCollection();
        services.AddRandomness().AddBeacon<RecordedCurbyBeacon>();
        await using var provider = services.BuildServiceProvider();
        var draws = provider.GetRequiredService<IVerifiableRandomFactory>();
        string[] entrants = ["Ada", "Grace", "Linus", "Margaret", "Tim"];
        var cancellationToken = CancellationToken.None;

        // begin-snippet: PublicDraw
        using var draw = await draws.CreateAsync(
            "curby",
            round: 1620423,
            context: "example-raffle-2026-11-25",
            cancellationToken
        );
        var winner = entrants[draw.NextInteger(0, entrants.Length)];
        // Publish draw.Pulse.Id with the result, so anyone can recompute it.
        // end-snippet

        Assert.Equal(
            "bafyriqbtxzd22eybdovubearwfjyzlyowyhxqdkbzyboftamh6rhob2jafopfz4h2nf3eec4nawu2gil2vpgn57qilrlh23piwyozlugpmcvc",
            draw.Pulse.Id
        );
        Assert.Equal("example-raffle-2026-11-25", draw.Context);
        var pulse = RecordedDocuments.CurbyPulse(1620423);
        using var recomputed = VerifiableRandom.Create(
            pulse,
            "example-raffle-2026-11-25"
        );
        var winnerIndex = recomputed.NextInteger(0, entrants.Length);
        Assert.Equal(entrants[winnerIndex], winner);
    }

    [Fact]
    public void CurbyRegistrationSample_Runs()
    {
        var builder = Host.CreateApplicationBuilder();

        // begin-snippet: CurbyRegistration
        var configuration = builder.Configuration;
        var randomness = configuration.GetSection(RandomnessOptions.SectionName);
        var curby = configuration.GetSection(CurbyBeaconOptions.SectionName);
        builder
            .Services.AddRandomness(randomness)
            .AddCurbyBeacon(curby)
            .AddCurbyQuantumBeacon(curby);
        // end-snippet

        using var host = builder.Build();
        var names = host
            .Services.GetServices<IRandomnessBeacon>()
            .Select(beacon => beacon.Name);
        Assert.Equal(["curby", "curby-q"], names);
    }

    [Fact]
    public void CurbyVerifySample_Runs()
    {
        var chainJson = RecordedDocuments.Curby("chain.json");
        var pulseJson = RecordedDocuments.Curby("pulse-1620423.json");
        var predecessorJson = RecordedDocuments.Curby("pulse-1620422.json");
        const string context = "example-raffle-2026-11-25";

        // begin-snippet: CurbyVerify
        var pulse = new CurbyPulseVerifier().Verify(
            chainJson,
            pulseJson,
            predecessorJson
        );
        using var draw = VerifiableRandom.Create(pulse, context);
        var bytes = draw.GetBytes(32);
        var first = Convert.ToHexStringLower(bytes);
        var rolls = Enumerable
            .Range(0, 5)
            .Select(_ => draw.NextInteger(1, 101))
            .ToArray();
        // first is e43e360c9e2b9cd6a094e04a64e65922a3581ba6864da1cb1490244522f9986e,
        // and rolls is 80, 38, 69, 95, 91, the values the reference
        // implementation in docs/draws.md prints for this pulse and context.
        // end-snippet

        Assert.Equal(
            "e43e360c9e2b9cd6a094e04a64e65922a3581ba6864da1cb1490244522f9986e",
            first
        );
        Assert.Equal([80, 38, 69, 95, 91], rolls);
    }

    [Fact]
    public void CurbyQuantumVerifySample_Runs()
    {
        var roundJson = RecordedDocuments.CurbyQ("round-28297.json");
        var parameters = RecordedDocuments.CurbyQ("round-28297-params.json");
        IReadOnlyCollection<ReadOnlyMemory<byte>> documents =
        [
            RecordedDocuments.CurbyQ("chain.json"),
            RecordedDocuments.CurbyQ("bell-chain.json"),
            RecordedDocuments.CurbyQ("bell-pulse-59313.json"),
            RecordedDocuments.CurbyQ("seed-chain.json"),
            RecordedDocuments.CurbyQ("seed-pulse-1914066.json"),
            RecordedDocuments.CurbyQ("seed-pulse-1914067.json"),
            RecordedDocuments.CurbyQ("seed-pulse-1914068.json"),
        ];

        // begin-snippet: CurbyQuantumVerify
        var pulse = new CurbyQuantumRoundVerifier().Verify(
            roundJson,
            parameters,
            documents
        );
        using var draw = VerifiableRandom.Create(pulse, "example-raffle-2026-11-25");
        // end-snippet

        Assert.Equal("curby-q", pulse.Beacon);
        Assert.Equal(28297, pulse.Round);
        Assert.Equal(pulse.Id, draw.Pulse.Id);
    }

    [Fact]
    public void NistRegistrationSample_Runs()
    {
        var builder = Host.CreateApplicationBuilder();

        // begin-snippet: NistRegistration
        var configuration = builder.Configuration;
        var randomness = configuration.GetSection(RandomnessOptions.SectionName);
        var nist = configuration.GetSection(NistBeaconOptions.SectionName);
        builder.Services.AddRandomness(randomness).AddNistBeacon(nist);
        // end-snippet

        using var host = builder.Build();
        var names = host
            .Services.GetServices<IRandomnessBeacon>()
            .Select(beacon => beacon.Name);
        Assert.Equal(["nist"], names);
    }

    [Fact]
    public void DrandRegistrationSample_Runs()
    {
        var builder = Host.CreateApplicationBuilder();

        // begin-snippet: DrandRegistration
        var configuration = builder.Configuration;
        var randomness = configuration.GetSection(RandomnessOptions.SectionName);
        var drand = configuration.GetSection(DrandBeaconOptions.SectionName);
        builder.Services.AddRandomness(randomness).AddDrandBeacon(drand);
        // end-snippet

        using var host = builder.Build();
        var names = host
            .Services.GetServices<IRandomnessBeacon>()
            .Select(beacon => beacon.Name);
        Assert.Equal(["drand"], names);
    }

    [Fact]
    public void NistVerifySample_Runs()
    {
        var pulseJson = RecordedDocuments.Nist("pulse-2043331.json");
        var predecessorJson = RecordedDocuments.Nist("pulse-2043330.json");
        var certificate = RecordedDocuments.Nist("certificate-5b6386e6.pem");

        // begin-snippet: NistVerify
        var pulse = new NistPulseVerifier().Verify(
            pulseJson,
            predecessorJson,
            certificate
        );
        using var draw = VerifiableRandom.Create(pulse, "example-raffle-2026-11-25");
        // end-snippet

        Assert.Equal("nist", pulse.Beacon);
        Assert.Equal(2043331, pulse.Round);
        Assert.Equal(pulse.Id, draw.Pulse.Id);
    }

    [Fact]
    public void DrandVerifySample_Runs()
    {
        var roundJson = RecordedDocuments.Drand("public-34271222.json");

        // begin-snippet: DrandVerify
        var pulse = new DrandRoundVerifier().Verify(roundJson);
        using var draw = VerifiableRandom.Create(pulse, "example-raffle-2026-11-25");
        // end-snippet

        Assert.Equal("drand", pulse.Beacon);
        Assert.Equal(34271222, pulse.Round);
        Assert.Equal(pulse.Id, draw.Pulse.Id);
    }
}

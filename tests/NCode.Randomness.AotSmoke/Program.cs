// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NCode.Randomness;
using NCode.Randomness.Curby;
using NCode.Randomness.Drand;
using NCode.Randomness.Nist;
using Recorded;

var settings = new Dictionary<string, string?>
{
    ["Randomness:Mode"] = "Offline",
    ["Randomness:RefreshInterval"] = "00:00:30",
    ["Randomness:MaxPulseAgeByBeacon:curby"] = "00:20:00",
    ["RandomnessBeacons:Curby:MaxResponseBytes"] = "131072",
    ["RandomnessBeacons:Nist:MaxResponseBytes"] = "32768",
    ["RandomnessBeacons:Nist:CertificateIds:0"] = NistDefaults.CertificateIds[0],
    ["RandomnessBeacons:Drand:MaxResponseBytes"] = "8192",
};
var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

var services = new ServiceCollection();
services
    .AddRandomness(configuration.GetSection(RandomnessOptions.SectionName))
    .AddCurbyBeacon(configuration.GetSection(CurbyBeaconOptions.SectionName))
    .AddCurbyQuantumBeacon(configuration.GetSection(CurbyBeaconOptions.SectionName))
    .AddNistBeacon(configuration.GetSection(NistBeaconOptions.SectionName))
    .AddDrandBeacon(configuration.GetSection(DrandBeaconOptions.SectionName));
services
    .AddHttpClient(DrandDefaults.HttpClientName)
    .ConfigurePrimaryHttpMessageHandler(() => new RecordedDrandHandler());
await using var provider = services.BuildServiceProvider(
    new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }
);

var randomness = provider.GetRequiredService<IOptions<RandomnessOptions>>().Value;
var curby = provider.GetRequiredService<IOptions<CurbyBeaconOptions>>().Value;
var nist = provider.GetRequiredService<IOptions<NistBeaconOptions>>().Value;
var drand = provider.GetRequiredService<IOptions<DrandBeaconOptions>>().Value;
if (
    randomness.Mode != BeaconMode.Offline
    || randomness.RefreshInterval != TimeSpan.FromSeconds(30)
    || randomness.MaxPulseAgeByBeacon["curby"] != TimeSpan.FromMinutes(20)
    || curby.MaxResponseBytes != 131072
    || nist.MaxResponseBytes != 32768
    || !nist.CertificateIds.SequenceEqual([NistDefaults.CertificateIds[0]])
    || drand.MaxResponseBytes != 8192
)
{
    Console.Error.WriteLine("Binding: a section did not bind.");
    return 1;
}

var names = provider.GetServices<IRandomnessBeacon>().Select(beacon => beacon.Name).ToArray();
string[] expectedNames = ["curby", "curby-q", "nist", "drand"];
if (!names.SequenceEqual(expectedNames))
{
    Console.Error.WriteLine($"Beacons: {string.Join(',', names)}.");
    return 1;
}

var misspelled = new ServiceCollection();
var misspelledConfiguration = new ConfigurationBuilder()
    .AddInMemoryCollection(new Dictionary<string, string?> { ["Mdoe"] = "Offline" })
    .Build();
misspelled.AddRandomness(misspelledConfiguration);
await using var misspelledProvider = misspelled.BuildServiceProvider();
try
{
    _ = misspelledProvider.GetRequiredService<IOptions<RandomnessOptions>>().Value;
    Console.Error.WriteLine("Binding: a misspelled key was accepted.");
    return 1;
}
catch (InvalidOperationException) { }

var secure = provider.GetRequiredService<ISecureRandom>();
Span<byte> key = stackalloc byte[32];
secure.Fill(key);
var keyIsSet = key.IndexOfAnyExcept((byte)0) >= 0;
CryptographicOperations.ZeroMemory(key);
var roll = secure.NextInteger(1, 7);
var token = secure.NextGuid();
var deck = Enumerable.Range(1, 52).ToArray();
secure.Shuffle<int>(deck);
if (
    !keyIsSet
    || roll is < 1 or > 6
    || token.Version != 4
    || !deck.Order().SequenceEqual(Enumerable.Range(1, 52))
)
{
    Console.Error.WriteLine("Secure generator: a value is wrong.");
    return 1;
}

const string context = "example-raffle-2026-11-25";
var pulse = new CurbyPulseVerifier().Verify(
    RecordedDocuments.Curby("chain.json"),
    RecordedDocuments.Curby("pulse-1620423.json"),
    RecordedDocuments.Curby("pulse-1620422.json")
);
using var draw = VerifiableRandom.Create(pulse, context);
var first = Convert.ToHexStringLower(draw.GetBytes(32));
if (first != "e43e360c9e2b9cd6a094e04a64e65922a3581ba6864da1cb1490244522f9986e")
{
    Console.Error.WriteLine($"Curby draw: {first}.");
    return 1;
}

var quantum = new CurbyQuantumRoundVerifier().Verify(
    RecordedDocuments.CurbyQ("round-28297.json"),
    RecordedDocuments.CurbyQ("round-28297-params.json"),
    [
        RecordedDocuments.CurbyQ("chain.json"),
        RecordedDocuments.CurbyQ("bell-chain.json"),
        RecordedDocuments.CurbyQ("bell-pulse-59313.json"),
        RecordedDocuments.CurbyQ("seed-chain.json"),
        RecordedDocuments.CurbyQ("seed-pulse-1914066.json"),
        RecordedDocuments.CurbyQ("seed-pulse-1914067.json"),
        RecordedDocuments.CurbyQ("seed-pulse-1914068.json"),
    ]
);
var nistPulse = new NistPulseVerifier().Verify(
    RecordedDocuments.Nist("pulse-2043331.json"),
    RecordedDocuments.Nist("pulse-2043330.json"),
    RecordedDocuments.Nist("certificate-5b6386e6.pem")
);
var drandPulse = new DrandRoundVerifier().Verify(RecordedDocuments.Drand("public-34271222.json"));
if (quantum.Round != 28297 || nistPulse.Round != 2043331 || drandPulse.Round != 34271222)
{
    Console.Error.WriteLine("Verifiers: a verified pulse has the wrong round.");
    return 1;
}

var drandBeacon = provider
    .GetServices<IRandomnessBeacon>()
    .Single(beacon => beacon.Name == DrandDefaults.BeaconName);
var fetched = await drandBeacon.GetPulseAsync(34271222, CancellationToken.None);
if (fetched.Round != 34271222 || fetched.Id != drandPulse.Id)
{
    Console.Error.WriteLine("Drand fetch: the beacon returned another pulse.");
    return 1;
}

var draws = new ServiceCollection();
draws.AddRandomness().AddBeacon<RecordedCurbyBeacon>();
await using var drawProvider = draws.BuildServiceProvider();
var factory = drawProvider.GetRequiredService<IVerifiableRandomFactory>();
using var publicDraw = await factory.CreateAsync("curby", 1620423, context, CancellationToken.None);
if (publicDraw.Pulse.Id != pulse.Id || Convert.ToHexStringLower(publicDraw.GetBytes(32)) != first)
{
    Console.Error.WriteLine("Public draw: the draw differs from the recomputed one.");
    return 1;
}

Console.WriteLine("AotSmoke: OK");
return 0;

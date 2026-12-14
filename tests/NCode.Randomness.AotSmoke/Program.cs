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

const long curbyRoundNumber = 1620423;
const long quantumRoundNumber = 28297;
const long nistRoundNumber = 2043331;
const long drandRoundNumber = 34271222;
const long drandDefaultRoundNumber = 6726183;
var drandDocumentName = $"public-{drandRoundNumber}.json";
var drandDefaultDocumentName = $"default-public-{drandDefaultRoundNumber}.json";
var certificateId = NistDefaults.CertificateIds[0];
var mirrorAddress = DrandDefaults.Mirrors[0];
var mirror = new Uri(mirrorAddress);
var primaryHost = new Uri(DrandDefaults.BaseAddress).Host;
var settings = new Dictionary<string, string?>
{
    ["Randomness:Mode"] = "Offline",
    ["Randomness:RefreshInterval"] = "00:00:30",
    [$"Randomness:MaxPulseAgeByBeacon:{CurbyDefaults.BeaconName}"] = "00:20:00",
    ["RandomnessBeacons:Curby:MaxResponseBytes"] = "131072",
    ["RandomnessBeacons:Nist:MaxResponseBytes"] = "32768",
    ["RandomnessBeacons:Nist:CertificateIds:0"] = certificateId,
    ["RandomnessBeacons:Drand:Mirrors:0"] = mirrorAddress,
    ["RandomnessBeacons:Drand:MaxResponseBytes"] = "8192",
};
var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
var randomnessSection = configuration.GetSection(RandomnessOptions.SectionName);
var curbySection = configuration.GetSection(CurbyBeaconOptions.SectionName);
var nistSection = configuration.GetSection(NistBeaconOptions.SectionName);
var drandSection = configuration.GetSection(DrandBeaconOptions.SectionName);

var services = new ServiceCollection();
services
    .AddRandomness(randomnessSection)
    .AddCurbyBeacon(curbySection)
    .AddCurbyQuantumBeacon(curbySection)
    .AddNistBeacon(nistSection)
    .AddDrandBeacon(drandSection)
    .AddDrandDefaultChainBeacon(drandSection);
services
    .AddHttpClient(DrandDefaults.HttpClientName)
    .ConfigurePrimaryHttpMessageHandler(() =>
        new RecordedDrandHandler(drandDocumentName, drandDefaultDocumentName, primaryHost)
    );
var providerOptions = new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true };
await using var provider = services.BuildServiceProvider(providerOptions);

var randomness = provider.GetRequiredService<IOptions<RandomnessOptions>>().Value;
var curby = provider.GetRequiredService<IOptions<CurbyBeaconOptions>>().Value;
var nist = provider.GetRequiredService<IOptions<NistBeaconOptions>>().Value;
var drand = provider.GetRequiredService<IOptions<DrandBeaconOptions>>().Value;
if (
    randomness.Mode != BeaconMode.Offline
    || randomness.RefreshInterval != TimeSpan.FromSeconds(30)
    || randomness.MaxPulseAgeByBeacon[CurbyDefaults.BeaconName] != TimeSpan.FromMinutes(20)
    || curby.MaxResponseBytes != 131072
    || nist.MaxResponseBytes != 32768
    || !nist.CertificateIds.SequenceEqual([certificateId])
    || drand.Mirrors is null
    || !drand.Mirrors.SequenceEqual([mirror])
    || drand.MaxResponseBytes != 8192
)
{
    Console.Error.WriteLine("Binding: a section did not bind.");
    return 1;
}

var names = provider.GetServices<IRandomnessBeacon>().Select(beacon => beacon.Name).ToArray();
string[] expectedNames = ["curby", "curby-q", "nist", "drand", "drand-default"];
if (!names.SequenceEqual(expectedNames))
{
    var joinedNames = string.Join(',', names);
    Console.Error.WriteLine($"Beacons: {joinedNames}.");
    return 1;
}

var misspelledSettings = new Dictionary<string, string?> { ["Mdoe"] = "Offline" };
var misspelledConfiguration = new ConfigurationBuilder()
    .AddInMemoryCollection(misspelledSettings)
    .Build();
var misspelled = new ServiceCollection();
misspelled.AddRandomness(misspelledConfiguration);
await using var misspelledProvider = misspelled.BuildServiceProvider();
var misspelledRefused = false;
try
{
    _ = misspelledProvider.GetRequiredService<IOptions<RandomnessOptions>>().Value;
}
catch (InvalidOperationException)
{
    misspelledRefused = true;
}

if (!misspelledRefused)
{
    Console.Error.WriteLine("Binding: a misspelled key was accepted.");
    return 1;
}

var secure = provider.GetRequiredService<ISecureRandom>();
Span<byte> key = stackalloc byte[32];
bool keyIsSet;
try
{
    secure.Fill(key);
    keyIsSet = key.IndexOfAnyExcept((byte)0) >= 0;
}
finally
{
    CryptographicOperations.ZeroMemory(key);
}

var roll = secure.NextInteger(1, 7);
var token = secure.NextGuid();
var deck = Enumerable.Range(1, 52).ToArray();
secure.Shuffle<int>(deck);
var expectedDeck = Enumerable.Range(1, 52);
var deckIsPermutation = deck.Order().SequenceEqual(expectedDeck);
if (!keyIsSet || roll is < 1 or > 6 || token.Version != 4 || !deckIsPermutation)
{
    Console.Error.WriteLine("Secure generator: a value is wrong.");
    return 1;
}

const string context = "example-raffle-2026-11-25";
var curbyChain = RecordedDocuments.Curby("chain.json");
var curbyPulseJson = RecordedDocuments.Curby($"pulse-{curbyRoundNumber}.json");
var curbyPredecessorJson = RecordedDocuments.Curby($"pulse-{curbyRoundNumber - 1}.json");
var pulse = new CurbyPulseVerifier().Verify(curbyChain, curbyPulseJson, curbyPredecessorJson);
using var draw = VerifiableRandom.Create(pulse, context);
var drawBytes = draw.GetBytes(32);
var first = Convert.ToHexStringLower(drawBytes);
if (first != "e43e360c9e2b9cd6a094e04a64e65922a3581ba6864da1cb1490244522f9986e")
{
    Console.Error.WriteLine($"Curby draw: {first}.");
    return 1;
}

var quantumRound = RecordedDocuments.CurbyQ($"round-{quantumRoundNumber}.json");
var quantumParameters = RecordedDocuments.CurbyQ($"round-{quantumRoundNumber}-params.json");
IReadOnlyCollection<ReadOnlyMemory<byte>> quantumDocuments =
[
    RecordedDocuments.CurbyQ("chain.json"),
    RecordedDocuments.CurbyQ("bell-chain.json"),
    RecordedDocuments.CurbyQ("bell-pulse-59313.json"),
    RecordedDocuments.CurbyQ("seed-chain.json"),
    RecordedDocuments.CurbyQ("seed-pulse-1914066.json"),
    RecordedDocuments.CurbyQ("seed-pulse-1914067.json"),
    RecordedDocuments.CurbyQ("seed-pulse-1914068.json"),
];
var quantum = new CurbyQuantumRoundVerifier().Verify(
    quantumRound,
    quantumParameters,
    quantumDocuments
);
var nistPulseJson = RecordedDocuments.Nist($"pulse-{nistRoundNumber}.json");
var nistPredecessorJson = RecordedDocuments.Nist($"pulse-{nistRoundNumber - 1}.json");
var nistCertificate = RecordedDocuments.Nist("certificate-5b6386e6.pem");
var nistPulse = new NistPulseVerifier().Verify(nistPulseJson, nistPredecessorJson, nistCertificate);
var drandRound = RecordedDocuments.Drand(drandDocumentName);
var drandPulse = new DrandRoundVerifier().Verify(drandRound);
if (
    quantum.Round != quantumRoundNumber
    || nistPulse.Round != nistRoundNumber
    || drandPulse.Round != drandRoundNumber
)
{
    Console.Error.WriteLine("Verifiers: a verified pulse has the wrong round.");
    return 1;
}

var drandAfterDue = drandPulse.Timestamp.AddSeconds(1);
var drandRoundAt = DrandRounds.RoundAt(drandAfterDue);
if (drandRoundAt != drandRoundNumber || DrandRounds.TimeOf(drandRoundAt) != drandPulse.Timestamp)
{
    Console.Error.WriteLine("Drand rounds: the round due at a time is wrong.");
    return 1;
}

var drandDefaultRound = RecordedDocuments.Drand(drandDefaultDocumentName);
var drandDefaultVerifier = new DrandRoundVerifier(DrandDefaultChain.ChainHash);
var drandDefaultPulse = drandDefaultVerifier.Verify(drandDefaultRound);
var drandDefaultAfterDue = drandDefaultPulse.Timestamp.AddSeconds(1);
var drandDefaultRoundAt = DrandRounds.RoundAt(DrandDefaultChain.ChainHash, drandDefaultAfterDue);
var drandDefaultDue = DrandRounds.TimeOf(DrandDefaultChain.ChainHash, drandDefaultRoundAt);
if (
    drandDefaultPulse.Beacon != DrandDefaultChain.BeaconName
    || drandDefaultPulse.Round != drandDefaultRoundNumber
    || drandDefaultRoundAt != drandDefaultRoundNumber
    || drandDefaultDue != drandDefaultPulse.Timestamp
)
{
    Console.Error.WriteLine("Drand default chain: the verified round or its time is wrong.");
    return 1;
}

var drandBeacon = provider
    .GetServices<IRandomnessBeacon>()
    .Single(beacon => beacon.Name == DrandDefaults.BeaconName);
var fetched = await drandBeacon.GetPulseAsync(drandRoundNumber, CancellationToken.None);
if (fetched.Round != drandRoundNumber || fetched.Id != drandPulse.Id)
{
    Console.Error.WriteLine("Drand fetch: the beacon did not return the round from the mirror.");
    return 1;
}

var drandDefaultBeacon = provider
    .GetServices<IRandomnessBeacon>()
    .Single(beacon => beacon.Name == DrandDefaultChain.BeaconName);
var fetchedDefault = await drandDefaultBeacon.GetPulseAsync(
    drandDefaultRoundNumber,
    CancellationToken.None
);
if (fetchedDefault.Round != drandDefaultRoundNumber || fetchedDefault.Id != drandDefaultPulse.Id)
{
    Console.Error.WriteLine("Drand default chain fetch: the beacon did not return the round.");
    return 1;
}

var draws = new ServiceCollection();
draws.AddRandomness().AddBeacon<RecordedCurbyBeacon>();
await using var drawProvider = draws.BuildServiceProvider();
var factory = drawProvider.GetRequiredService<IVerifiableRandomFactory>();
using var publicDraw = await factory.CreateAsync(
    CurbyDefaults.BeaconName,
    curbyRoundNumber,
    context,
    CancellationToken.None
);
var publicBytes = publicDraw.GetBytes(32);
var publicFirst = Convert.ToHexStringLower(publicBytes);
if (publicDraw.Pulse.Id != pulse.Id || publicFirst != first)
{
    Console.Error.WriteLine("Public draw: the draw differs from the recomputed one.");
    return 1;
}

Console.WriteLine("AotSmoke: OK");
return 0;

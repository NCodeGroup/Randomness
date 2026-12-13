// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NCode.Randomness;
using NCode.Randomness.Curby;
using NCode.Randomness.Drand;
using NCode.Randomness.Nist;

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

Console.WriteLine("AotSmoke: OK");
return 0;

// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NCode.Randomness.Curby.Http;

namespace NCode.Randomness.Curby.Tests;

public class CurbyRandomnessBuilderExtensionsTests
{
    #region AddCurbyBeacon Tests

    [Fact]
    public async Task AddCurbyBeacon_Twice_RegistersOneBeaconNamedCurby()
    {
        var services = new ServiceCollection();
        services.AddRandomness().AddCurbyBeacon().AddCurbyBeacon();
        var providerOptions = new ServiceProviderOptions { ValidateOnBuild = true };
        await using var provider = services.BuildServiceProvider(providerOptions);

        var beacons = provider.GetServices<IRandomnessBeacon>();
        var beacon = Assert.Single(beacons);
        var resolved = provider.GetRequiredService<CurbyBeacon>();
        var status = provider.GetRequiredService<IBeaconStatus>();
        var statusBeacons = status.Beacons;
        var beaconStatus = Assert.Single(statusBeacons);

        Assert.Equal(CurbyDefaults.BeaconName, beacon.Name);
        Assert.Same(beacon, resolved);
        Assert.Equal(CurbyDefaults.BeaconName, beaconStatus.Name);
    }

    [Fact]
    public async Task AddCurbyBeacon_OnARandomnessHostBuilder_ComposesTheBeaconWithoutAHost()
    {
        var builder = RandomnessHost.CreateBuilder(options => options.Mode = BeaconMode.Offline);
        builder.AddCurbyBeacon();
        await using var host = await builder.BuildAsync(CancellationToken.None);

        var beacon = Assert.Single(host.BeaconStatus.Beacons);

        Assert.Equal(CurbyDefaults.BeaconName, beacon.Name);
    }

    [Fact]
    public async Task AddCurbyBeacon_Always_RegistersTheNamedClientWithItsResilience()
    {
        var services = new ServiceCollection();
        services.AddRandomness().AddCurbyBeacon();
        await using var provider = services.BuildServiceProvider();

        using var client = provider
            .GetRequiredService<IHttpClientFactory>()
            .CreateClient(CurbyDefaults.HttpClientName);

        Assert.NotNull(client);
    }

    [Fact]
    public async Task AddCurbyBeacon_WithConfigure_AppliesTheOptions()
    {
        var services = new ServiceCollection();
        services.AddRandomness().AddCurbyBeacon(options => options.MaxResponseBytes = 4096);
        await using var provider = services.BuildServiceProvider();

        var curby = provider.GetRequiredService<IOptions<CurbyBeaconOptions>>().Value;

        Assert.Equal(4096, curby.MaxResponseBytes);
    }

    [Fact]
    public async Task AddCurbyBeacon_WithConfiguration_BindsTheSection()
    {
        KeyValuePair<string, string?>[] settings =
        [
            KeyValuePair.Create("BaseAddress", (string?)"https://mirror.example/twine/"),
        ];
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddRandomness().AddCurbyBeacon(configuration);
        await using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<CurbyBeaconOptions>>().Value;

        Assert.Equal("https://mirror.example/twine/", options.BaseAddress.OriginalString);
    }

    [Fact]
    public async Task AddCurbyBeacon_WithOneConfiguration_BindsBothSectionsStrictly()
    {
        KeyValuePair<string, string?>[] settings =
        [
            KeyValuePair.Create("Randomness:Mode", (string?)"InitializeOnly"),
            KeyValuePair.Create("RandomnessBeacons:Curby:MaxResponseBytes", (string?)"8192"),
        ];
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        var randomnessSection = configuration.GetSection(RandomnessOptions.SectionName);
        var curbySection = configuration.GetSection(CurbyBeaconOptions.SectionName);
        services.AddRandomness(randomnessSection).AddCurbyBeacon(curbySection);
        await using var provider = services.BuildServiceProvider();

        var randomness = provider.GetRequiredService<IOptions<RandomnessOptions>>().Value;
        var curby = provider.GetRequiredService<IOptions<CurbyBeaconOptions>>().Value;

        Assert.Equal(BeaconMode.InitializeOnly, randomness.Mode);
        Assert.Equal(8192, curby.MaxResponseBytes);
    }

    [Fact]
    public async Task AddCurbyBeacon_WithInvalidOptions_FailsTheHostAtStart()
    {
        var settings = new HostApplicationBuilderSettings();
        var builder = Host.CreateEmptyApplicationBuilder(settings);
        builder
            .Services.AddRandomness(options => options.Mode = BeaconMode.Offline)
            .AddCurbyBeacon(options => options.BaseAddress = new Uri("http://api.entwine.me/"));
        using var host = builder.Build();

        var exception = await Assert.ThrowsAsync<OptionsValidationException>(() =>
            host.StartAsync()
        );

        Assert.Contains(
            "RandomnessBeacons:Curby:BaseAddress",
            exception.Message,
            StringComparison.Ordinal
        );
    }

    #endregion

    #region AddCurbyQuantumBeacon Tests

    [Fact]
    public async Task AddCurbyQuantumBeacon_Twice_RegistersOneBeaconNamedCurbyQ()
    {
        var services = new ServiceCollection();
        services.AddRandomness().AddCurbyQuantumBeacon().AddCurbyQuantumBeacon();
        var providerOptions = new ServiceProviderOptions { ValidateOnBuild = true };
        await using var provider = services.BuildServiceProvider(providerOptions);

        var beacons = provider.GetServices<IRandomnessBeacon>();
        var beacon = Assert.Single(beacons);
        var resolved = provider.GetRequiredService<CurbyQuantumBeacon>();
        var status = provider.GetRequiredService<IBeaconStatus>();
        var beaconStatus = Assert.Single(status.Beacons);

        Assert.Equal(CurbyDefaults.QuantumBeaconName, beacon.Name);
        Assert.Same(beacon, resolved);
        Assert.Equal(CurbyDefaults.QuantumBeaconName, beaconStatus.Name);
    }

    [Fact]
    public async Task AddCurbyBeacon_WithTheQuantumBeacon_RegistersBothBeaconsOverOneClient()
    {
        var services = new ServiceCollection();
        services.AddRandomness().AddCurbyBeacon().AddCurbyQuantumBeacon();
        var providerOptions = new ServiceProviderOptions { ValidateOnBuild = true };
        await using var provider = services.BuildServiceProvider(providerOptions);

        var names = provider.GetServices<IRandomnessBeacon>().Select(beacon => beacon.Name);
        var orderedNames = names.Order(StringComparer.Ordinal);

        Assert.Equal([CurbyDefaults.BeaconName, CurbyDefaults.QuantumBeaconName], orderedNames);
        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(TwineApi));
    }

    [Fact]
    public async Task AddCurbyBeacon_WithTheQuantumBeacon_SharesOneChainCache()
    {
        var services = new ServiceCollection();
        services.AddRandomness().AddCurbyBeacon().AddCurbyQuantumBeacon();
        var providerOptions = new ServiceProviderOptions { ValidateOnBuild = true };
        await using var provider = services.BuildServiceProvider(providerOptions);

        var chains = provider.GetRequiredService<TwineChainCache>();

        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(TwineChainCache));
        var again = provider.GetRequiredService<TwineChainCache>();
        Assert.Same(chains, again);
    }

    [Fact]
    public void AddCurbyQuantumBeacon_AfterTwineApiIsRegistered_RegistersTheChainCache()
    {
        var services = new ServiceCollection();
        services.AddSingleton<TwineApi>();
        services.AddRandomness().AddCurbyQuantumBeacon();

        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(TwineChainCache));
    }

    [Fact]
    public async Task AddCurbyQuantumBeacon_WithConfiguration_BindsTheSection()
    {
        var chainSetting = KeyValuePair.Create(
            "QuantumChainId",
            (string?)CurbyDefaults.QuantumChainId
        );
        var maxBytesSetting = KeyValuePair.Create("MaxResponseBytes", (string?)"8192");
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection([chainSetting, maxBytesSetting])
            .Build();
        var services = new ServiceCollection();
        services.AddRandomness().AddCurbyQuantumBeacon(configuration);
        await using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<CurbyBeaconOptions>>().Value;

        Assert.Equal(CurbyDefaults.QuantumChainId, options.QuantumChainId);
        Assert.Equal(8192, options.MaxResponseBytes);
    }

    [Fact]
    public async Task AddCurbyQuantumBeacon_ByDefault_AllowsThirtyMinuteOldPulses()
    {
        var services = new ServiceCollection();
        services.AddRandomness().AddCurbyBeacon().AddCurbyQuantumBeacon();
        await using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<RandomnessOptions>>().Value;

        var limit = Assert.Single(options.MaxPulseAgeByBeacon);
        var expectedLimit = TimeSpan.FromMinutes(30);
        Assert.Equal(CurbyDefaults.QuantumBeaconName, limit.Key);
        Assert.Equal(expectedLimit, limit.Value);
        Assert.DoesNotContain(CurbyDefaults.BeaconName, options.MaxPulseAgeByBeacon.Keys);
    }

    [Fact]
    public async Task AddCurbyQuantumBeacon_WithHostLimit_KeepsIt()
    {
        var services = new ServiceCollection();
        var hostLimit = TimeSpan.FromMinutes(45);
        services
            .AddRandomness(options =>
                options.MaxPulseAgeByBeacon[CurbyDefaults.QuantumBeaconName] = hostLimit
            )
            .AddCurbyQuantumBeacon();
        await using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<RandomnessOptions>>().Value;

        var limit = options.MaxPulseAgeByBeacon[CurbyDefaults.QuantumBeaconName];
        Assert.Equal(hostLimit, limit);
    }

    [Fact]
    public async Task AddCurbyQuantumBeacon_WithLongerMaxPulseAge_AddsNoLimit()
    {
        var services = new ServiceCollection();
        var hostMaxAge = TimeSpan.FromHours(1);
        services.AddRandomness(options => options.MaxPulseAge = hostMaxAge).AddCurbyQuantumBeacon();
        await using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<RandomnessOptions>>().Value;

        Assert.Empty(options.MaxPulseAgeByBeacon);
    }

    [Fact]
    public async Task AddCurbyQuantumBeacon_WithMaxPulseAgeOfThirtyMinutes_AddsNoLimit()
    {
        var services = new ServiceCollection();
        var hostMaxAge = TimeSpan.FromMinutes(30);
        services.AddRandomness(options => options.MaxPulseAge = hostMaxAge).AddCurbyQuantumBeacon();
        await using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<RandomnessOptions>>().Value;

        Assert.Empty(options.MaxPulseAgeByBeacon);
    }

    [Fact]
    public async Task AddCurbyQuantumBeacon_WithInvalidQuantumChain_FailsTheHostAtStart()
    {
        var settings = new HostApplicationBuilderSettings();
        var builder = Host.CreateEmptyApplicationBuilder(settings);
        builder
            .Services.AddRandomness(options => options.Mode = BeaconMode.Offline)
            .AddCurbyQuantumBeacon(options => options.QuantumChainId = "not-a-cid");
        using var host = builder.Build();

        var exception = await Assert.ThrowsAsync<OptionsValidationException>(() =>
            host.StartAsync()
        );

        Assert.Contains(
            "RandomnessBeacons:Curby:QuantumChainId",
            exception.Message,
            StringComparison.Ordinal
        );
    }

    [Fact]
    public async Task AddCurbyQuantumBeacon_WithConfigure_AppliesTheOptions()
    {
        var services = new ServiceCollection();
        services.AddRandomness().AddCurbyQuantumBeacon(options => options.MaxResponseBytes = 8192);
        await using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<CurbyBeaconOptions>>().Value;

        Assert.Equal(8192, options.MaxResponseBytes);
    }

    #endregion
}

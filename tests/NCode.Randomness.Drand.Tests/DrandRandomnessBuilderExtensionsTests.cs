// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using NCode.Randomness.Drand.Http;
using NCode.Randomness.Drand.Rounds;
using Polly.CircuitBreaker;

namespace NCode.Randomness.Drand.Tests;

public class DrandRandomnessBuilderExtensionsTests
{
    #region AddDrandBeacon Tests

    [Fact]
    public async Task AddDrandBeacon_Twice_RegistersOneBeaconNamedDrand()
    {
        var services = new ServiceCollection();
        services.AddRandomness().AddDrandBeacon().AddDrandBeacon();
        var providerOptions = new ServiceProviderOptions { ValidateOnBuild = true };
        await using var provider = services.BuildServiceProvider(providerOptions);

        var beacons = provider.GetServices<IRandomnessBeacon>();
        var beacon = Assert.Single(beacons);
        var drandBeacon = provider.GetRequiredService<DrandBeacon>();
        var status = provider.GetRequiredService<IBeaconStatus>();
        var statusBeacon = Assert.Single(status.Beacons);

        Assert.Equal(DrandDefaults.BeaconName, beacon.Name);
        Assert.Same(beacon, drandBeacon);
        Assert.Equal(DrandDefaults.BeaconName, statusBeacon.Name);
    }

    [Fact]
    public async Task AddDrandBeacon_Always_RegistersTheQuicknetChain()
    {
        var services = new ServiceCollection();
        services.AddRandomness().AddDrandBeacon();
        await using var provider = services.BuildServiceProvider();

        var chain = provider.GetRequiredService<DrandChain>();

        Assert.Same(DrandChain.Quicknet, chain);
    }

    [Fact]
    public async Task AddDrandBeacon_Always_RegistersTheNamedClientWithItsResilience()
    {
        using var handler = new CountingHandler();
        var services = new ServiceCollection();
        services.AddRandomness().AddDrandBeacon();
        services
            .AddHttpClient(DrandDefaults.HttpClientName)
            .ConfigurePrimaryHttpMessageHandler(() => handler);
        HttpStandardResilienceOptions? resilience = null;
        services.PostConfigureAll<HttpStandardResilienceOptions>(options =>
        {
            options.Retry.Delay = TimeSpan.Zero;
            resilience = options;
        });
        await using var provider = services.BuildServiceProvider();
        var factory = provider.GetRequiredService<IHttpClientFactory>();
        using var client = factory.CreateClient(DrandDefaults.HttpClientName);
        var address = new Uri("https://beacon.example/");

        using var response = await client.GetAsync(address, CancellationToken.None);

        var expectedAttemptTimeout = TimeSpan.FromSeconds(5);
        var expectedTotalTimeout = TimeSpan.FromSeconds(5);
        var expectedSamplingDuration = TimeSpan.FromSeconds(60);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal(1, handler.Requests);
        Assert.NotNull(resilience);
        Assert.Equal(expectedAttemptTimeout, resilience.AttemptTimeout.Timeout);
        Assert.Equal(expectedTotalTimeout, resilience.TotalRequestTimeout.Timeout);
        Assert.Equal(1, resilience.Retry.MaxRetryAttempts);
        Assert.Equal(expectedSamplingDuration, resilience.CircuitBreaker.SamplingDuration);
    }

    [Fact]
    public async Task AddDrandBeacon_Always_GivesEachRelayACircuitBreakerOfItsOwn()
    {
        using var handler = new CountingHandler();
        var services = new ServiceCollection();
        services.AddRandomness().AddDrandBeacon();
        services
            .AddHttpClient(DrandDefaults.HttpClientName)
            .ConfigurePrimaryHttpMessageHandler(() => handler);
        services.PostConfigureAll<HttpStandardResilienceOptions>(options =>
        {
            options.CircuitBreaker.MinimumThroughput = 2;
            options.CircuitBreaker.FailureRatio = 0.5;
        });
        await using var provider = services.BuildServiceProvider();
        var factory = provider.GetRequiredService<IHttpClientFactory>();
        using var client = factory.CreateClient(DrandDefaults.HttpClientName);
        var first = new Uri("https://relay-1.example/");
        var second = new Uri("https://relay-2.example/");
        using var firstFailure = await client.GetAsync(first, CancellationToken.None);
        using var secondFailure = await client.GetAsync(first, CancellationToken.None);
        await Assert.ThrowsAsync<BrokenCircuitException>(() =>
            client.GetAsync(first, CancellationToken.None)
        );

        using var response = await client.GetAsync(second, CancellationToken.None);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal(3, handler.Requests);
    }

    [Fact]
    public async Task AddDrandBeacon_WithConfigure_AppliesTheOptions()
    {
        var services = new ServiceCollection();
        services.AddRandomness().AddDrandBeacon(options => options.MaxResponseBytes = 4096);
        await using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<DrandBeaconOptions>>();

        Assert.Equal(4096, options.Value.MaxResponseBytes);
    }

    [Fact]
    public async Task AddDrandBeacon_WithConfiguration_BindsTheSection()
    {
        KeyValuePair<string, string?>[] entries =
        [
            KeyValuePair.Create("BaseAddress", (string?)"https://mirror.example/"),
            KeyValuePair.Create("MaxResponseBytes", (string?)"4096"),
        ];
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(entries).Build();
        var services = new ServiceCollection();
        services.AddRandomness().AddDrandBeacon(configuration);
        await using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<DrandBeaconOptions>>().Value;

        Assert.Equal("https://mirror.example/", options.BaseAddress.OriginalString);
        Assert.Equal(4096, options.MaxResponseBytes);
    }

    [Fact]
    public async Task AddDrandBeacon_WithConfiguredMirrors_BindsThemInOrder()
    {
        KeyValuePair<string, string?>[] entries =
        [
            KeyValuePair.Create("Mirrors:0", (string?)"https://relay-1.example/"),
            KeyValuePair.Create("Mirrors:1", (string?)"https://relay-2.example/"),
        ];
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(entries).Build();
        var services = new ServiceCollection();
        services.AddRandomness().AddDrandBeacon(configuration);
        await using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<DrandBeaconOptions>>().Value;

        Assert.NotNull(options.Mirrors);
        var mirrors = options.Mirrors.Select(static mirror => mirror.OriginalString);
        Assert.Equal(["https://relay-1.example/", "https://relay-2.example/"], mirrors);
    }

    [Fact]
    public async Task AddDrandBeacon_WithAnEmptyJsonMirrorsList_BindsNoMirrors()
    {
        var bytes = """{ "Mirrors": [] }"""u8.ToArray();
        using var json = new MemoryStream(bytes);
        var configuration = new ConfigurationBuilder().AddJsonStream(json).Build();
        var services = new ServiceCollection();
        services.AddRandomness().AddDrandBeacon(configuration);
        await using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<DrandBeaconOptions>>().Value;

        Assert.NotNull(options.Mirrors);
        Assert.Empty(options.Mirrors);
    }

    [Fact]
    public async Task AddDrandBeacon_WithoutMirrors_LeavesThemNull()
    {
        KeyValuePair<string, string?>[] entries =
        [
            KeyValuePair.Create("BaseAddress", (string?)"https://relay-1.example/"),
        ];
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(entries).Build();
        var services = new ServiceCollection();
        services.AddRandomness().AddDrandBeacon(configuration);
        await using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<DrandBeaconOptions>>().Value;

        Assert.Null(options.Mirrors);
    }

    [Fact]
    public async Task AddDrandBeacon_WithTheSameSectionTwice_BindsItOnce()
    {
        KeyValuePair<string, string?>[] entries =
        [
            KeyValuePair.Create("Mirrors:0", (string?)"https://relay-1.example/"),
        ];
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(entries).Build();
        var services = new ServiceCollection();
        services.AddRandomness().AddDrandBeacon(configuration).AddDrandBeacon(configuration);
        await using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<DrandBeaconOptions>>().Value;

        Assert.NotNull(options.Mirrors);
        var mirror = Assert.Single(options.Mirrors);
        Assert.Equal("https://relay-1.example/", mirror.OriginalString);
    }

    [Fact]
    public async Task AddDrandBeacon_WithOneConfiguration_BindsBothSectionsStrictly()
    {
        KeyValuePair<string, string?>[] entries =
        [
            KeyValuePair.Create("Randomness:Mode", (string?)"InitializeOnly"),
            KeyValuePair.Create("RandomnessBeacons:Drand:MaxResponseBytes", (string?)"8192"),
        ];
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(entries).Build();
        var randomnessSection = configuration.GetSection(RandomnessOptions.SectionName);
        var drandSection = configuration.GetSection(DrandBeaconOptions.SectionName);
        var services = new ServiceCollection();
        services.AddRandomness(randomnessSection).AddDrandBeacon(drandSection);
        await using var provider = services.BuildServiceProvider();

        var randomness = provider.GetRequiredService<IOptions<RandomnessOptions>>().Value;
        var drand = provider.GetRequiredService<IOptions<DrandBeaconOptions>>().Value;

        Assert.Equal(BeaconMode.InitializeOnly, randomness.Mode);
        Assert.Equal(8192, drand.MaxResponseBytes);
    }

    [Fact]
    public async Task AddDrandBeacon_WithInvalidOptions_FailsTheHostAtStart()
    {
        var settings = new HostApplicationBuilderSettings();
        var builder = Host.CreateEmptyApplicationBuilder(settings);
        builder
            .Services.AddRandomness(options => options.Mode = BeaconMode.Offline)
            .AddDrandBeacon(options => options.BaseAddress = new Uri("http://api.drand.sh/"));
        using var host = builder.Build();

        var exception = await Assert.ThrowsAsync<OptionsValidationException>(() =>
            host.StartAsync()
        );

        Assert.Contains(
            "RandomnessBeacons:Drand:BaseAddress",
            exception.Message,
            StringComparison.Ordinal
        );
    }

    [Fact]
    public async Task AddDrandBeacon_WithAnUnsafeMirror_FailsTheHostAtStart()
    {
        var settings = new HostApplicationBuilderSettings();
        var builder = Host.CreateEmptyApplicationBuilder(settings);
        builder
            .Services.AddRandomness(options => options.Mode = BeaconMode.Offline)
            .AddDrandBeacon(options => options.Mirrors = [new Uri("http://api2.drand.sh/")]);
        using var host = builder.Build();

        var exception = await Assert.ThrowsAsync<OptionsValidationException>(() =>
            host.StartAsync()
        );

        Assert.Contains(
            "RandomnessBeacons:Drand:Mirrors:0",
            exception.Message,
            StringComparison.Ordinal
        );
    }

    [Fact]
    public async Task AddDrandBeacon_WithAnUnknownConfigurationKey_FailsTheHostAtStart()
    {
        KeyValuePair<string, string?>[] entries = [KeyValuePair.Create("Unknown", (string?)"1")];
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(entries).Build();
        var settings = new HostApplicationBuilderSettings();
        var builder = Host.CreateEmptyApplicationBuilder(settings);
        builder
            .Services.AddRandomness(options => options.Mode = BeaconMode.Offline)
            .AddDrandBeacon(configuration);
        using var host = builder.Build();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            host.StartAsync()
        );

        Assert.Contains("Unknown", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AddDrandBeacon_WithNullBuilder_Throws()
    {
        IRandomnessBuilder builder = null!;

        var exception = Assert.Throws<ArgumentNullException>(() => builder.AddDrandBeacon());

        Assert.Equal("builder", exception.ParamName);
    }

    [Fact]
    public void AddDrandBeacon_WithConfigureAndNullBuilder_Throws()
    {
        IRandomnessBuilder builder = null!;
        Action<DrandBeaconOptions> configure = static _ => { };

        var exception = Assert.Throws<ArgumentNullException>(() =>
            builder.AddDrandBeacon(configure)
        );

        Assert.Equal("builder", exception.ParamName);
    }

    [Fact]
    public void AddDrandBeacon_WithConfigurationAndNullBuilder_Throws()
    {
        IRandomnessBuilder builder = null!;
        var configuration = new ConfigurationBuilder().Build();

        var exception = Assert.Throws<ArgumentNullException>(() =>
            builder.AddDrandBeacon(configuration)
        );

        Assert.Equal("builder", exception.ParamName);
    }

    [Fact]
    public void AddDrandBeacon_WithNullConfigure_Throws()
    {
        var services = new ServiceCollection();
        var builder = services.AddRandomness();
        Action<DrandBeaconOptions> configure = null!;

        var exception = Assert.Throws<ArgumentNullException>(() =>
            builder.AddDrandBeacon(configure)
        );

        Assert.Equal("configure", exception.ParamName);
    }

    [Fact]
    public void AddDrandBeacon_WithNullConfiguration_Throws()
    {
        var services = new ServiceCollection();
        var builder = services.AddRandomness();
        IConfiguration configuration = null!;

        var exception = Assert.Throws<ArgumentNullException>(() =>
            builder.AddDrandBeacon(configuration)
        );

        Assert.Equal("configuration", exception.ParamName);
    }

    #endregion

    #region AddDrandDefaultChainBeacon Tests

    [Fact]
    public async Task AddDrandDefaultChainBeacon_Twice_RegistersOneBeaconNamedDrandDefault()
    {
        var services = new ServiceCollection();
        services.AddRandomness().AddDrandDefaultChainBeacon().AddDrandDefaultChainBeacon();
        var providerOptions = new ServiceProviderOptions { ValidateOnBuild = true };
        await using var provider = services.BuildServiceProvider(providerOptions);

        var beacons = provider.GetServices<IRandomnessBeacon>();
        var beacon = Assert.Single(beacons);
        var defaultChainBeacon = provider.GetRequiredService<DrandDefaultChainBeacon>();
        var status = provider.GetRequiredService<IBeaconStatus>();
        var statusBeacon = Assert.Single(status.Beacons);

        Assert.Equal(DrandDefaultChain.BeaconName, beacon.Name);
        Assert.Same(beacon, defaultChainBeacon);
        Assert.Equal(DrandDefaultChain.BeaconName, statusBeacon.Name);
    }

    [Fact]
    public async Task AddDrandDefaultChainBeacon_WithAddDrandBeacon_RegistersBothBeaconsOverSharedServices()
    {
        var services = new ServiceCollection();
        services.AddRandomness().AddDrandBeacon().AddDrandDefaultChainBeacon();
        var providerOptions = new ServiceProviderOptions { ValidateOnBuild = true };
        await using var provider = services.BuildServiceProvider(providerOptions);

        var names = provider.GetServices<IRandomnessBeacon>().Select(static beacon => beacon.Name);
        var apis = services.Where(static descriptor => descriptor.ServiceType == typeof(DrandApi));
        var validators = services.Where(static descriptor =>
            descriptor.ServiceType == typeof(IValidateOptions<DrandBeaconOptions>)
        );

        Assert.Equal([DrandDefaults.BeaconName, DrandDefaultChain.BeaconName], names);
        Assert.Single(apis);
        Assert.Single(validators);
    }

    [Fact]
    public async Task AddDrandDefaultChainBeacon_Always_UsesTheNamedClientWithItsResilience()
    {
        using var handler = new CountingHandler();
        var services = new ServiceCollection();
        services.AddRandomness().AddDrandDefaultChainBeacon();
        services
            .AddHttpClient(DrandDefaults.HttpClientName)
            .ConfigurePrimaryHttpMessageHandler(() => handler);
        HttpStandardResilienceOptions? resilience = null;
        services.PostConfigureAll<HttpStandardResilienceOptions>(options => resilience = options);
        await using var provider = services.BuildServiceProvider();
        var factory = provider.GetRequiredService<IHttpClientFactory>();
        using var client = factory.CreateClient(DrandDefaults.HttpClientName);
        var address = new Uri("https://beacon.example/");

        var expectedTimeout = TimeSpan.FromSeconds(5);
        using var response = await client.GetAsync(address, CancellationToken.None);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal(1, handler.Requests);
        Assert.NotNull(resilience);
        Assert.Equal(expectedTimeout, resilience.AttemptTimeout.Timeout);
    }

    [Fact]
    public async Task AddDrandDefaultChainBeacon_WithConfigure_AppliesTheOptions()
    {
        var services = new ServiceCollection();
        services
            .AddRandomness()
            .AddDrandDefaultChainBeacon(options => options.MaxResponseBytes = 4096);
        await using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<DrandBeaconOptions>>();

        Assert.Equal(4096, options.Value.MaxResponseBytes);
    }

    [Fact]
    public async Task AddDrandDefaultChainBeacon_WithConfiguration_BindsTheSection()
    {
        KeyValuePair<string, string?>[] entries =
        [
            KeyValuePair.Create("BaseAddress", (string?)"https://mirror.example/"),
            KeyValuePair.Create("Mirrors:0", (string?)"https://relay-1.example/"),
        ];
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(entries).Build();
        var services = new ServiceCollection();
        services.AddRandomness().AddDrandDefaultChainBeacon(configuration);
        await using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<DrandBeaconOptions>>().Value;

        Assert.Equal("https://mirror.example/", options.BaseAddress.OriginalString);
        Assert.NotNull(options.Mirrors);
        var mirror = Assert.Single(options.Mirrors);
        Assert.Equal("https://relay-1.example/", mirror.OriginalString);
    }

    [Fact]
    public async Task AddDrandDefaultChainBeacon_WithTheSectionAddDrandBeaconBound_BindsItOnce()
    {
        KeyValuePair<string, string?>[] entries =
        [
            KeyValuePair.Create("Mirrors:0", (string?)"https://relay-1.example/"),
        ];
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(entries).Build();
        var services = new ServiceCollection();
        services
            .AddRandomness()
            .AddDrandBeacon(configuration)
            .AddDrandDefaultChainBeacon(configuration);
        await using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<DrandBeaconOptions>>().Value;

        Assert.NotNull(options.Mirrors);
        var mirror = Assert.Single(options.Mirrors);
        Assert.Equal("https://relay-1.example/", mirror.OriginalString);
    }

    [Fact]
    public async Task AddDrandDefaultChainBeacon_WithAnotherSectionOfThePathAddDrandBeaconBound_BindsItOnce()
    {
        KeyValuePair<string, string?>[] entries =
        [
            KeyValuePair.Create(
                "RandomnessBeacons:Drand:Mirrors:0",
                (string?)"https://relay-1.example/"
            ),
        ];
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(entries).Build();
        var drandSection = configuration.GetSection(DrandBeaconOptions.SectionName);
        var defaultChainSection = configuration.GetSection(DrandBeaconOptions.SectionName);
        var services = new ServiceCollection();
        services
            .AddRandomness()
            .AddDrandBeacon(drandSection)
            .AddDrandDefaultChainBeacon(defaultChainSection);
        await using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<DrandBeaconOptions>>().Value;

        Assert.NotSame(drandSection, defaultChainSection);
        Assert.NotNull(options.Mirrors);
        var mirror = Assert.Single(options.Mirrors);
        Assert.Equal("https://relay-1.example/", mirror.OriginalString);
    }

    [Fact]
    public async Task AddDrandDefaultChainBeacon_WithThePathAddDrandBeaconBoundInOtherCase_BindsItOnce()
    {
        const string lowerCasePath = "randomnessbeacons:drand";
        KeyValuePair<string, string?>[] entries =
        [
            KeyValuePair.Create(
                "RandomnessBeacons:Drand:Mirrors:0",
                (string?)"https://relay-1.example/"
            ),
        ];
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(entries).Build();
        var drandSection = configuration.GetSection(DrandBeaconOptions.SectionName);
        var defaultChainSection = configuration.GetSection(lowerCasePath);
        var services = new ServiceCollection();
        services
            .AddRandomness()
            .AddDrandBeacon(drandSection)
            .AddDrandDefaultChainBeacon(defaultChainSection);
        await using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<DrandBeaconOptions>>().Value;

        Assert.NotNull(options.Mirrors);
        var mirror = Assert.Single(options.Mirrors);
        Assert.Equal("https://relay-1.example/", mirror.OriginalString);
    }

    [Fact]
    public async Task AddDrandDefaultChainBeacon_WithASectionOfAnotherPathThanAddDrandBeacon_BindsBoth()
    {
        KeyValuePair<string, string?>[] entries =
        [
            KeyValuePair.Create("Drand:MaxResponseBytes", (string?)"4096"),
            KeyValuePair.Create("DrandDefault:Mirrors:0", (string?)"https://relay-1.example/"),
        ];
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(entries).Build();
        var drandSection = configuration.GetSection("Drand");
        var defaultChainSection = configuration.GetSection("DrandDefault");
        var services = new ServiceCollection();
        services
            .AddRandomness()
            .AddDrandBeacon(drandSection)
            .AddDrandDefaultChainBeacon(defaultChainSection);
        await using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<DrandBeaconOptions>>().Value;

        Assert.Equal(4096, options.MaxResponseBytes);
        Assert.NotNull(options.Mirrors);
        var mirror = Assert.Single(options.Mirrors);
        Assert.Equal("https://relay-1.example/", mirror.OriginalString);
    }

    [Fact]
    public async Task AddDrandDefaultChainBeacon_WithAnotherConfigurationThanAddDrandBeacon_BindsBoth()
    {
        KeyValuePair<string, string?>[] drandEntries =
        [
            KeyValuePair.Create("MaxResponseBytes", (string?)"4096"),
        ];
        KeyValuePair<string, string?>[] defaultChainEntries =
        [
            KeyValuePair.Create("Mirrors:0", (string?)"https://relay-1.example/"),
        ];
        var drandConfiguration = new ConfigurationBuilder()
            .AddInMemoryCollection(drandEntries)
            .Build();
        var defaultChainConfiguration = new ConfigurationBuilder()
            .AddInMemoryCollection(defaultChainEntries)
            .Build();
        var services = new ServiceCollection();
        services
            .AddRandomness()
            .AddDrandBeacon(drandConfiguration)
            .AddDrandDefaultChainBeacon(defaultChainConfiguration);
        await using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<DrandBeaconOptions>>().Value;

        Assert.Equal(4096, options.MaxResponseBytes);
        Assert.NotNull(options.Mirrors);
        var mirror = Assert.Single(options.Mirrors);
        Assert.Equal("https://relay-1.example/", mirror.OriginalString);
    }

    [Fact]
    public async Task AddDrandDefaultChainBeacon_WithAnUnknownConfigurationKey_FailsTheHostAtStart()
    {
        KeyValuePair<string, string?>[] entries = [KeyValuePair.Create("Unknown", (string?)"1")];
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(entries).Build();
        var settings = new HostApplicationBuilderSettings();
        var builder = Host.CreateEmptyApplicationBuilder(settings);
        builder
            .Services.AddRandomness(options => options.Mode = BeaconMode.Offline)
            .AddDrandDefaultChainBeacon(configuration);
        using var host = builder.Build();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            host.StartAsync()
        );

        Assert.Contains("Unknown", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AddDrandDefaultChainBeacon_WithInvalidOptions_FailsTheHostAtStart()
    {
        var settings = new HostApplicationBuilderSettings();
        var builder = Host.CreateEmptyApplicationBuilder(settings);
        builder
            .Services.AddRandomness(options => options.Mode = BeaconMode.Offline)
            .AddDrandDefaultChainBeacon(options =>
                options.BaseAddress = new Uri("http://api.drand.sh/")
            );
        using var host = builder.Build();

        var exception = await Assert.ThrowsAsync<OptionsValidationException>(() =>
            host.StartAsync()
        );

        Assert.Contains(
            "RandomnessBeacons:Drand:BaseAddress",
            exception.Message,
            StringComparison.Ordinal
        );
    }

    [Fact]
    public void AddDrandDefaultChainBeacon_WithNullBuilder_Throws()
    {
        IRandomnessBuilder builder = null!;

        var exception = Assert.Throws<ArgumentNullException>(() =>
            builder.AddDrandDefaultChainBeacon()
        );

        Assert.Equal("builder", exception.ParamName);
    }

    [Fact]
    public void AddDrandDefaultChainBeacon_WithConfigureAndNullBuilder_Throws()
    {
        IRandomnessBuilder builder = null!;
        Action<DrandBeaconOptions> configure = static _ => { };

        var exception = Assert.Throws<ArgumentNullException>(() =>
            builder.AddDrandDefaultChainBeacon(configure)
        );

        Assert.Equal("builder", exception.ParamName);
    }

    [Fact]
    public void AddDrandDefaultChainBeacon_WithConfigurationAndNullBuilder_Throws()
    {
        IRandomnessBuilder builder = null!;
        var configuration = new ConfigurationBuilder().Build();

        var exception = Assert.Throws<ArgumentNullException>(() =>
            builder.AddDrandDefaultChainBeacon(configuration)
        );

        Assert.Equal("builder", exception.ParamName);
    }

    [Fact]
    public void AddDrandDefaultChainBeacon_WithNullConfigure_Throws()
    {
        var services = new ServiceCollection();
        var builder = services.AddRandomness();
        Action<DrandBeaconOptions> configure = null!;

        var exception = Assert.Throws<ArgumentNullException>(() =>
            builder.AddDrandDefaultChainBeacon(configure)
        );

        Assert.Equal("configure", exception.ParamName);
    }

    [Fact]
    public void AddDrandDefaultChainBeacon_WithNullConfiguration_Throws()
    {
        var services = new ServiceCollection();
        var builder = services.AddRandomness();
        IConfiguration configuration = null!;

        var exception = Assert.Throws<ArgumentNullException>(() =>
            builder.AddDrandDefaultChainBeacon(configuration)
        );

        Assert.Equal("configuration", exception.ParamName);
    }

    #endregion

    /// <summary>
    /// A primary handler that counts its requests and answers each with 503.
    /// </summary>
    private sealed class CountingHandler : HttpMessageHandler
    {
        /// <summary>
        /// Gets the number of requests the handler has received.
        /// </summary>
        public int Requests { get; private set; }

        /// <inheritdoc />
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            Requests++;
            var response = new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
            return Task.FromResult(response);
        }
    }
}

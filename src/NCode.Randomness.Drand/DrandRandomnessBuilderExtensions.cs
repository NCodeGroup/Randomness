// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using NCode.Randomness.Drand.Http;
using NCode.Randomness.Drand.Rounds;
using Polly;

namespace NCode.Randomness.Drand;

/// <summary>
/// Registers the drand beacons: <c>drand</c>, which follows the quicknet chain, and <c>drand-default</c>, which follows
/// drand's default chain.
/// </summary>
/// <seealso href="/guides/add-beacons/"/>
public static class DrandRandomnessBuilderExtensions
{
    extension(IRandomnessBuilder builder)
    {
        /// <summary>
        /// Registers the drand beacon, named <c>drand</c>, with its default options: the quicknet chain served by
        /// <see cref="DrandDefaults.BaseAddress"/>, then by the relays of <see cref="DrandDefaults.Mirrors"/>, verified
        /// against the chain's pinned group public key.
        /// </summary>
        /// <returns>The builder, for chaining.</returns>
        public IRandomnessBuilder AddDrandBeacon()
        {
            ArgumentNullException.ThrowIfNull(builder);
            builder.Services.AddOptions<DrandBeaconOptions>().ValidateOnStart();
            return builder.AddDrandBeaconCore();
        }

        /// <summary>
        /// Registers the drand beacon with options set by <paramref name="configure"/>.
        /// </summary>
        /// <param name="configure">Sets the options.</param>
        /// <returns>The builder, for chaining.</returns>
        public IRandomnessBuilder AddDrandBeacon(Action<DrandBeaconOptions> configure)
        {
            ArgumentNullException.ThrowIfNull(builder);
            ArgumentNullException.ThrowIfNull(configure);
            builder
                .Services.AddOptions<DrandBeaconOptions>()
                .Configure(configure)
                .ValidateOnStart();
            return builder.AddDrandBeaconCore();
        }

        /// <summary>
        /// Registers the drand beacon with options bound from <paramref name="configuration"/>, such as
        /// <c>configuration.GetSection("RandomnessBeacons:Drand")</c>. An unknown key fails the host at start.
        /// </summary>
        /// <param name="configuration">The configuration section to bind.</param>
        /// <returns>The builder, for chaining.</returns>
        public IRandomnessBuilder AddDrandBeacon(IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(builder);
            ArgumentNullException.ThrowIfNull(configuration);
            builder.BindDrandOptions(configuration);
            return builder.AddDrandBeaconCore();
        }

        /// <summary>
        /// Registers the beacon of drand's default chain, named <c>drand-default</c>, with its default options: the
        /// default chain served by <see cref="DrandDefaults.BaseAddress"/>, then by the relays of
        /// <see cref="DrandDefaults.Mirrors"/>, verified against the chain's pinned group public key,
        /// <see cref="DrandDefaultChain.PublicKey"/>. It shares the <c>RandomnessBeacons:Drand</c> settings and the
        /// named client <see cref="DrandDefaults.HttpClientName"/> with the beacon <c>drand</c>.
        /// </summary>
        /// <returns>The builder, for chaining.</returns>
        public IRandomnessBuilder AddDrandDefaultChainBeacon()
        {
            ArgumentNullException.ThrowIfNull(builder);
            builder.Services.AddOptions<DrandBeaconOptions>().ValidateOnStart();
            return builder.AddDrandDefaultChainBeaconCore();
        }

        /// <summary>
        /// Registers the beacon of drand's default chain with options set by <paramref name="configure"/>, which it
        /// shares with the beacon <c>drand</c>.
        /// </summary>
        /// <param name="configure">Sets the options.</param>
        /// <returns>The builder, for chaining.</returns>
        public IRandomnessBuilder AddDrandDefaultChainBeacon(Action<DrandBeaconOptions> configure)
        {
            ArgumentNullException.ThrowIfNull(builder);
            ArgumentNullException.ThrowIfNull(configure);
            builder
                .Services.AddOptions<DrandBeaconOptions>()
                .Configure(configure)
                .ValidateOnStart();
            return builder.AddDrandDefaultChainBeaconCore();
        }

        /// <summary>
        /// Registers the beacon of drand's default chain with options bound from <paramref name="configuration"/>,
        /// such as <c>configuration.GetSection("RandomnessBeacons:Drand")</c>, which it shares with the beacon
        /// <c>drand</c>: registering both with sections at one path, even from two <c>GetSection</c> calls, binds it
        /// once. An unknown key fails the host at start.
        /// </summary>
        /// <param name="configuration">The configuration section to bind.</param>
        /// <returns>The builder, for chaining.</returns>
        public IRandomnessBuilder AddDrandDefaultChainBeacon(IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(builder);
            ArgumentNullException.ThrowIfNull(configuration);
            builder.BindDrandOptions(configuration);
            return builder.AddDrandDefaultChainBeaconCore();
        }

        /// <summary>
        /// Registers the shared services, the pinned quicknet chain and the drand beacon. Registering it again changes
        /// nothing.
        /// </summary>
        /// <returns>The builder, for chaining.</returns>
        private IRandomnessBuilder AddDrandBeaconCore()
        {
            builder.AddDrandServices();
            var services = builder.Services;
            services.TryAddSingleton(DrandChain.Quicknet);
            services.TryAddSingleton<DrandBeacon>();
            var beacon = ServiceDescriptor.Singleton<IRandomnessBeacon, DrandBeacon>(provider =>
                provider.GetRequiredService<DrandBeacon>()
            );
            services.TryAddEnumerable(beacon);
            return builder;
        }

        /// <summary>
        /// Registers the shared services and the beacon of drand's default chain. Registering it again changes nothing.
        /// </summary>
        /// <returns>The builder, for chaining.</returns>
        private IRandomnessBuilder AddDrandDefaultChainBeaconCore()
        {
            builder.AddDrandServices();
            var services = builder.Services;
            services.TryAddSingleton<DrandDefaultChainBeacon>();
            var beacon = ServiceDescriptor.Singleton<IRandomnessBeacon, DrandDefaultChainBeacon>(
                provider => provider.GetRequiredService<DrandDefaultChainBeacon>()
            );
            services.TryAddEnumerable(beacon);
            return builder;
        }

        /// <summary>
        /// Registers the services both drand beacons share: the options validator, and the drand API client with its
        /// HTTP client and resilience policy. Registering it again changes nothing.
        /// </summary>
        private void AddDrandServices()
        {
            var services = builder.Services;
            var validator = ServiceDescriptor.Singleton<
                IValidateOptions<DrandBeaconOptions>,
                DrandBeaconOptionsValidator
            >();
            services.TryAddEnumerable(validator);
            var registered = services.Any(descriptor => descriptor.ServiceType == typeof(DrandApi));
            services.TryAddSingleton<DrandApi>();
            if (registered)
            {
                return;
            }

            services
                .AddHttpClient(DrandDefaults.HttpClientName)
                .ConfigurePrimaryHttpMessageHandler(static () =>
                    new SocketsHttpHandler
                    {
                        AllowAutoRedirect = false,
                        AutomaticDecompression = DecompressionMethods.All,
                        PooledConnectionLifetime = TimeSpan.FromMinutes(5),
                    }
                )
                .AddStandardResilienceHandler(ConfigureResilience)
                .SelectPipelineByAuthority();
        }

        /// <summary>
        /// Binds the options from <paramref name="configuration"/>, strictly, unless a registration already bound a
        /// section at the same path, or the same configuration when it is not a section.
        /// </summary>
        /// <param name="configuration">The configuration section to bind.</param>
        private void BindDrandOptions(IConfiguration configuration)
        {
            // The binder appends a list's items to the ones it holds, so binding the section once per registration,
            // as registering both beacons with it would, would list each mirror twice. Each GetSection call returns a
            // new instance, so a section is known by its path. The record lives in the service collection, which
            // every registration reads, rather than in a static, so one host's registrations never mark another's.
            var services = builder.Services;
            var binding = services
                .Where(static descriptor => descriptor.ServiceType == typeof(DrandOptionsBinding))
                .Select(static descriptor => descriptor.ImplementationInstance)
                .OfType<DrandOptionsBinding>()
                .FirstOrDefault();
            if (binding is null)
            {
                binding = new DrandOptionsBinding();
                services.TryAddSingleton(binding);
            }

            var added = configuration is IConfigurationSection section
                ? binding.SectionPaths.Add(section.Path)
                : binding.Configurations.Add(configuration);
            if (!added)
            {
                return;
            }

            services
                .AddOptions<DrandBeaconOptions>()
                .Bind(configuration, binder => binder.ErrorOnUnknownConfiguration = true)
                .ValidateOnStart();
        }
    }

    /// <summary>
    /// Sets the named client's resilience: one attempt per relay, with a 5 s attempt timeout and a 5 s total timeout,
    /// and a 60 s circuit-breaker sampling window. The retry strategy handles no outcome, since its attempts can't be
    /// set to 0: the beacon's next relay is the retry, so four relays that hang take 20 s, within the collector's
    /// 30 s fetch timeout.
    /// </summary>
    /// <param name="options">The resilience options of the named client.</param>
    // Unlike CurbyRandomnessBuilderExtensions and NistRandomnessBuilderExtensions, whose copies retry within one
    // address, the drand client fails over between relays instead, as ADR-1021 decides.
    private static void ConfigureResilience(HttpStandardResilienceOptions options)
    {
        options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(5);
        options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(5);
        options.Retry.MaxRetryAttempts = 1;
        options.Retry.ShouldHandle = static _ => PredicateResult.False();
        options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(60);
    }
}

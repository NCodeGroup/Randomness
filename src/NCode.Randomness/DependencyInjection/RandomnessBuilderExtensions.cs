// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace NCode.Randomness;

/// <summary>
/// Registers randomness beacons.
/// </summary>
/// <seealso href="/guides/add-beacons/"/>
public static class RandomnessBuilderExtensions
{
    extension(IRandomnessBuilder builder)
    {
        /// <summary>
        /// Registers <typeparamref name="TBeacon"/> as a singleton beacon. Each beacon class registers once; its
        /// <see cref="IRandomnessBeacon.Name"/> must be unique among the registered beacons. An application that
        /// trims or compiles ahead of time keeps the public constructors of <typeparamref name="TBeacon"/>, which the
        /// container calls.
        /// </summary>
        /// <typeparam name="TBeacon">The beacon adapter.</typeparam>
        /// <returns>The builder, for chaining.</returns>
        public IRandomnessBuilder AddBeacon<
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TBeacon
        >()
            where TBeacon : class, IRandomnessBeacon
        {
            ArgumentNullException.ThrowIfNull(builder);
            var descriptor = ServiceDescriptor.Singleton<IRandomnessBeacon, TBeacon>();
            builder.Services.TryAddEnumerable(descriptor);
            return builder;
        }
    }
}

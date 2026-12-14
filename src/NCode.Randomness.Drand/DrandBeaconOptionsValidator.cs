// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Options;

namespace NCode.Randomness.Drand;

/// <summary>
/// Validates <see cref="DrandBeaconOptions"/> when the host starts, naming each bad setting by its configuration key.
/// </summary>
internal sealed class DrandBeaconOptionsValidator : IValidateOptions<DrandBeaconOptions>
{
    /// <summary>
    /// The configuration section, followed by its key separator, that every failure message names.
    /// </summary>
    private const string Prefix = DrandBeaconOptions.SectionName + ":";

    /// <summary>
    /// The fewest bytes, 1024, that the response size limit may allow.
    /// </summary>
    private const int MinResponseBytes = 1024;

    /// <summary>
    /// The rule a relay's address breaks, which follows the key that names it in a failure message.
    /// </summary>
    private const string AddressRule =
        " must be an absolute https URL ending in '/', with no user info, query or fragment.";

    /// <summary>
    /// Returns whether <paramref name="address"/> can be a relay's base address: an absolute <c>https</c> URL ending in
    /// <c>/</c>, with no user info, query or fragment.
    /// </summary>
    /// <param name="address">The address to check.</param>
    /// <returns><see langword="true"/> when the address is safe to ask; otherwise <see langword="false"/>.</returns>
    // The rule is copied on purpose from CurbyBeaconOptionsValidator in NCode.Randomness.Curby, as
    // NistBeaconOptionsValidator in NCode.Randomness.Nist copies it: a fix to one copy belongs in the others.
    private static bool IsRelayAddress(Uri? address) =>
        address is not null
        && address.IsAbsoluteUri
        && address.Scheme == Uri.UriSchemeHttps
        && address.AbsolutePath.EndsWith('/')
        && address.UserInfo.Length == 0
        && address.Query.Length == 0
        && address.Fragment.Length == 0;

    /// <inheritdoc/>
    public ValidateOptionsResult Validate(string? name, DrandBeaconOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var failures = new List<string>();
        if (!IsRelayAddress(options.BaseAddress))
        {
            failures.Add($"{Prefix}{nameof(options.BaseAddress)}{AddressRule}");
        }

        var mirrors = options.Mirrors ?? [];
        for (var index = 0; index < mirrors.Length; index++)
        {
            if (!IsRelayAddress(mirrors[index]))
            {
                failures.Add($"{Prefix}{nameof(options.Mirrors)}:{index}{AddressRule}");
            }
        }

        if (options.MaxResponseBytes < MinResponseBytes)
        {
            failures.Add(
                $"{Prefix}{nameof(options.MaxResponseBytes)} must be at least {MinResponseBytes}."
            );
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}

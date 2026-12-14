// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;

namespace NCode.Randomness.Drand.Rounds;

/// <summary>
/// The signature scheme of a drand chain: how long a round's signature is, and how it verifies against the chain's
/// pinned group public key. It words the refusals every scheme shares, so a refusal reads the same on every chain.
/// </summary>
internal abstract class DrandScheme
{
    /// <summary>
    /// Creates the exception that refuses a round whose signature is the identity of the scheme's group.
    /// </summary>
    /// <param name="round">The round number.</param>
    /// <returns>The exception to throw.</returns>
    protected static DrandFormatException SignatureIsIdentity(long round) =>
        new($"The signature of round {round} is the identity.");

    /// <summary>
    /// Creates the exception that refuses a round whose signature does not verify against the chain's pinned group
    /// public key.
    /// </summary>
    /// <param name="round">The round number.</param>
    /// <returns>The exception to throw.</returns>
    protected static DrandFormatException SignatureDoesNotVerify(long round) =>
        new($"The BLS signature of round {round} does not verify.");

    /// <summary>
    /// Gets the number of bytes in a round's signature: a compressed point of the group the scheme signs in.
    /// </summary>
    public abstract int SignatureLength { get; }

    /// <summary>
    /// Verifies a round's signature against the chain's pinned group public key.
    /// </summary>
    /// <param name="json">The round document, which holds any member the scheme signs besides the round number.</param>
    /// <param name="round">The round number.</param>
    /// <param name="signature">The signature, <see cref="SignatureLength"/> bytes.</param>
    /// <exception cref="DrandFormatException">
    /// A member the scheme signs is malformed, or the signature is not a point of the scheme's group other than the
    /// identity, or it does not verify.
    /// </exception>
    public abstract void Verify(JsonElement json, long round, ReadOnlySpan<byte> signature);
}

// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Security.Cryptography;
using System.Text.Json;
using NCode.Randomness.Drand.Bls;
using Neo.Cryptography.BLS12_381;

namespace NCode.Randomness.Drand.Rounds;

/// <summary>
/// The scheme <c>bls-unchained-g1-rfc9380</c> of the quicknet chain: each round's signature is a point of G1 over the
/// SHA-256 of the round number, and the group public key is a point of G2.
/// </summary>
/// <param name="publicKey">The group public key every round is verified against.</param>
internal sealed class UnchainedG1Scheme(G2Affine publicKey) : DrandScheme
{
    /// <summary>
    /// The number of bytes, 48, in a signature: a compressed point of G1.
    /// </summary>
    private const int Length = 48;

    /// <summary>
    /// Gets the group public key every round is verified against.
    /// </summary>
    public G2Affine PublicKey { get; } = publicKey;

    /// <inheritdoc/>
    public override int SignatureLength => Length;

    /// <summary>
    /// Verifies a round's signature: it must be a point of G1 other than the identity, and <c>e(signature, g2)</c>
    /// must equal <c>e(H(message), key)</c>, where the message is <see cref="DrandRound.MessageOf"/> of the round.
    /// </summary>
    /// <param name="json">The round document; the scheme signs no member of it besides the round number.</param>
    /// <param name="round">The round number.</param>
    /// <param name="signature">The 48-byte signature.</param>
    /// <exception cref="DrandFormatException">
    /// The signature is not a point of G1, is the identity, or does not verify.
    /// </exception>
    public override void Verify(JsonElement json, long round, byte[] signature)
    {
        G1Affine point;
        try
        {
            point = G1Affine.FromCompressed(signature);
        }
        // The library throws FormatException for a point outside G1 and ArithmeticException for an x coordinate
        // with no point on the curve.
        catch (Exception exception) when (exception is FormatException or ArithmeticException)
        {
            throw new DrandFormatException(
                $"The signature of round {round} is not a point of G1.",
                exception
            );
        }

        if (point.IsIdentity)
        {
            throw new DrandFormatException($"The signature of round {round} is the identity.");
        }

        var key = PublicKey;
        Span<byte> message = stackalloc byte[SHA256.HashSizeInBytes];
        DrandRound.MessageOf(round, message);
        var hashed = G1HashToCurve.Hash(message, DrandRound.Domain);
        var generator = G2Affine.Generator;
        if (Bls12.Pairing(in point, in generator) != Bls12.Pairing(in hashed, in key))
        {
            throw new DrandFormatException($"The BLS signature of round {round} does not verify.");
        }
    }
}

// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using NCode.Randomness.Drand.Bls;
using Neo.Cryptography.BLS12_381;

namespace NCode.Randomness.Drand.Rounds;

/// <summary>
/// The scheme <c>pedersen-bls-chained</c> of drand's default chain: each round's signature is a point of G2 over the
/// SHA-256 of the previous round's signature followed by the round number, and the group public key is a point of G1.
/// The round document carries the previous signature as <c>previous_signature</c>; for round 1 it is the chain's
/// 32-byte group hash.
/// </summary>
/// <param name="publicKey">The group public key every round is verified against.</param>
internal class ChainedG2Scheme(G1Affine publicKey) : DrandScheme
{
    /// <summary>
    /// The number of bytes, 96, in a signature: a compressed point of G2.
    /// </summary>
    private const int Length = 96;

    /// <summary>
    /// The number of bytes, 32, in round 1's previous signature: the chain's group hash.
    /// </summary>
    private const int GroupHashLength = 32;

    /// <summary>
    /// Gets the domain separation tag of the scheme: RFC 9380 hash-to-curve for G2 with SHA-256, as the BLS signature
    /// ciphersuite names it.
    /// </summary>
    internal static ReadOnlySpan<byte> Domain => "BLS_SIG_BLS12381G2_XMD:SHA-256_SSWU_RO_NUL_"u8;

    /// <summary>
    /// Writes the message the group signs for a round: the SHA-256 of the previous signature followed by the round
    /// number as 8 big-endian bytes.
    /// </summary>
    /// <param name="previousSignature">The previous round's signature, or for round 1 the chain's group hash.</param>
    /// <param name="round">The round number.</param>
    /// <param name="destination">Receives the 32-byte message.</param>
    internal static void MessageOf(
        ReadOnlySpan<byte> previousSignature,
        long round,
        Span<byte> destination
    )
    {
        Span<byte> bytes = stackalloc byte[sizeof(long)];
        BinaryPrimitives.WriteInt64BigEndian(bytes, round);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData(previousSignature);
        hash.AppendData(bytes);
        hash.GetHashAndReset(destination);
    }

    /// <summary>
    /// Gets the group public key every round is verified against.
    /// </summary>
    public G1Affine PublicKey { get; } = publicKey;

    /// <inheritdoc/>
    public override int SignatureLength => Length;

    /// <summary>
    /// Verifies a round's signature: its <c>previous_signature</c> must be 96 bytes of hexadecimal, or 32 for round 1,
    /// the signature must be a point of G2 other than the identity, and <c>e(g1, signature)</c> must equal
    /// <c>e(key, H(message))</c>, where the message is <see cref="MessageOf"/> of the previous signature and the round.
    /// </summary>
    /// <param name="json">The round document, which holds the previous signature.</param>
    /// <param name="round">The round number.</param>
    /// <param name="signature">The 96-byte signature.</param>
    /// <exception cref="DrandFormatException">
    /// The previous signature is missing or malformed, or the signature is not a point of G2 other than the identity,
    /// or it does not verify.
    /// </exception>
    public override void Verify(JsonElement json, long round, ReadOnlySpan<byte> signature)
    {
        Span<byte> previousBuffer = stackalloc byte[Length];
        var previous = ReadPreviousSignature(json, round, previousBuffer);

        G2Affine point;
        try
        {
            point = G2Affine.FromCompressed(signature);
        }
        // The library throws FormatException for a point outside G2 and ArithmeticException for an x coordinate
        // with no point on the curve, as the identity's encoding has: its x of zero has none. No point the library
        // decodes is the identity, so the scheme checks for none; were a later version to decode it, the pairing
        // would still refuse it, since e(g1, identity) is one and e(key, H(message)) is not.
        catch (Exception exception) when (exception is FormatException or ArithmeticException)
        {
            throw new DrandFormatException(
                $"The signature of round {round} is not a point of G2.",
                exception
            );
        }

        var key = PublicKey;
        Span<byte> message = stackalloc byte[SHA256.HashSizeInBytes];
        MessageOf(previous, round, message);
        var hashed = G2HashToCurve.Hash(message, Domain);
        var generator = G1Affine.Generator;
        if (Bls12.Pairing(in generator, in point) != Bls12.Pairing(in key, in hashed))
        {
            throw SignatureDoesNotVerify(round);
        }
    }

    /// <summary>
    /// Reads the previous signature of a document into a caller's buffer: 96 bytes of hexadecimal, or for round 1 the
    /// 32 of the group hash. The previous signature is public and hashed once, so it lives on the caller's stack.
    /// </summary>
    /// <param name="json">The round document.</param>
    /// <param name="round">The round number.</param>
    /// <param name="destination">Receives the previous signature: at least 96 bytes.</param>
    /// <returns>The part of <paramref name="destination"/> that holds the previous signature.</returns>
    /// <exception cref="DrandFormatException">
    /// The <c>previous_signature</c> member is missing or not the expected bytes of hexadecimal.
    /// </exception>
    private static ReadOnlySpan<byte> ReadPreviousSignature(
        JsonElement json,
        long round,
        Span<byte> destination
    )
    {
        if (!json.TryGetProperty("previous_signature", out var member))
        {
            throw new DrandFormatException("The drand member 'previous_signature' is missing.");
        }

        var length = round == 1 ? GroupHashLength : Length;
        var previous = destination[..length];
        var text = member.ValueKind == JsonValueKind.String ? member.GetString() : null;
        if (!DrandRound.TryReadHex(text, previous))
        {
            throw new DrandFormatException(
                $"The drand member 'previous_signature' of round {round} is not {length} bytes of hexadecimal."
            );
        }

        return previous;
    }
}

// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Security.Cryptography;
using NCode.Randomness.Drand.Bls;
using NCode.Randomness.Drand.Rounds;
using Neo.Cryptography.BLS12_381;

namespace NCode.Randomness.Drand.Tests.TestDrand;

/// <summary>
/// Drand chains whose secret key the tests know, so they can sign rounds the pinned keys would never sign: one of the
/// quicknet chain's scheme and one of the default chain's.
/// </summary>
internal static class DrandTestChain
{
    public static Scalar SecretKey { get; } = new(0x1234_5678_9abc_def0UL);

    public static DrandChain Chain { get; } = CreateChain();

    public static DrandChain ChainedChain { get; } = CreateChainedChain();

    private static DrandChain CreateChain()
    {
        var publicKey = new G2Affine(G2Affine.Generator * SecretKey);
        var scheme = new UnchainedG1Scheme(publicKey);
        var hash = new string('0', 64);
        return new DrandChain(
            DrandDefaults.BeaconName,
            hash,
            scheme,
            DrandDefaults.GenesisTime,
            DrandDefaults.Period
        );
    }

    private static DrandChain CreateChainedChain()
    {
        var publicKey = new G1Affine(G1Affine.Generator * SecretKey);
        var scheme = new ChainedG2Scheme(publicKey);
        var hash = new string('1', 64);
        return new DrandChain(
            DrandDefaultChain.BeaconName,
            hash,
            scheme,
            DrandDefaultChain.GenesisTime,
            DrandDefaultChain.Period
        );
    }

    public static byte[] Sign(long round)
    {
        Span<byte> message = stackalloc byte[SHA256.HashSizeInBytes];
        DrandRound.MessageOf(round, message);
        var hashed = G1HashToCurve.Hash(message, DrandRound.Domain);
        var point = new G1Affine(hashed * SecretKey);
        return point.ToCompressed();
    }

    public static string Json(long round)
    {
        var signature = Sign(round);
        var randomness = SHA256.HashData(signature);
        var randomnessHex = Convert.ToHexStringLower(randomness);
        var signatureHex = Convert.ToHexStringLower(signature);
        return string.Create(
            CultureInfo.InvariantCulture,
            $$"""{"round":{{round}},"randomness":"{{randomnessHex}}","signature":"{{signatureHex}}"}"""
        );
    }

    public static byte[] SignChained(long round, ReadOnlySpan<byte> previousSignature)
    {
        Span<byte> message = stackalloc byte[SHA256.HashSizeInBytes];
        ChainedG2Scheme.MessageOf(previousSignature, round, message);
        var hashed = G2HashToCurve.Hash(message, ChainedG2Scheme.Domain);
        var point = new G2Affine(hashed * SecretKey);
        return point.ToCompressed();
    }

    public static string ChainedJson(long round, byte[] previousSignature)
    {
        var signature = SignChained(round, previousSignature);
        var randomness = SHA256.HashData(signature);
        var randomnessHex = Convert.ToHexStringLower(randomness);
        var hex = Convert.ToHexStringLower(signature);
        var previousHex = Convert.ToHexStringLower(previousSignature);
        return string.Create(
            CultureInfo.InvariantCulture,
            $$"""{"round":{{round}},"randomness":"{{randomnessHex}}","signature":"{{hex}}","previous_signature":"{{previousHex}}"}"""
        );
    }
}

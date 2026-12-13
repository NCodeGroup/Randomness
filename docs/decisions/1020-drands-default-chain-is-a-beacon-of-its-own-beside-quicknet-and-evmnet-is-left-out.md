# 1020. drand's default chain is a beacon of its own beside quicknet, and evmnet is left out

- **Status:** Accepted
- **Date:** 2026-12-13
- **Deciders:** NCode Group maintainers
- **Amends:** 1010, 1013

## Context

[ADR-1010](1010-drand-rounds-are-verified-against-the-pinned-quicknet-key-with-a-managed-bls12-381-library.md) has the
drand adapter follow quicknet only, and
[ADR-1013](1013-supplied-beacon-documents-are-verified-offline-by-each-beacons-own-checks.md) has `DrandRoundVerifier`
pin quicknet alone. drand's relays serve three chains, and drand's Go and JavaScript clients verify all three (read
from `https://api.drand.sh/chains` and each chain's `/info` on 2026-12-13):

- **quicknet**, `52db9ba7…4e971`: scheme `bls-unchained-g1-rfc9380`, a round every 3 seconds, as ADR-1010 describes.
- **default**, `8990e7a9…51b2ce`: scheme `pedersen-bls-chained`, a round every 30 seconds, genesis 1595431050, beacon
  ID `default`. Its group public key is a G1 point, and each signature a G2 point over
  `SHA-256(previous_signature ‖ round as 8-byte big-endian)`, hashed to G2 by RFC 9380
  `BLS12381G2_XMD:SHA-256_SSWU_RO_` with the tag `BLS_SIG_BLS12381G2_XMD:SHA-256_SSWU_RO_NUL_` (drand's
  `crypto/schemes.go`). Each round's document carries its `previous_signature`: the previous round's 96-byte
  signature, or for round 1 the chain's 32-byte group hash.
- **evmnet**, `04f1e906…6ec8c3`: scheme `bls-bn254-unchained-on-g1`, a round every 3 seconds, on the BN254 curve. Each
  signature is a G1 point over `Keccak-256(round)`, hashed with the tag `BLS_SIG_BN254G1_XMD:KECCAK-256_SVDW_RO_NUL_`
  (drand's JavaScript client, `lib/beacon-verification.ts`). `https://drand.cloudflare.com/` doesn't serve it.

`Neo.Cryptography.BLS12_381`, which ADR-1010 chose, has the G2 arithmetic, `Fp2.Sqrt` and
`G2Projective.ClearCofactor`, but no hash to curve (its public types, read 2026-12-13). .NET has no BN254 pairing and
no Keccak-256, whose padding differs from SHA3-256's. On NuGet (searched 2026-12-13), `Nethermind.MclBindings` binds
the native mcl library; `Nethereum.ZkProofsVerifier` checks Groth16 proofs with a managed BN128 pairing and depends on
the Nethereum signer and Newtonsoft.Json; and `Bn254.Net` has one release, from 2024-09-30, whose metadata names no
license and no project.

A published draw names its beacon and round ([draws.md](../draws.md)), so a beacon's name has to keep meaning one
chain.

## Decision

The adapter verifies quicknet and the default chain, each as a beacon of its own, against keys pinned in the package.
It leaves evmnet out.

- **One beacon per chain.** Quicknet stays the beacon `drand`, which `AddDrandBeacon()` registers, as it is. The
  default chain is the beacon `drand-default`, named for its beacon ID, which `AddDrandDefaultChainBeacon()`
  registers, as `AddCurbyQuantumBeacon()` registers `curby-q` beside `curby`. Both read the `RandomnessBeacons:Drand`
  settings and use the named client `DrandDefaults.HttpClientName`, since the same relays serve both chains. A pulse's
  `Beacon` is its chain's beacon name, and its `Chain` the chain hash.
- **Chains are constants.** Each chain's hash, group public key, genesis time and period are constants of the package,
  as quicknet's are in `DrandDefaults`; the default chain's are in a public static class `DrandDefaultChain`, with
  `BeaconName`, `ChainHash`, `PublicKey`, `GenesisTime` and `Period`. No setting pins a chain, and the adapter fetches
  no info document. Another chain, such as a successor to quicknet, comes in a release.
- **The default chain's check.** A round verifies when its signature decodes as a point of G2's subgroup other than
  the identity, its `previous_signature` is the hex of 96 bytes, or of 32 for round 1, and
  `e(g1, sig) == e(key, H(SHA-256(previous_signature ‖ round as 8-byte big-endian)))`, where H is RFC 9380
  `BLS12381G2_XMD:SHA-256_SSWU_RO_` with the tag `BLS_SIG_BLS12381G2_XMD:SHA-256_SSWU_RO_NUL_`. The adapter carries
  the hash to G2 as it carries the hash to G1: `expand_message_xmd` with SHA-256, two elements of Fp2, the simplified
  SWU map on the 3-isogenous curve, the 3-isogeny, and the library's cofactor clearing, pinned to the RFC 9380 vectors
  for that suite (J.10.1) and to rounds drand served. The randomness is the SHA-256 of the signature, the `Id` the
  signature in lowercase hex, and the timestamp the genesis plus (round − 1) × 30 seconds, as for quicknet. The beacon
  doesn't fetch the previous round: the signature binds the round to its `previous_signature`, and only the network's
  key can make it.
- **The offline verifier learns the chain from its hash.** `DrandRoundVerifier` has a constructor that takes a chain
  hash, the `Chain` of a published pulse, and pins that chain when the package has it, or throws `ArgumentException`.
  Its parameterless constructor pins quicknet, as it does.
- **evmnet is left out** until .NET has a maintained, managed BN254 library with a pairing that the adapter can put on
  its trust path.

## Options considered

- **One beacon with a chain setting.** The setting would change which chain `drand` round N names, so a published
  draw's beacon and round would no longer name one pulse, and a host couldn't read both chains.
- **Chains pinned in settings.** A host could follow another chain without a release, but the trust anchor would then
  be configuration rather than the package, which ADR-1003, ADR-1009 and ADR-1010 pin it in, and a chain whose scheme
  the adapter lacks would still need a release.
- **Fetch each chain's info document.** The server would supply the key every round is checked against.
- **Check the default chain's link to the previous round.** Each fetch would read two rounds, to check what the
  signature already binds.
- **evmnet through `Nethermind.MclBindings`.** Native code on the trust path, which ADR-1010 refuses.
- **evmnet through `Nethereum.ZkProofsVerifier`.** The Nethereum signer and Newtonsoft.Json would come with it for one
  chain, and the adapter would still carry Keccak-256, `expand_message_xmd` over it and the SvdW map.
- **evmnet through `Bn254.Net`.** One release, with no license or source named, on the trust path.
- **evmnet with the pairing in the adapter.** Far more code on the trust path, as ADR-1010 found for BLS12-381.

## Consequences

- The adapter stays pure managed code. The hash to G2 adds code on the trust path, pinned to the RFC's vectors and to
  served rounds.
- A host can read both chains. The League of Entropy's nodes run both, so the second chain adds rounds, not an
  independent trust root.
- The default chain's 30-second rounds fit the core's 10-minute `MaxPulseAge`.
- Of ADR-1010, the quicknet chain, its check and the library stand. Of ADR-1013, `DrandRoundVerifier` pins any chain
  the package has, chosen by its hash, instead of quicknet alone.
- A managed, maintained BN254 library with a pairing is the sign to decide on evmnet again.

## References

- [ADR-1003](1003-curby-pulses-are-verified-against-a-pinned-chain-before-any-byte-is-used.md);
  [ADR-1009](1009-nist-pulses-are-verified-against-pinned-certificates-and-their-hash-chain-before-any-byte-is-used.md);
  ADR-1010; ADR-1013; [draws.md](../draws.md).
- [#39](https://github.com/NCodeGroup/Randomness/issues/39), [#42](https://github.com/NCodeGroup/Randomness/issues/42)
  and [#43](https://github.com/NCodeGroup/Randomness/issues/43).
- `https://api.drand.sh/chains`; drand's `crypto/schemes.go` (https://github.com/drand/drand); drand-client's
  `lib/beacon-verification.ts` (https://github.com/drand/drand-client); RFC 9380.

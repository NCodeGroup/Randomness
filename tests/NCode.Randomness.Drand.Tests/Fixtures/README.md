# drand Fixtures

Documents served by the drand API, saved byte for byte. They pin the round parser, the hashes to G1 and G2 and the
BLS12-381 signature checks to data produced by drand's own implementation. Never edit them; fetch them again instead.

## Quicknet

The quicknet chain's info, round 1000, and the newest round when they were fetched, on 2026-11-25:

```bash
D=https://api.drand.sh/52db9ba70e0cc0f6eaf7803dd07447a1f5477735fd3f661792ba94600c84e971
curl -sf $D/info -o info.json
curl -sf $D/public/1000 -o public-1000.json
curl -sf $D/public/34271222 -o public-34271222.json
```

`info.json` holds the chain's group public key, period, genesis time and hash; the constants in `DrandDefaults` match
it. Round 34271222 was the newest round on 2026-11-25.

## The default chain

drand's default chain's info, rounds 1 and 2, and the newest round when they were fetched, on 2026-12-14:

```bash
D=https://api.drand.sh/8990e7a9aaed2ffed73dbd7092123d6f289930540d7651336225dc172e51b2ce
curl -sf $D/info -o default-info.json
curl -sf $D/public/1 -o default-public-1.json
curl -sf $D/public/2 -o default-public-2.json
curl -sf $D/public/6726183 -o default-public-6726183.json
```

`default-info.json` holds the chain's group public key, period, genesis time, hash and group hash; the constants in
`DrandDefaultChain` match it. Round 1's `previous_signature` is the chain's group hash, round 2's is round 1's
signature, and round 6726183 was the newest round on 2026-12-14. They sit beside the quicknet documents, so the test
project and `tests/Shared/Recorded.props` copy them as they copy those.

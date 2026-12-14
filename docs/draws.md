# Reproducible Draws

How to run a draw that anyone can check, such as a raffle, an audit sample or a jury selection, and the exact
algorithm, `ncode-randomness-draw/1`, that turns a beacon pulse into its values. The reasons are in
[ADR-1004](decisions/1004-reproducible-draws-are-a-versioned-specified-algorithm-and-never-a-secure-random.md).

A draw's values are public to everyone who reads the pulse. Never derive a key, token or other secret from one; use
`ISecureRandom` for those.

## Running a Fair Draw

1. **Commit first.** Before the round is published, publish the beacon (`curby`, `nist`, `drand` or `drand-default`), a
   future round number, the context label, the list of entrants in its final order, and the code or this algorithm's
   name. CURBy publishes a round every minute, so the latest round plus 60 is about an hour ahead. Committing first is
   what stops anyone from choosing a pulse that favors them. CURBy-Q rounds (beacon `curby-q`) are numbered by round,
   and the ID is the randomness pulse's CID. NIST (beacon `nist`) publishes a pulse a minute: the round is the pulse
   index, and the ID is the pulse's output in uppercase hex. drand (beacon `drand`) publishes a round every 3 seconds,
   and drand's default chain (beacon `drand-default`) one every 30 seconds; the ID is the round's signature in
   lowercase hex.
2. **Wait for the round, then draw.**

   ```csharp
   using var draw = await draws.CreateAsync("curby", round: 1620423, context: "example-raffle-2026-11-25", cancellationToken);
   var winner = entrants[draw.NextInteger(0, entrants.Count)];
   ```

   `IVerifiableRandomFactory` fetches the round from the beacon, which verifies it
   ([ADR-1003](decisions/1003-curby-pulses-are-verified-against-a-pinned-chain-before-any-byte-is-used.md) for CURBy),
   and derives the stream. `VerifiableRandom.Create(pulse, context)` derives it from a pulse already in hand.
3. **Publish the result** with the pulse's ID (`draw.Pulse.Id`), so anyone can fetch the same pulse and recompute it,
   with this library or with the reference implementation below.

If the beacon never publishes the committed round, the procedure you committed to in step 1 decides what happens, such
as taking the first published round after it.

## Checking a Draw Offline

A draw can be checked without the network from the documents its beacon served for the round, saved byte for byte as
the vendor's API serves them. Publish or archive them with the result, so the draw stays checkable after the vendor
stops serving the round. Each beacon adapter has a verifier that makes every check its beacon makes, with the
beacon's code and against the same pinned anchor, and returns the pulse the beacon returns for that round
([ADR-1013](decisions/1013-supplied-beacon-documents-are-verified-offline-by-each-beacons-own-checks.md)):

- `curby`: `CurbyPulseVerifier`, in `NCode.Randomness.Curby`, takes the chain
  (`https://api.entwine.me/chains/<chain>`), the pulse (`.../chains/<chain>/pulses/<round>`) and its predecessor
  (`.../chains/<chain>/pulses/<round - 1>`).
- `curby-q`: `CurbyQuantumRoundVerifier`, in `NCode.Randomness.Curby`, takes the round
  (`https://api.entwine.me/curbyq/round/<round>`), its parameters (`.../curbyq/round/<round>/params`), and the chain
  and pulse documents the round links to, in any order: the CURBy-Q, Bell and seed chains (`.../chains/<chain>`),
  the Bell pulses from the one the precommit mixes in back to the response, and the seed pulses from the one the
  randomness pulse mixes in back to the first that does not mix in the precommit (`.../chains/<chain>/pulses/<cid>`).
- `nist`: `NistPulseVerifier`, in `NCode.Randomness.Nist`, takes the pulse
  (`https://beacon.nist.gov/beacon/2.0/chain/<chain>/pulse/<round>`), its predecessor
  (`.../chain/<chain>/pulse/<round - 1>`) and the certificate the pulse names (`.../certificate/<id>`), and the
  predecessor's certificate too when it names another one, as across a certificate rotation.
- `drand`: `DrandRoundVerifier`, in `NCode.Randomness.Drand`, takes the round
  (`https://api.drand.sh/<chain hash>/public/<round>`); the quicknet chain's key is a constant, so it needs no chain
  document.
- `drand-default`: `DrandRoundVerifier`, constructed with the chain's hash,
  `new DrandRoundVerifier(DrandDefaultChain.ChainHash)`, takes the round, served at the same address with the default
  chain's hash; that chain's key is a constant too.

```csharp
var pulse = new CurbyPulseVerifier().Verify(
    File.ReadAllBytes("chain.json"),
    File.ReadAllBytes("pulse-1620423.json"),
    File.ReadAllBytes("pulse-1620422.json"));
using var draw = VerifiableRandom.Create(pulse, "example-raffle-2026-11-25");
```

A verifier throws a `BeaconException` with `InvalidPulse` when any check fails. It proves the documents are
authentic, not that they are the round the draw committed to, so compare the pulse's `Round` and `Id` with the
published ones. No check depends on the clock: a NIST certificate must cover the pulse's timestamp, not today, so a
draw stays checkable after its certificate expires. `VerifiableRandom.Create` verifies nothing itself, so pass it
only a pulse a beacon or a verifier returned.

## The Algorithm

All lengths are counts of bytes. `LP(x)` is the 4-byte big-endian length of `x` followed by `x`; text is UTF-8.

1. **Instantiate** HMAC_DRBG with HMAC-SHA-512 (NIST SP 800-90A Rev. 1, section 10.1.2) with:
   - entropy input: the pulse's randomness (for CURBy, the 64-byte SHA3-512 digest in the pulse's CID; for CURBy-Q,
     beacon `curby-q`, the round's 64-byte `randomness`; for NIST, beacon `nist`, the pulse's 64-byte `outputValue`;
     for drand, beacons `drand` and `drand-default`, the 32-byte SHA-256 of the round's signature);
   - nonce: `LP(beacon) || LP(chain) || round as an 8-byte big-endian integer || LP(pulse ID)`;
   - personalization string: `LP("ncode-randomness-draw/1") || LP(context)`.
2. **Stream** the outputs of consecutive generate requests of exactly 64 bytes each, with no additional input, and
   read them in order. How a caller splits its reads does not change the bytes.
3. **Sample** each value from the next bytes of the stream:
   - An integer in `[min, max)`: let `r = max - min`. If `r = 1`, the value is `min` and no byte is read. Otherwise let
     `b` be the bit length of `r - 1`; read `ceil(b / 8)` bytes as a little-endian unsigned integer, keep its low `b`
     bits, and repeat until the result is less than `r`. The value is `min` plus the result.
   - An integer over every value of an `n`-byte type: read `n` bytes as little-endian two's complement.
   - A double in `[0, 1)`: read 8 bytes as a little-endian unsigned integer, shift it right by 11, and multiply by
     2<sup>-53</sup>. A single: 4 bytes, shifted right by 8, times 2<sup>-24</sup>. A boolean: the low bit of 1 byte.
   - A shuffle of `n` items: for `i` from `n - 1` down to 1, draw `j` in `[0, i + 1)` and swap items `i` and `j`.
   - A choice from `n` items: draw an index in `[0, n)`. A string from an alphabet: one choice per character.
   - A GUID: read 16 bytes, set the version nibble to 4 and the RFC 9562 variant, as `NextGuid` documents.

## Reference Implementation

This Python program, which uses only the standard library and shares no code with the .NET library, reproduces a draw.
The library's tests pin their output to what it prints for the example, CURBy-RNG round 1620423 with the context
`example-raffle-2026-11-25`:

```text
first 32 bytes: e43e360c9e2b9cd6a094e04a64e65922a3581ba6864da1cb1490244522f9986e
five rolls of 1..100: [80, 38, 69, 95, 91]
shuffle of 1..10: [10, 2, 8, 1, 4, 9, 5, 3, 6, 7]
```

```python
import hashlib
import hmac
import struct

ALGORITHM = "ncode-randomness-draw/1"


class HmacDrbg:
    """HMAC_DRBG with HMAC-SHA-512, NIST SP 800-90A Rev. 1 section 10.1.2, without prediction resistance."""

    def __init__(self, entropy: bytes, nonce: bytes, personalization: bytes):
        self.key = b"\x00" * 64
        self.value = b"\x01" * 64
        self._update(entropy + nonce + personalization)

    def _mac(self, data: bytes) -> bytes:
        return hmac.new(self.key, data, hashlib.sha512).digest()

    def _update(self, data: bytes) -> None:
        self.key = self._mac(self.value + b"\x00" + data)
        self.value = self._mac(self.value)
        if data:
            self.key = self._mac(self.value + b"\x01" + data)
            self.value = self._mac(self.value)

    def generate_block(self) -> bytes:
        """One generate request of exactly 64 bytes with no additional input."""
        self.value = self._mac(self.value)
        block = self.value
        self._update(b"")
        return block


def field(data: bytes) -> bytes:
    return struct.pack(">I", len(data)) + data


class Draw:
    def __init__(self, beacon: str, chain: str, round_: int, pulse_id: str, randomness: bytes, context: str):
        nonce = field(beacon.encode()) + field(chain.encode()) + struct.pack(">q", round_) + field(pulse_id.encode())
        personalization = field(ALGORITHM.encode()) + field(context.encode())
        self.drbg = HmacDrbg(randomness, nonce, personalization)
        self.buffer = b""

    def read(self, count: int) -> bytes:
        while len(self.buffer) < count:
            self.buffer += self.drbg.generate_block()
        out, self.buffer = self.buffer[:count], self.buffer[count:]
        return out

    def below(self, range_: int) -> int:
        """A uniform integer in [0, range_) by bitmask rejection over whole little-endian bytes."""
        largest = range_ - 1
        if largest == 0:
            return 0
        bits = largest.bit_length()
        mask = (1 << bits) - 1
        while True:
            candidate = int.from_bytes(self.read((bits + 7) // 8), "little") & mask
            if candidate < range_:
                return candidate

    def integer(self, minimum: int, maximum_exclusive: int) -> int:
        return minimum + self.below(maximum_exclusive - minimum)

    def shuffle(self, values: list) -> list:
        values = list(values)
        for i in range(len(values) - 1, 0, -1):
            j = self.below(i + 1)
            values[i], values[j] = values[j], values[i]
        return values


EXAMPLE = dict(
    beacon="curby",
    chain="bafyriqci6f3st2mg7gq733ho4zvvth32zpy2mtiylixwmhoz6d627eo3jfpmbxepe54u2zdvymonq5sp3armtm4rodxsynsirr5g3xsbd3q4s",
    round_=1620423,
    pulse_id="bafyriqbtxzd22eybdovubearwfjyzlyowyhxqdkbzyboftamh6rhob2jafopfz4h2nf3eec4nawu2gil2vpgn57qilrlh23piwyozlugpmcvc",
    randomness=bytes.fromhex("33be47ad13011bab409011b1538caf0eb60f780d41ce02e2cc0c3fa2770749015cf2e787d34bb2105c682d4d190bd55e66f7f042e2b3eb6f45b0ecae867b0551"),
    context="example-raffle-2026-11-25",
)

if __name__ == "__main__":
    draw = Draw(**EXAMPLE)
    print("first 32 bytes:", draw.read(32).hex())
    print("five rolls of 1..100:", [draw.integer(1, 101) for _ in range(5)])
    print("shuffle of 1..10:", draw.shuffle(range(1, 11)))
```

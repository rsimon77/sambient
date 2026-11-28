# Sonicware LIVEN Ambient Ø: pattern palette export format (.syx, "PT.EX")

Reverse-engineered notes for the Sambient importer (`src/Sambient.Seq/Import`). Nothing here comes from vendor documentation:
it was derived from 10 single-pattern exports and from the 64 factory palettes found inside a firmware image (74 samples in all).
Treat every field marked below as a hypothesis with the stated confidence. Sample data is deliberately NOT part of this repository.

Confidence scale: **high** = range, distribution and cross-checks all agree; **medium** = fits the evidence, one plausible alternative
remains; **low** = best guess from value distributions only; **unknown** = not decoded (the importer keeps Sambient defaults).

## 1. SysEx framing

A file is a plain sequence of SysEx messages, all starting with the 8 bytes `F0 00 48 04 00 00 0D 60`, then a kind byte, a payload
and `F7`:

| kind | meaning | payload (after 7-bit unpacking) |
|---|---|---|
| 01 | start | 8 bytes: u32 LE format id (5 in all samples), u32 LE total data length (13632 / 13636 / ... ) |
| 02 | data | consecutive slices of the pattern container, 210 data bytes per message (the last one shorter) |
| 03 | end | 4 bytes: u32 LE **CRC32** of the whole unpacked data (standard zlib CRC-32) |

A 4-character pattern is 67 messages: 1 start, 65 data, 1 end.

**7-bit packing (MSB-first).** Data is cut into groups of up to 7 bytes. Each group becomes 1 "high bits" byte plus the 7 data bytes
with bit 7 cleared. In the high-bits byte, bit 6 holds bit 7 of data byte 0, bit 5 of data byte 1, ... bit 0 of data byte 6. (The
LSB-first order is wrong.) Confidence: high (the CRC only verifies with this order).

**Checksum.** CRC32 of the unpacked data equals the end payload in all 74 samples (10 exported files, 64 firmware blocks cross-checked on
the exports). Confidence: high. The importer verifies it and imports with a warning when missing or wrong.

## 2. Container (unpacked data)

Little endian. Chunk = 4-char tag + u32 length (the length **includes** the 8-byte header), payload follows. A pattern with a 4-character
name is 13632 bytes; the name length is padded to a multiple of 4 inside SEQN, so 5..8 characters give 13636.

```
0   LMTR  u32 len=total, u32 0, u32 5        (16 bytes of container header, then the chunks)
16  SEQN  len 20 (24 for 5..8 char names): u32 100, u32 nameLength, name bytes (ASCII, zero padded to 4)
36  SQPS  len 28: pattern settings, 20 payload bytes
64  SQPM  len 176: u32 0, u32 4, then 4 x 40 byte layer sound blocks
240 SQPR  len 64: u32 0, u32 4, then 4 x 12 byte track blocks
304 SQSD  len 13328: u32 4 (tracks), u32 64 (steps), then 4 x 64 x 52 byte steps
```
(offsets for a 4-character name). Layers/tracks 1-3 are the BlendWave synth layers, 4 is the NOISE layer.

Note: the firmware image stores patterns in a compact form (variable length SQSD for patterns whose tracks are empty) although the
container header still says 13632. Device exports are always full length. The importer does not read firmware images.

## 3. SQPS: pattern settings (payload offsets)

| off | size | field | Sambient | confidence / evidence |
|---|---|---|---|---|
| 0..3 | 4 | zero | - | constant in all samples |
| 4..7 | 4 | u32 = 1 | - | constant |
| 8 | u16 | tempo in 1/10 BPM | `Bpm` (rounded; Sambient tempo is whole BPM) | high: 400..1400 = 40.0..140.0, matches the names/feel of the patterns |
| 10 | u8 | pattern level 0..127 | `PatternLevel` | medium: broad distribution, factory tuning patterns all 127 |
| 11 | u8 | master FX type 0..6 | `FxType` | high: range 0..6 = Off + 6 types |
| 12 | u8 | FX speed | `FxSpeed` | medium-high: default 63 when FX amount 0 |
| 13 | u8 | FX amount | `FxAmount` | medium-high: default 0 |
| 14 | u8 | reverb type 1..9 | `ReverbType` | medium: range 1..9; "off" never occurs, so the device probably turns reverb off via mix |
| 15 | u8 | 0 / 1 / 5 / 0xFE | not imported | **unknown**; differs between a factory pattern and its export of the same name (5 vs 0), so it looks like device state / a flag |
| 16 | u8 | reverb mix 0..127 | `ReverbMix` | low: 90 is the dominant value (likely a default) |
| 17 | u8 | 0 / 1 | `FxRouting` | low: FX PRE/POST fits a boolean |
| 18 | s16 | -480..80 | not applied (warning) | low-medium: multiples of 20, A.432 factory pattern = -20: probably TUNE ALL in cents |

**Not found anywhere in the file: the temperament** (EQUA / SLFG / CHKR ...). The factory Solfeggio and "H.xxx" patterns differ only in
sounds, not in any settings byte, so it seems to be stored outside the palette. The importer assumes EQUA and does not import tuning keys.
Likewise **transpose** and **RND SEQ** were not located. Pattern length in bars is not stored (derived at run time).

## 4. SQPM: layer sound block (40 bytes per layer)

| off | size | field | Sambient | confidence / evidence |
|---|---|---|---|---|
| 0 | s16 | PITCH, -240..240 | `Pitch` (same units) | high: exact range, sign extension seen (0xFF10 = -240) |
| 2 | u8 | STRUCTURE 0..5, **6 on the noise layer** | `Structure` (same order DRONE1 .. ATMOS2) | high: 0..5 distribution; DRONE structures carry octave -2 |
| 3 | u8 | WAVE, 0-based | `Wave` = value + 1 (1..32; noise 1..8) | high: 0..31 on synth layers, 0..7 on layer 4 |
| 4 | u8 | HARMONIC 0..127 | `Harmonic` | high on synth layers; constant 1 on the noise layer |
| 5 | s8 | -63..63 | `ModDepth` = abs(value) | **low** (candidate: MOD depth) |
| 6 | u8 | 63 = centre | `Detune` | **low** (candidate: DETUNE or BALANCE) |
| 7 | u8 | 0..127, mostly small | `ModRate` | **low** |
| 8 | u8 | 63 = centre | `Balance` (synth); `Harmonic` (noise: noise/sample mix) | **low** |
| 9 | u8 | 0..23 | `ModShape` | medium: max 23 = 24 shapes |
| 10, 11 | u8,u8 | 0, 10 constants | - | unknown (constant 10 in 295 of 296 blocks) |
| 12 | u8 | tuning key index | **not imported** (temperament unknown) | medium: equals the key of the Solfeggio / Chakra / Planetary factory patterns (0..8); but holds other values in other patterns |
| 13..15 | u8 | mostly 0 | - | unknown |
| 16..20 | 5 x u8 | LFO1: assign, shape, trig, depth, rate | `Lfo1*` (assign numbering = Sambient `LfoAssign` incl. OFF=0) | assign/shape/trig positions: high (ranges 0..16 / 0..23 / 0..9); depth vs. rate order: medium (the LFO-off default is depth 0, rate 2) |
| 21..25 | 5 x u8 | LFO2: same layout | `Lfo2*` | as above; an inactive LFO2 reads (assign 0, shape 6, trig 1, depth 0, rate 2) |
| 26 | u8 | filter type 0..3 | `FilterType` (OFF, LPF, HPF, BPF) | high: LPF dominates |
| 27 | u8 | cutoff | `Cutoff` | high: also the base value of the step lock slot 5 |
| 28 | u8 | resonance | `Resonance` | medium |
| 29 | u8 | voice mode 0..4 | `VoiceMode` (POLY, MONO, LEGATO, UNISON, ARP) | high: distribution, UNISON always comes with a non-zero byte 30 |
| 30 | u8 | glide (MONO/LEGATO) or unison detune (UNISON) | `Glide` / `UnisonDetune` | medium |
| 31 | s8 | octave -3..3 | `Octave` | high: -2 for DRONE structures |
| 32 | u8 | attack | `Attack` | medium |
| 33 | u8 | reverb send | `ReverbSend` | medium-low (mostly 0, like the Sambient default) |
| 34 | u8 | release (127 very common) | `Release` | medium |
| 35 | u8 | shimmer send | `ShimmerSend` | medium-low (0 more often than byte 33) |
| 36..39 | 4 x u8 | | - | **unknown** (0..5 / 0..10 / 0..87 / 0..24; the noise layer stores 80, 82 style values) |

## 5. SQPR: track block (12 bytes per track)

| off | field | Sambient | confidence |
|---|---|---|---|
| 0, 1 | 6, 1 constants | - | unknown (constant) |
| 2 | sequence length 1..64 | `SeqLength` | high (default 16, 64 in many) |
| 3 | 90 (10..90 rare) | - | unknown |
| 4 | NOTE (step length) index 0..13 seen | `StepNote` (same order, longest first) | medium |
| 5, 6 | 0 | - | unknown |
| 7 | layer level 0..127 (64 on an untouched layer) | `Level` | high |
| 8 | pan, signed (+-10 / +-20 typical) | `Pan` | high |
| 9 | 0..3 | `RndStep` | medium |
| 10 | 0 / 1 (mostly 1) | - | unknown |
| 11 | 100 (56 / 80 / 25 rare) | `Velocity` | low |

## 6. SQSD: steps

Header u32 4, u32 64, then track 1..4, each 64 steps of 52 bytes:

* bytes 0..23: **6 note slots** of 4 bytes: `note` (0..127, `0xFF` = empty slot; then velocity 0 and field 16), `velocity`, and a u16 LE
  field. Confidence: note / velocity high (notes sit in the musical range, 100 and 127 dominate velocities).
  The u16 only ever holds 16, 19, 20 or 21 in clean data. **Not decoded**: it is neither a tie length in steps nor probability in
  any way that could be shown, so every imported note gets tie 1. The device allows up to 6 notes per step (Sambient: 8).
* bytes 24..51: **28 parameter-lock slots**, `0xFF` = no lock, otherwise a 0..127 value. Identified: slot 5 = CUTOFF (the first lock of
  an exported pattern equals the layer's base cutoff and sweeps from it; most frequent lock; medium), slot 0 = HARMONIC (medium-low),
  slot 4 = RESONANCE (low). The other 25 slots (used by ~1000 locks in the factory set) are dropped with a warning count.
* **Probability (DICE 25..100 %) was not found** (no byte takes values compatible with 25/50/75/100). Imported as 100 %.

Locks are imported only for steps inside the track length.

## 7. Coverage summary (74 samples; 10 of them user exports)

* Container, framing, checksum, names, chunk layout: fully decoded (high).
* Pattern settings: 11 of 20 bytes mapped (BPM, level, FX x3, reverb x2, routing, tune); 1 flag unknown; the 8 constant header bytes.
* Layer blocks: 27 of 40 bytes per layer mapped with medium-high confidence, 4 more with low confidence, 9 unknown.
* Track blocks: 6 of 12 bytes mapped, 6 unknown/constant.
* Steps: note + velocity (12 of 52 bytes) decoded, 12 bytes (note field) not understood, 3 of 28 lock slots identified.
* Not stored / not found: temperament, transpose, RND SEQ, probability, tie lengths, noise play mode (LOOP/SHOT), LN.IN selection, MIDI channels.

## 8. Mapping caveats

* Tempo has 0.1 resolution on the device, whole BPM in Sambient (rounded, with a warning).
* Notes are 1 step long and 100 % probable; sustained device patterns may sound shorter / busier than on the hardware.
* Sound parameters at low confidence (bytes 5..8 of the layer block, SQPR byte 11, SQPS bytes 16/17) may be swapped; adjust by ear.
* The pattern TUNE ALL offset is reported but not applied. Temperament is EQUA.
* Sample slots of the NOISE layer map to Sambient's own noise bank; the sounds differ from the device's.
* The WAVE table / noise sounds of Sambient are its own recipes, so even a perfect parameter import sounds different from the hardware.

## 9. Encoder

`AmbientSyx.Encode` / `AmbientConverter.FromPalette` write the same format back (experimental, only for the fields above, unknown bytes
get neutral values; never verified on hardware). It exists for round-trip tests.


## Note length / ties (decoded 2026-11-28)

Each step record holds up to 6 note entries of 4 bytes: `[note, velocity, F, 0x00]` (empty entry `FF 00 10 00`). `F` is a tie marker:

| F | Meaning |
|---|---|
| `0x10` | plain note, one step |
| `0x13` | tie START |
| `0x14` | tie HOLD (the note continues) |
| `0x15` | tie END |

A tied note is repeated at each of its re-trigger points (e.g. every 4 steps), marked START … HOLD … END. The importer turns the run into one Sambient note from the START step to the END occurrence plus one more spacing (the END occurrence's own duration), clamped to the track length; the repeats are dropped. A HOLD/END at the start of a track without a preceding START is a tie wrapping round from the pattern end and starts a new note there (Sambient ties cannot wrap). Evidence: in all 10 sample exports the START and END counts are identical, and patterns without ties contain only `0x10`.

Still unknown: step probability (DICE), the remaining lock slots, temperament / tuning key, and why some layers have no notes at all (e.g. a texture layer that must be sounding on the device — possibly latched HOLD notes stored elsewhere).

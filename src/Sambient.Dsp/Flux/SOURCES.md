# FLUXY factory sources

The 12 factory sources of FLUXY (slots 1..12, `ParamId.FluxSource`). Every one is **synthesised by code in this repository**
(`tools/FluxPack`), no recordings and no third-party audio. `factory.bin` is the output of `dotnet run -c Release --project tools/FluxPack`
and a test (`FluxBankTests.Committed_pack_matches_the_generator`) keeps it byte-identical to the generator.

Common to all: mono, 32 kHz, int16, 4 to 5 s, 5 ms fade in, peak -3 dBFS, no DC (30 Hz high-pass plus mean removal), a fixed seed per source,
slow deterministic random drift of pitch and level, a noise component, and body / formant filtering. Pitch-sensitive models (waveguides)
are calibrated: the generator renders, measures the sounding pitch and corrects the delay length until it is within about 0.5 cent.
The stored root is the intended note; the analyzer's blind detection agrees within 15 cents (tested) for every source the spec marks as
pitched, except DUST (see below).

## Revision after listening (fluxy-distinct)

The first bank sounded alike because every note was a static 20 ms whole-period loop and many sustained parts were close to a sine (see
`docs/flux-layer-design.md` section 18). The revision gives every source (a) a sustained part that is rich in partials or noise, (b) timbre
that changes along the source, so scanning HARMONIC / MOD changes the sound, and (c) its own character at the same pitch. The gate
`FluxDistinctnessTests` (`FluxPack --distinct`) measures this through the engine: every pair at least 6 dB apart (1/3-octave long-term
spectra, C3 and C4, early and middle scan position, LOOP MED), at least 3 % of the power outside the strongest band (not a sine), and at
least 2 dB spectral change between the early and the middle scan position. Revised bank: 6.9 dB minimum pair distance, 5.5 % minimum richness,
2.8 dB minimum change.

| Slot | Id | Name | Technique | Root | Length | Pack bytes | Character and evolution along the source |
|---|---|---|---|---|---|---|---|
| 1 | `F:BOW1` | BOW1 | violin: bowed-string waveguide (neck + bridge delays, stick-slip friction table), bow gliding from near the bridge (bright, scratchy) to a mellow position, 5.7 Hz vibrato, bow hiss, violin body and bridge-hill resonances (275 / 460 / 700 / 2200 / 3300 / 4800 Hz) | A3 (57) | 5.0 s | 320 000 | bright violin, scratchy to mellow |
| 2 | `F:BOW2` | BOW2 | cello: same waveguide, long string, high bow force, noise-modulated bow speed (scrape), slow 4.6 Hz vibrato, bow gliding towards the bridge, hiss, chest resonances (98 / 190 / 400 / 1000 / 2400 Hz) | E2 (40) | 5.0 s | 320 000 | low cello, mellow to bright and scrapy |
| 3 | `F:PLUCK` | PLUCK | guitar: extended Karplus-Strong (damping loop with a light pole, dispersion and fractional-delay all-pass, pick comb, two detuned polarisations) re-plucked at 1.15 / 2.3 / 3.5 s with different pick positions (mellow near the neck, bright at the bridge), woody body resonances (100 / 200 / 400 / 1100 Hz) | G3 (55) | 5.0 s | 320 000 | plucked guitar, re-plucked, long decay |
| 4 | `F:HARP` | HARP | harp: Karplus-Strong with a triangular initial displacement mixed into the noise burst (strong, clean fundamental), very light loop damping, plucked again at 1.4 / 2.7 s, five sympathetic strings (resonators on D5 B4 G5 D6 B5) and eight soundboard resonators (250 .. 4800 Hz) | G4 (67) | 4.0 s | 256 000 | bright harp with sympathetic shimmer |
| 5 | `F:BREATH` | BREATH | flute: additive harmonic tone with a strong 2nd harmonic whose upper harmonics grow with the blowing pressure (0.16 to 1 over 3.5 s: airy whisper to bright tone), vibrato 5.1 Hz, jitter, strong jet noise with 7 Hz flutter, noise that rings at the pipe resonances (comb at f0), chiff (noise burst plus an overblown 2nd / 3rd harmonic) | A4 (69) | 4.5 s | 288 000 | breathy flute, whisper to tone; 60-80 % of the power outside the fundamental band |
| 6 | `F:REED` | REED | clarinet: single-reed waveguide (inverting bore reflection, reed table), pressure rising from 0.66 to 0.98 while the bore low-pass glides from a dark to a bright pole (the bore delay is compensated so the pitch stays put), tremolo, almost no noise | A3 (57) | 4.5 s | 288 000 | clarinet: odd harmonics, soft to buzzy; no breath noise (unlike BREATH) |
| 7 | `F:BELL` | BELL | modal synthesis: 12 inharmonic modes with their own decays, detuned doublets for beating, strike noise burst | C4 (60), unpitched | 5.0 s | 320 000 | inharmonic metal bell, bright strike falling to the hum |
| 8 | `F:GLASS` | GLASS | rubbed glass: six slightly stretched bowl modes (1 : 2.02 : 3.06 : 4.12 : 5.2 : 6.3) each a beating pair (split 0.7 .. 3.3 Hz), every mode with its own 0.17 .. 0.41 Hz amplitude wander and a friction-noise resonance, upper modes entering at 0.15 .. 1.2 s | C5 (72) | 5.0 s | 320 000 | rubbed glass, beating and shimmering (never a sine) |
| 9 | `F:CHOIR` | CHOIR | source-filter: six singers spread over -24 .. +26 cents (vibrato 5.3 Hz, jitter, shimmer, staggered entrances 0 .. 0.45 s), dark tilt (300 Hz) through a vowel filter breathing between "ooh" and "oh" every 5 s, aspiration noise | A3 (57), unpitched | 5.0 s | 320 000 | dark choir "ooh", wide chorus beating |
| 10 | `F:VOWEL` | VOWEL | the same source-filter as a duet with 5.6 Hz vibrato of 0.75 % and a bright tilt (1500 Hz): formants glide ee -> eh -> ah -> oh -> oo along the source (every scan position is another vowel) | E3 (52) | 5.0 s | 320 000 | sung vowel morph ee to oo |
| 11 | `F:TINE` | TINE | modal cantilever tine: fundamental doublet, bell-like upper partials (6.06x, 9.93x, 15.2x, 21.4x) that ring on with T60 2.5 .. 6 s, hammer thump and a 2.6 kHz bark, 4.7 Hz tremolo fading in after 0.5 s, asymmetric pickup nonlinearity | A3 (57) | 4.0 s | 256 000 | electric tine with bell overtones and tremolo |
| 12 | `F:DUST` | DUST | three detuned bowed-waveguide voices (root, fifth, octave) with staggered slow swells plus a crackling impulse bed (louder than before) through three resonances | C4 (60) | 5.0 s | 320 000 | detuned pad chord with grain |

Total: 3 648 320 bytes (3.48 MiB, 57 s of audio), budget 4 MiB (`FluxBankTests.Pack_stays_inside_the_size_budget`).

Notes
- Names are at most 8 characters, uppercase, for the hardware-style display; the id is `F:` plus the name and never changes.
- BELL and CHOIR are the sources the analyzer calls unpitched (BELL inharmonic, CHOIR an ensemble spread over +-25 cents that has no common period):
  loops are 80 ms (SHORT) / about 150 ms (MED) / about 420 ms (LONG) with an equal-power crossfade and the stored root (BELL C4, CHOIR A3).
- DUST is a chord: the analyzer finds its common fundamental (C3) and treats it as pitched, so its loops are coherent. The stored root stays C4
  (the lowest note of the chord) so that playing C4 reproduces the chord as made; this is the one source whose blind detection differs from the root.
- GLASS keeps its partials only slightly stretched: strongly inharmonic partials pull the analyzer's pitch detection 30-80 cents away.
- Every source starts with its own natural onset (the first 0.2 s are played at note start when ONSET is ON), so the first 0.2 s carry the
  character: pluck and harp transients, the bell strike, the flute chiff and breath noise, the bow's first scrape, the tine's hammer.
- The pitch tests measure the fundamental by spectral peak (not autocorrelation), because breathy and bright sources defeat autocorrelation.

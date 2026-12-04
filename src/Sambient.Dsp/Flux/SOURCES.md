# FLUXY factory sources

The 12 factory sources of FLUXY (slots 1..12, `ParamId.FluxSource`). Every one is **synthesised by code in this repository**
(`tools/FluxPack`), no recordings and no third-party audio. `factory.bin` is the output of `dotnet run -c Release --project tools/FluxPack`
and a test (`FluxBankTests.Committed_pack_matches_the_generator`) keeps it byte-identical to the generator.

Common to all: mono, 32 kHz, int16, 3.5 or 4 s, 5 ms fade in, peak -3 dBFS, no DC (30 Hz high-pass plus mean removal), a fixed seed per source,
slow deterministic random drift of pitch and level, a noise component, and body / formant filtering. Pitch-sensitive models (waveguides)
are calibrated: the generator renders, measures the sounding pitch and corrects the delay length until it is within about 0.5 cent.
The stored root is the intended note; the analyzer's blind detection agrees within 15 cents (tested) for every source except DUST (see below).

| Slot | Id | Name | Technique | Root | Length | Pack bytes | Character |
|---|---|---|---|---|---|---|---|
| 1 | `F:BOW1` | BOW1 | bowed-string waveguide (neck + bridge delays, stick-slip friction table), bow swell, rosin noise, vibrato and drift, violin-like body filters | A3 (57) | 4.0 s | 256 000 | slow warm bowed swell |
| 2 | `F:BOW2` | BOW2 | same waveguide, long string, high bow force, noise-modulated bow speed (scrape), low body resonances | E2 (40) | 4.0 s | 256 000 | low bowed, bright scrape |
| 3 | `F:PLUCK` | PLUCK | extended Karplus-Strong: damping loop, dispersion all-pass, fractional-delay all-pass, pick-position comb, two detuned polarisations, soundboard resonators | G3 (55) | 4.0 s | 256 000 | plucked string, long decay (T60 about 7 s) |
| 4 | `F:HARP` | HARP | Karplus-Strong with a soft, short-position pluck, brighter-decaying loop and six soundboard modal resonators | G4 (67) | 3.5 s | 224 000 | fingered harp-like |
| 5 | `F:BREATH` | BREATH | waveguide flute: bore and jet delays, cubic jet nonlinearity, breath noise, slow pressure swell, vibrato, air noise | A4 (69) | 3.5 s | 224 000 | breathy flute |
| 6 | `F:REED` | REED | single-reed waveguide (clarinet-like): inverting bore reflection, reed reflection table, slow pressure ramp, tremolo | A3 (57) | 4.0 s | 256 000 | soft reed / harmonium swell (odd harmonics) |
| 7 | `F:BELL` | BELL | modal synthesis: 12 inharmonic modes with their own decays, detuned doublets for beating, strike noise burst | C4 (60), unpitched | 4.0 s | 256 000 | inharmonic metal bell, bright strike falling to the hum |
| 8 | `F:GLASS` | GLASS | modal synthesis: high-Q mode pairs (bowl ratios 1 : 2.32 : 4.25 : 6.63) driven by friction noise plus a steady component, upper modes swell in over time | C5 (72) | 4.0 s | 256 000 | glass-harmonica sweep, shimmering |
| 9 | `F:CHOIR` | CHOIR | source-filter: four detuned singers (harmonic sources with glottal tilt, vibrato, jitter, shimmer, staggered entrances) through an "ah" formant filter, aspiration noise | A3 (57) | 4.0 s | 256 000 | voice-like "ah" cluster |
| 10 | `F:VOWEL` | VOWEL | the same source-filter, three singers, formants gliding a -> o -> u along the source | E3 (52) | 4.0 s | 256 000 | sung-like vowel morph |
| 11 | `F:TINE` | TINE | modal cantilever tine (fundamental doublet, 6.27x bar mode that decays fast), hammer thump, asymmetric pickup nonlinearity | A3 (57) | 3.5 s | 224 000 | electric tine / e-piano |
| 12 | `F:DUST` | DUST | three detuned bowed-waveguide voices (C4, G4, C5) with staggered slow swells plus a sparse impulse bed through three resonances | C4 (60) | 4.0 s | 256 000 | detuned pad chord with grain |

Total: 2 976 320 bytes (2.84 MiB), budget 4 MiB (`FluxBankTests.Pack_stays_inside_the_size_budget`).

Notes
- Names are at most 8 characters, uppercase, for the hardware-style display; the id is `F:` plus the name and never changes.
- BELL is the only source the analyzer calls unpitched (inharmonic): loops are 80 ms with an equal-power crossfade and the root is C4.
- DUST is a chord: the analyzer finds its common fundamental (C3) and treats it as pitched, so its loops are coherent. The stored root stays C4
  (the lowest note of the chord) so that playing C4 reproduces the chord as made; this is the one source whose blind detection differs from the root.
- The slice scan has something to scan in every source: attack to body to decay (BOW, PLUCK, HARP, TINE, BELL), swells and moving
  excitation (BOW, BREATH, REED, GLASS), formant glides (VOWEL), staggered entrances (CHOIR, DUST).

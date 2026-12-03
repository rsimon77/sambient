# FLUX: sliced-sample oscillator structure (design)

Status: proposal, no code yet. Branch `flux-design` (stacked on `grain-fx`, which is stacked on `chord-mode`).
Original Sambient design. It borrows the general idea of "scan through slices of a recorded instrument" from modern ambient
synths, but uses no third-party names, samples, tables or assets. Every source that ships is our own recording or CC0.

## 1. Goals and non-goals

Goals
- A seventh synth-layer STRUCTURE, `Flux`, whose oscillator is a **sliced recording** instead of a wavetable frame stack.
- One source = a short instrument recording cut into **256 time slices**. HARMONIC picks the slice (position in the recording),
  MOD scans or reverses through slices over time ("backtide"), each slice loops with a crossfade so it sustains forever.
- Pitch-tracked playback: a MIDI note plays the source at that pitch (root note known or detected).
- Optional **sub oscillator** from the existing wavetables (WAVE, +-2 octaves) blended in.
- Sources: built-in bank (8-16 license-clean recordings), plus the user's own WAV or a live recording through the existing
  sampling pipeline (`SampleRecorder`, `UserSample`).
- Fits the existing engine rules: no allocation, no locks, no I/O on the audio thread; click-free parameter and source changes;
  participates in the classic oscillator budget; round-trips through project files without breaking old files.

Non-goals (v1)
- No general-purpose sampler: no key zones, velocity layers or multisample mapping. One source, one root, pitched by resampling.
- No formant preservation, time-stretching or phase vocoder. Pitch moves formants like a tape; the slice scan provides the movement.
- No per-voice slice sequencing and no slice editing UI beyond region start/end and root note.
- No stereo sources in v1 (mono; width comes from detune, unison and layer pan).
- No streaming from disk, no sources longer than 8 s.

## 2. How it fits the current code

| Area | Today | FLUX change |
|---|---|---|
| `Structure` enum (`ModulationTypes.cs`) | `Drone1, Drone2, Pad1, Pad2, Atmos1, Atmos2` (0..5) | **append** `Flux = 6` |
| `Parameters.cs` range table | `Structure` 0..5 | range 0..6, default unchanged |
| `StructureInfo` (`LayerModulation.cs`) | `OscillatorCount`, `OscillatorCost`, `IsDrone` | add Flux rows (count 2, cost 3) |
| `PolyphonyBudget.SynthCost`, `LayerModulation` snapshot | clamp structure to 0..5 (magic number in two places) | one shared constant derived from the enum |
| `SynthVoice` | 3 `WavetableOscillator`s + ATMOS2 modulator | new `FluxOscillator` struct; `_osc[0]` doubles as the sub oscillator |
| `SynthLayer` | 16 voices, sub-block 32 | resolves the selected `FluxSource` per sub-block |
| `UserSamples` / `SampleSync` / `NoiseBank` | 8 noise slots, 16-bit, 32 kHz, <= 8 s | separate `FluxBank` with the same sample format (see 5) |
| `ProjectFile` | version 1, `samples` object | add `fluxSources` object, tolerant reader |

The layer keeps its standard knob rows; FLUX only re-labels and re-purposes some knobs (as ATMOS2 already does), so presets, MIDI
learn, parameter locks and `PatternJson` keep working. Three params are appended to `ParamId` (after the last entry, with
`Parameters.cs` table rows and `PatternJson` names): `FluxSource`, `FluxLoop`, `FluxSubOct`. Old files simply lack them.

## 3. User-facing behaviour

Selecting STRUCTURE = FLUX shows a source selector (stepper + searchable list, like layer presets) next to WAVE. WAVE keeps
working but now selects the **sub oscillator** table.

| Knob | FLUX meaning |
|---|---|
| WAVE | sub-oscillator waveform (existing 32 wavetables) |
| FLUX SRC (`FluxSource`) | source: factory 1..N, then user slots U1..U8 |
| HARMONIC 0..127 | slice position. 0 = first slice, 127 = last of 256; fractional positions crossfade neighbours |
| PITCH | +-12 st (5-cent steps) applied to the sample; the sub follows the note, not PITCH |
| DETUNE | fine detune of the sub against the sample (signed-square law, +-50 cents, as DRONE) |
| BALANCE | equal-power blend sample <-> sub (centre 63.5 = equal; fully left = sample only) |
| MOD RATE | scan speed through slices (existing MOD RATE machinery incl. tempo sync) |
| MOD DEPTH | scan width in slices around HARMONIC (0 = frozen on one slice, 127 = whole source) |
| MOD SHAPE | scan path: ramp up, ramp down, triangle (ping-pong), random walk, **backtide** (reverse ramp with slow forward drift) |
| SUB OCT (`FluxSubOct`) | sub offset -2 -1 0 +1 +2 octaves |
| LOOP (`FluxLoop`) | loop crossfade SHORT (~5 ms), MED (~20 ms), LONG (~60 ms) |
| OCTAVE, CUTOFF, RESO, ATTACK, RELEASE, LFOs, voice modes | unchanged (SVF and envelope are downstream of the oscillator stage) |

Behaviour notes
- HARMONIC is continuous: sweeping it by hand or by LFO is smooth, never stepped.
- Notes are not one-shots: playback loops the current slice, so a held note sustains indefinitely and evolves with MOD.
- Arp, chord mode (`ChordMapper`), UNISON and MONO/LEGATO glide work unchanged: the voice already receives a pitch in
  semitones and FLUX only converts it into a playback rate.
- Possible v2: velocity shifts the start slice for pluck-like sources.

## 4. DSP design

### 4.1 Source anatomy (immutable after load)

```
FluxSource
  Name, Id, RootMidi (float, fractional), SampleRate (32000)
  float[] Data0 / Data1 / Data2   // mono full rate, 2x and 4x half-band decimated (for upward transposition)
  int[]   SliceStart  (257)       // frame index per slice, zero-crossing aligned
  int[]   SliceLoopLen (256)      // loop length in frames, whole number of periods when pitched
  float[] SliceGain   (256)       // loudness-normalisation gain per slice
  float[] Overview    (512)       // min/max overview for the UI
```

All of it is built by the offline analysis on a **worker thread** and is read-only afterwards, so one `FluxSource` is shared by
all voices and layers without synchronisation (the same property `Wavetable` has).

### 4.2 Offline analysis (load time, never on the audio thread)

Input: mono float buffer after the existing `SampleDsp` resample to 32 kHz and trim, plus optional metadata (root, region).

1. **Region**: default from the first to the last frame whose short-time RMS exceeds -50 dB, capped at 8 s.
2. **Pitch detection** (only if no stored root): YIN over the loudest 1 s, 2048-sample frames, median of voiced frames; if fewer
   than 60 % are voiced the source is flagged *unpitched* and RootMidi = 60 (plain tape-style transposition). Targets: +-2 cents on
   synthetic tones, +-5 cents on real recordings. The user can correct the root.
3. **Slicing**: 256 slices of equal duration across the region. Equal time (not onset-based) keeps HARMONIC predictable. Minimum loop
   window is max(4 periods, 20 ms); if the region is too short the window overlaps its neighbours (slices share material but still
   start at distinct positions).
4. **Zero-crossing alignment**: each slice start moves to the nearest rising zero crossing within +-0.5 period (+-2 ms if unpitched).
   Loop length is rounded to an integer number of periods (at least 4) so the wrap is in phase. For unpitched material the loop
   end is searched within +-3 ms for best correlation with the loop start (~6.5 M MACs in total at 32 kHz).
5. **Loudness normalisation**: per-slice RMS over the loop window; gain = clamp(target/rms, 0.25..4), smoothed over 3 neighbours so
   the natural evolution is only partly flattened; a global gain puts the loudest slice at -3 dBFS peak. Gains are applied at
   playback (not baked in) so slice crossfades interpolate gain too.
6. **Mips**: 63-tap half-band FIR (~90 dB stopband), 4 guard samples after each array.
7. **Validation**: no NaN/inf, at least 16 non-silent slices, else the source is rejected with a message.

Cost: 8 s at 32 kHz = 256 k samples; YIN ~30 ms, alignment ~20 ms, mips ~10 ms. Runs on a worker, completion marshalled to the UI thread.

### 4.3 Real-time playback (per voice)

State per voice in a `FluxOscillator` struct (allocation free): two read phases (slice A and neighbour B), loop-crossfade counters,
current mip, per-voice scan phase; sub oscillator is a normal `WavetableOscillator`.

Per sample:
1. **Rate**: `rate = 2^((note + pitch + detune - rootMidi)/12) * srcRate/engineRate`, evaluated per 32-sample sub-block and ramped
   linearly per sample (same pattern as `VoiceBlock.HarmonicStep`), so glide and vibrato stay smooth.
2. **Slice select**: `scan = HARMONIC*255/127 + modOffset(depth, shape, rate)`; `i = floor(scan)`, `f = frac`. Output =
   `(1-f)*read(i)*gain[i] + f*read(i+1)*gain[i+1]`. B's phase is initialised from A's scaled by the loop-length ratio.
3. **Loop**: the read position wraps by `loopLen`. The last `xfadeLen` frames before the loop end are blended with the frames
   before the loop start using equal-power sin/cos weights; `xfadeLen` follows LOOP (5/20/60 ms, capped at loopLen/2). Period-aligned
   loops need little; long fades give pad-like smoothing. The second read only runs inside the crossfade region.
4. **Interpolation**: 4-point Hermite (Catmull-Rom), the kernel already used by `WavetableOscillator`; extract it into a shared
   `Hermite4` helper in `Sambient.Dsp` (no behaviour change; existing wavetable tests guard it) and reuse the windowing/interp
   conventions of `GrainFx`. Reverse playback (backtide) is the same code with a negative increment.
5. **Slice-change continuity**: weights `(1-f, f)` make scanning across boundaries continuous by construction. Only a jump of more
   than one slice per sub-block (abrupt HARMONIC change, preset change) uses a 5 ms output crossfade, the dip-and-return pattern
   `SynthVoice` already uses for structure changes.
6. **Anti-aliasing**: upward transposition by `rate > 1` would fold content above 0.5/rate of Nyquist. The voice selects a mip,
   `level = floor(log2(rate))` capped at 2, with a ~0.15 octave crossfade between levels, exactly like the wavetable mip scheme
   (`FadeOctaves`). Downward playback needs no filter (cubic images fall below the data's own band). The sub oscillator uses the
   wavetable mips unchanged.
7. **Sub oscillator**: `_osc[0]` at `note + 12*subOct + detune` with the WAVE table and a fixed mid HARMONIC; skipped when
   BALANCE is fully left.
8. **Mix and output stage**: equal-power balance ramped per chunk (as DRONE/ATMOS2), then the existing SVF -> envelope x velocity x
   LEVEL-LFO -> pan.

A new note starts at the loop start of the current slice with envelope attack. A plucked source's transient is therefore heard
only at HARMONIC = 0; elsewhere it is the sustained part. This is the intended scanning character.

Safety: positions clamped to `[0, loopLen)`, slice index to `[0,255]`, guarded reciprocals, denormal flush as elsewhere; a missing
or rejected source renders silence for the sample part (never garbage) and the layer shows "no source".

## 5. Data structures, memory and loading

- Voices hold a *reference* to a `FluxSource`; no per-voice sample memory. A layer has 16 voices, so per-voice state is a few dozen bytes.
- `FluxBank` owns factory slots (lazy) plus 8 user slots; each slot is a `volatile FluxSource?`.
- **Load pipeline (worker)**: decode (resource / WAV / `UserSample`) -> `SampleDsp` -> `FluxAnalyzer.Build` -> new `FluxSource` ->
  `Interlocked.Exchange` into the slot -> `SlotChanged` raised on the UI thread.
- The audio thread reads the slot once at note-on (`Volatile.Read`) and the voice keeps that reference for its life, so a swap never
  changes a sounding note; new notes use the new source. The old source is reclaimed by the GC on a normal thread; `Render`
  allocates nothing, so the audio thread never triggers collection.
- A swapped-out source can live up to the longest release (20 s for DRONE); worst-case memory = sources currently referenced x ~1 MB.

Memory estimate (4 s region, float32): data 512 KB + mips ~192 KB + tables ~6 KB = ~0.7 MB/source. 12 factory sources lazily loaded:
typically 1-4 MB resident, 8.4 MB if all are used. User sources: 8 x 8 s x 32 kHz x 4 B = ~8 MB worst case (int16 storage with
convert-on-read is a v2 option).

Sample rate: sources are analysed and stored at 32 kHz (= `SampleDsp.TargetRate`); the `srcRate/engineRate` factor makes the engine
rate transparent. The sample part is therefore limited to 16 kHz bandwidth, like the NOISE layer.

## 6. Sources and content plan

Sources
1. **Factory bank** (shipped): target 12 recordings for v1.
2. **User WAV import** via the existing `WavFile` path: mono mix-down, then the analyzer.
3. **Recording** via `SampleRecorder` (AUTO-REC, line in, max 8 s) with a new destination: the completion sink is chosen at `Arm`
   time (default NoiseBank, so NOISE behaviour is unchanged) and may be a `FluxBank` slot.

Licence rules (hard)
- Only (a) recordings we make and release under CC0 / the project licence, or (b) existing material with a verifiable CC0 dedication
  (URL, author, date and file hash recorded in `assets/flux/SOURCES.md`), or (c) audio generated by our own code. No CC-BY, no
  custom "free to use" terms, no sample-pack or commercial-instrument content, no identifiable speech.

Proposed factory sources (names are ours; "synth" = generated offline by a tool in `tools/`):

| # | Name | Character | Route |
|---|---|---|---|
| 1 | BOW1 | bowed string, slow swell | recorded |
| 2 | BOW2 | low bowed, bright scrape | recorded |
| 3 | PLUCK | plucked string, long decay | recorded |
| 4 | HARP | fingered harp-like | recorded |
| 5 | BREATH | breathy flute-like tone | recorded |
| 6 | REED | soft reed / harmonium swell | recorded |
| 7 | BELL | inharmonic metal bell (maybe unpitched) | recorded |
| 8 | GLASS | glass-harmonica sweep | synth (additive) |
| 9 | CHOIR | voice-like "ah" cluster | synth (formant additive, no real voice) |
| 10 | VOWEL | sung-like vowel morph | synth |
| 11 | TINE | electric-tine / bar | recorded |
| 12 | DUST | detuned pad chord with grain | synth |

Voice-like sources are synthesised on purpose: no personality-rights question and a known root. Recorded sources: 24-bit/48 kHz
capture (raw files kept outside the repo), trimmed to 2-6 s, light noise reduction only, 5 ms fades, rendered to 32 kHz mono 16-bit
with the app's own `SampleDsp`, so a shipped file equals what a user import would produce.

Curation tool: `tools/FluxPack` (dotnet CLI) takes a folder of WAVs + `sources.json` (name, root, region hint, licence, author) and
writes the pack. Per-source checklist: loops cleanly at 5 positions, no clicks from -24 to +24 st, level within +-3 dB of the
others, noise floor below -60 dB.

Storage format and size budget
- `factory.bin`: header (magic `SFLX`, version, count) + per source: name (<= 8 chars), root (float), region, sampleRate, frame
  count, int16 mono PCM. Slice tables and mips are **not** stored (analysis is fast and deterministic), so analyzer improvements
  need no re-pack.
- 12 sources x 3 s x 32 kHz x 2 B = ~2.3 MB raw (~2 MB in the DMG, +3 % on a ~70 MB self-contained build). Hard cap v1: 4 MB.

App bundle: `packaging/macos/package.sh` publishes `src/Sambient.App` self-contained, copies the output into `Contents/MacOS` and
ad-hoc signs with `codesign --deep`. Simplest signing-safe route: an **embedded resource** (`<EmbeddedResource Include="Flux/factory.bin"/>`,
read through `GetManifestResourceStream`); no change to `package.sh`, works for `dotnet run` and tests. If the pack outgrows the
budget, switch to loose files in `Contents/Resources/flux/` with one `cp -R` line in `package.sh`; the loader tries the resource
first and the file path second, so both layouts stay valid.

Project files
- Factory sources are referenced by id and name only (`"fluxSource": "F:BOW1"`). An unknown id (newer project in an older app) gives a
  warning ("FLUX source BOW9 not found") and the layer plays its sub oscillator only.
- User sources (U1..U8) are embedded like noise samples today: int16 PCM base64 in `fluxSources`
  `{ "slot", "name", "sampleRate", "root", "region", "data" }`. 8 s mono = 512 KB -> ~680 KB base64 each; 8 slots cap FLUX at ~5.5 MB
  per project, which brings forward the zip container already named in the `ProjectFile` doc comment.
- Root and region are stored so reopening never re-runs detection with different results.

## 7. Persistence and backward compatibility

- `Structure.Flux = 6` is **appended**; existing numbers are untouched, old files never contain 6.
- New params are appended to `ParamId`; `ProjectFile` writes params by stable name and ignores unknown names, so a newer file in an
  older build drops them. The older build clamps Structure to 5 (ATMOS2), which is a surprising sound; the existing "newer version"
  warning path should say so (Q9). `ProjectFile.Version` stays 1 (additive content only); bump to 2 only when the container becomes a zip.
- Old project in the new app: new params default (source 1, loop MED, sub 0); sound identical to today. The writer emits `fluxSources`
  only when non-empty, so non-FLUX projects stay byte-identical (golden tests).
- Layer presets (`LayerPreset`) store sound params by name and work as is. FLUX factory presets live in their own list; the 64 palettes stay unchanged.
- Parameter locks: HARMONIC and MOD locks work as today; `FluxSource` is not lockable in v1 (Q5).
- Every new control gets a Hungarian tooltip (`HelpCoverageTests`) and MIDI learn.

## 8. Classic oscillator budget

A FLUX voice runs up to two slice reads, a loop-crossfade read part of the time and the sub oscillator: about **3 wavetable-oscillator
equivalents** worst case. So `OscillatorCost(Flux) = 3` (like ATMOS1/2) and `OscillatorCount(Flux) = 2` (sample + sub, for the UI).
The cost is flat even with the sub muted so the budget does not move with BALANCE. UNISON costs 4 x 3 = 12 per note, same as ATMOS.
`PolyphonyBudget.SynthCost` and the `LayerModulation` snapshot take their clamp from one constant derived from the enum, so a future
structure cannot be silently clamped away.

## 9. UI changes

Within the compact panel of `docs/ui-redesign.md` (no new drawer, no page growth):
- STRUCTURE selector gets a seventh LED segment (check the OSC row at 1280 px in the headless layout test).
- With FLUX selected, WAVE relabels to SUB WAVE; a **FLUX SRC** stepper (name + searchable list, factory and U1..U8), **SUB OCT**
  (5-step segment) and **LOOP** (SHORT/MED/LONG) appear using the ATMOS2-style context labels. HARMONIC -> POSITION, MOD RATE ->
  SCAN RATE, MOD DEPTH -> SCAN WIDTH, BALANCE -> SMP<>SUB.
- **Slice view** in the spectrum-analyzer slot (toggle SPECTRUM | SLICES): custom-drawn overview of the source with the 256 slice
  ticks, the HARMONIC cursor and the scan band. Uses `FluxSource.Overview` plus the layer's scan state published through a lock-free
  struct like `SpectrumTap`.
- LCD: `FLUX BOW1  POS 87  SCAN TRI`; layer strip text `FLUX·BOW1`.
- SAMPLING drawer: TARGET switch NOISE | FLUX (default NOISE), editable detected root, "ANALYSING..." while the worker runs.
- File/Import: "WAV as FLUX source...". Errors (shorter than 0.25 s, silent, unreadable) go to the status line.

## 10. Real-time rules (`docs/hu/fejleszto/valos-ideju-audio.md`)

- `Render` and `FluxOscillator`: no allocation, locks, I/O or virtual dispatch; no `Pow/Exp` in the sample loop (rate per sub-block).
- Source swap by reference exchange only; all array building on worker threads.
- Parameter and source changes never click (5 ms crossfade rule).
- `EngineWarmUp` already loops over `Enum.GetValues<Structure>()`, so FLUX is JIT-warmed automatically, but it needs a source: use
  a tiny built-in synthetic source rather than the factory pack.

## 11. CPU budget (estimate, to be confirmed by a benchmark in M-F1)

A wavetable oscillator sample is roughly 25-35 cycles. A FLUX voice sample: 2 slice reads (~15 each) + average loop crossfade (~8) +
sub (~30) + balance (~3) = ~70-80 cycles, about 2.5x one wavetable oscillator. At 48 kHz one voice is ~3.6 M cycles/s, roughly
0.12 % of a 3 GHz core (SVF and envelope cost the same as today). Classic budget worst case: 11 FLUX voices (34/3) = ~1.3 % of a core.
Unbudgeted worst case, 64 FLUX voices = ~7.7 % of a core. Sources are < 1 MB and L2-resident. Targets: one FLUX voice <= 3x a PAD1
voice in the benchmark; 64 voices render a 512-frame block in < 1.5 ms on the reference Apple silicon laptop (budget 10.7 ms).

## 12. Test plan

- **Analyzer**: 256 slices, starts strictly increasing and zero-crossing aligned (|s| < 0.01 for pitched sources), loop lengths a multiple of the period,
  gains finite within 0.25..4, deterministic output.
- **Pitch detection**: synthetic harmonic tones 55-1760 Hz within +-2 cents; at 20 dB SNR within +-8 cents; noise flagged unpitched; stored
  factory roots agree with detection within 15 cents.
- **Playback pitch accuracy**: render every factory source at notes 36/60/84 and measure f0 within 3 cents (pitched sources).
- **Zero allocation**: `GC.GetAllocatedBytesForCurrentThread` over 200 blocks with FLUX voices, MOD running and source swaps on another
  thread (existing `VoiceModeTests`/`PatternTests` pattern) must be 0.
- **Click audit**: HARMONIC swept 0->127 in one block, mid-note source swap, FLUX<->ATMOS2 structure switch, LOOP changes, UNISON retrigger,
  10 s sustained loop (no discontinuity at any wrap); threshold from the signal's own slew, reusing the WAVE-crossfade click helper.
- **Aliasing**: sine-like source at +36 st, non-harmonic energy above fs/2 - 1 kHz < -60 dB (matches the wavetable mip test).
- **Round trip and compatibility**: current golden projects load unchanged; a project with 2 user FLUX sources round-trips exactly (samples,
  root, region, name); `fluxSources` absent when unused; an unknown structure value loads with a warning.
- **Budget**: `PolyphonyBudgetTests` with FLUX layers (cost 3, steal order unchanged, UNISON group kill).
- **Threading stress**: 10 000 source swaps while 16 voices render: no exception, no NaN, final output equals the last source.
- **UI**: headless page-jump regression and `HelpCoverageTests` updated for the new controls.
- Manual listening checklist per source (clean loops at 5 positions, smooth scan, backtide both directions, sub blend, UNISON/ARP/CHORD).

## 13. Milestones (PR-sized steps)

1. **M-F0** this design; decide the open questions.
2. **M-F1 DSP core**: `Hermite4` extraction, `FluxSource`, `FluxAnalyzer` (slicing, alignment, gain, mips, YIN), unit tests, benchmark. No engine wiring.
3. **M-F2 oscillator + voice**: `FluxOscillator`, `Structure.Flux`, `StructureInfo`/budget/clamp constant, appended `ParamId`s, `SynthVoice`
   Flux path (scan, loop, sub, balance); engine tests (zero alloc, click audit, pitch, budget) with test-injected sources.
4. **M-F3 bank and loading**: `FluxBank`, lock-free swap, `factory.bin` loader + `tools/FluxPack`, first 3 sources, lazy load, warm-up.
5. **M-F4 persistence**: `fluxSources` in `ProjectFile`, `PatternJson`/`LayerPreset` names, compatibility tests.
6. **M-F5 UI**: structure segment, SRC/SUB/LOOP controls, relabels, LCD, tooltips, headless tests.
7. **M-F6 user sources**: WAV import, SAMPLING target, root editing, progress and errors.
8. **M-F7 slice view and content pass**: remaining sources, `SOURCES.md`, listening checklist, `package.sh` size gate (pack <= 4 MB).
9. **M-F8 polish**: factory FLUX layer presets, optional velocity-to-start, user docs (EN + HU).

## 14. Open questions for the user

1. **Scope**: 12 sources for v1, or ship with ~6 and add more later?
2. **Unpitched sources** (bell, dust): plain tape transposition from C4, or require the user to set a root?
3. **Sub octave control**: new appended `SUB OCT` param (recommended), or fold +-2 oct into DETUNE/PITCH to avoid a new control?
4. **Factory pack form**: one embedded `.bin` (recommended, signing-safe) or loose WAVs in `Contents/Resources`?
5. **Parameter locks**: should `FluxSource` be lockable per step (needs a swap-safe path) or stay a layer setting in v1?
6. **Stereo sources**: mono only (recommended) or keep two channels (memory x2, extra reads)?
7. **Content creation**: who records the acoustic sources? If nobody can, are all-synthesised sources acceptable for v1?
8. **Oscillator cost**: flat 3 (recommended) or 2, plus 1 only while the sub is audible?
9. **Older builds opening FLUX projects**: accept the ATMOS2 fallback, or mute the layer with a warning?
10. **Naming**: keep "FLUX" in the UI, or pick another label to stay clear of any trade name?

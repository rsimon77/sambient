# Sambient UI redesign — hardware-style compact panel (approved concept)

Goal: the app looks and works like a real synthesizer front panel, compact enough to fit a ~1280×800 window at 100 % without
page scrolling, with a user-selectable UI scale. Original design — no trade dress of the original hardware (no copying of its panel graphics,
colours or layout proportions); Sambient's own look.

## Look
- Matte anthracite panel, silk-screen style labels (small caps, letter-spaced), thin printed section outlines.
- Knurled knobs with a value ring (existing Knob control restyled; keep all behaviour: drag, shift-fine, wheel, double-click
  reset, MIDI learn, pickup hint, tooltips).
- LED buttons (state LED dot + label), segmented LED selectors for list parameters (structure, voice mode, filter type,
  LFO shape/assign/trig, reverb/FX type, temperament, step note …) — list parameters become steppers/knobs/LED segments
  rather than dropdowns where the option count is small; long lists (32 WAVEs, 24 LFO shapes) keep a compact stepper
  (◀ name ▶) with a click-to-open list.
- Green LCD display (monospace): current palette (B1-03 GLASSARP), selected layer, and the last touched parameter's
  name and value (shown for ~2 s after a change, then back to the palette / BPM line).

## Layout (top to bottom, no page scrolling at 100 % / 1280×800)
1. Header row: LCD display · transport LED buttons (PLAY, STOP, NAT, REC, OVR, PRM REC, METRO, SONG) · BPM · project
   name + project menu (New / Open / Recent / Save / Save As / Revert / Import…) · master VOL knob.
2. Layer strips ×4 (L1..L4): select LED (red = selected), mute, structure·wave short text, LEVEL / PAN / REV / SHIM knobs
   (small), voice count / OSC budget indicator.
3. Selected-layer voice section in knob rows: OSC (WAVE, HARMONIC, STRUCTURE, PITCH, DETUNE, BALANCE, MOD RATE, MOD DEPTH,
   MOD SHAPE) · FILTER/ENV (TYPE, CUTOFF, RESO, ATTACK, RELEASE, VELO, OCTAVE) · LFO1 · LFO2 (SHAPE, ASSIGN, TRIG, RATE,
   DEPTH, mini preview) · VOICE (MODE + context knob: GLIDE / UNI DETUNE / ARP TYPE+NOTE+DICE). Context labels keep
   working (ATMOS2 RATIO/FEEDBK/FM AMT, noise layer NOISE↔SAMPLE, LOOP/SHOT, LN.IN).
4. Sequencer strip: 16 LED step buttons + page LEDs, LENGTH / NOTE / RND, playhead; a drawer selector next to it.
5. Drawer (one panel at a time, same place, collapsible): STEPS detail · PIANO ROLL · PATTERNS (8×16 browser) · SONG
   (chain / relaxation) · TUNING · MIDI (Views/MidiPanel) · SAMPLING (Views/SamplingPanel: line in + recording) ·
   KEYBOARD (on-screen piano + HOLD). Selected drawer persisted.
6. FX row: REVERB (type, mix) · MASTER FX (type, speed, amount with per-type labels) · PATTERN (PTN LVL, PRE/POST).
7. Status bar: audio info, Launchkey/MIDI status, voices, meters.

## UI scale
- Settings + View menu: 80 %, 90 %, 100 %, 110 %, 120 %, 135 %, 150 %; Cmd + `+` / Cmd + `−` / Cmd + `0`; persisted in
  settings.json; applied to the whole window content via a LayoutTransformControl (vector, crisp — not bitmap scaling);
  window min size scales with it.

## Must keep
- Every feature and binding that exists today (no functionality lost), Hungarian tooltips on every control
  (HelpCoverageTests stays green — update its walk to visit every drawer), headless page-jump regression test, keyboard
  shortcuts, on-screen/computer keyboard, MIDI learn, project dirty tracking.

## Additions (header grid, spectrum analyzer, layer presets)
- Header: the project row (name, dirty dot, FILE, AUDIO) is one 26 px row on a common centre line, the file path sits under it.
- Spectrum analyzer (OSC section, right of the knobs): `SpectrumTap` ring buffers in the engine (master output / selected layer,
  lock-free, audio thread writes mono), `SpectrumModel` (8192-point Hann FFT at the 30 Hz tick, 192 log points 20 Hz-20 kHz,
  1/6-octave band power, -90..0 dBFS, attack/release ballistics, peak hold) and the custom-drawn `SpectrumAnalyzer`; LAYER | MASTER
  switch persisted in settings.
- Layer presets (Sambient extra): `LayerPreset` / `LayerPresetLibrary` (sound parameters only; SYNTH for layers 1-3, NOISE for layer 4),
  FACTORY entries derived from the 64 factory palettes, USER entries in `layer-presets.json`; PRESET stepper + searchable list + save /
  rename / delete in the voice-section header, preset name (with "•" when edited) in every layer strip.

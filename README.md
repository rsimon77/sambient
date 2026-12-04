# Sambient

**Ambient szintetizátor macOS-re** — önálló, négyrétegű ambient hanggenerátor és step szekvenszer C# / .NET 11 + Avalonia alapon,
a LIVEN Ambient Ø működése alapján, Novation Launchkey MK3 49 billentyűzettel való játékra.

> *A standalone four-layer ambient synthesizer and step sequencer for macOS (C# / .NET 11, Avalonia), modelled on the workflow of the
> LIVEN Ambient Ø. Documentation is in Hungarian: see [docs/hu](docs/hu/README.md).*

Sambient független, személyes projekt; nem kapcsolódik az eredeti hardver gyártójához, és nem tartalmaz gyári adatot (firmware-t,
mintákat, preseteket).

## Fő funkciók

- **4 réteg:** L1–L3 BlendWave wavetable szinti (32 WAVE × 128 HARMONIC pozíció, sávkorlátozott morfolás), L4 zaj- / minta- / line-in réteg.
- **7 struktúra** (DRONE1/2, PAD1/2, ATMOS1/2: Yin/Yang oszcillátorpárok, ring mod, FM) saját MOD LFO-val; a hetedik a **FLUXY**: szeletelt mintás oszcillátor 12 gyári (kódból szintetizált) forrással és 8 saját WAV-hellyel, lásd a [22. fejezetet](docs/hu/22-fluxy.md).
- **Szűrő és burkoló:** OFF/LPF/HPF/BPF szűrő, AR burkoló. Hangmódok: POLY, MONO, LEGATO, UNISON, ARP, valamint HOLD.
- **Moduláció:** 2 LFO rétegenként, 24 formával és 17 céllal.
- **Effektek:** shimmer reverb (9 típus + MIRAGE), GRAIN szemcsés send-effekt (16 patch, két makrógomb, FREEZE, tempóhoz kötött puffer),  6 master effekt PRE/POST routinggal, vizuális effektlánc élő szintjelzőkkel.
- **Step szekvenszer:**
  - 4 sáv × 64 lépés, P-lockok, tie-ok, valószínűség, többféle felvételi mód;
  - FL Studio-szerű piano roll húzható lejátszófejjel.
- **Pattern-paletták:** 8 bank × 16 pattern, láncolás, song mód, Relaxation mód.
- **Akkordmód:** egy billentyű = egy akkord rétegenként (8 diatonikus és 8 akkordpad-stílus, voicing, fordítás); együtt működik a HOLD-dal, az ARP-pal és a felvétellel, lásd a [19. fejezetet](docs/hu/19-akkordmod.md).
- **Hangolási rendszerek:** tiszta hangolások, Pythagoraszi hangolás, Solfeggio és más rendszerek; master tune.
- **Projektek:** új, megnyitás, mentés, mentés másként, visszaállítás, automatikus mentés és összeomlás utáni helyreállítás.
- **Réteg-presetek:** gyári (köztük 8 FLUXY) és saját presetek, kereshető listával.
- **MIDI:**
  - bármilyen bemeneti port, rétegenkénti csatornák, MIDI out;
  - clock master/slave, program change, knob pickup.
- **Line in és sampling:** felvétel, WAV import/export; a minták (és a FLUXY saját forrásai) a projektfájlba kerülnek.
- **Preset-csomagok:** a `File → Import Preset Pack…` a natív `.sambientpack` fájlokat tölti be; a repóban van egy 30 presetes csomag (`presets/Sambient-Presets-Vol1.sambientpack`), lásd a [21. fejezetet](docs/hu/21-preset-csomagok.md).
- **Ambient Ø import:** a saját LIVEN Ambient Ø pattern-exportjaidat (`.syx` / `.zip`) is be tudod tölteni.
- **Hardveres stílusú, kompakt felület:**
  - LCD kijelző, LED-es gombok, spektrumanalizátor;
  - méretezhető felület (80–150 %), a gyorsbillentyűkről lásd a [17. fejezetet](docs/hu/17-billentyuparancsok-es-beallitasok.md);
  - minden kezelőelemen részletes magyar tooltip.

## Dokumentáció

| | |
|---|---|
| [Felhasználói kézikönyv](docs/hu/README.md) | telepítéstől a hangtervezésen és a szekvenszeren át a hibaelhárításig |
| [Fejlesztői dokumentáció](docs/hu/fejleszto/README.md) | architektúra, valós idejű audio szabályok, tesztek, eszközök, hozzájárulás |
| [PLAN.md](PLAN.md) | az eredeti terv és mérföldkövek |
| [docs/ambient-pattern-format.md](docs/ambient-pattern-format.md) | a Ambient Ø pattern-export formátum (angol) |
| [docs/launchkey-mk3-daw-protocol.md](docs/launchkey-mk3-daw-protocol.md) | Launchkey MK3 DAW mód protokoll (angol) |
| [docs/ui-redesign.md](docs/ui-redesign.md) | a hardveres stílusú felület terve (angol) |

## Letöltés és telepítés

A [Releases](https://github.com/rsimon77/sambient/releases) oldalon minden kiadáshoz van kész macOS-telepítő (DMG), .NET nélkül is fut:

* `Sambient-<verzió>-macos-arm64.dmg`: Apple Silicon (M1 vagy újabb) Macre;
* `Sambient-<verzió>-macos-x64.dmg`: Intel processzoros Macre.

Nyisd meg a DMG-t, és húzd a **Sambient** ikont az **Applications** mappába. Az app nincs Apple-fejlesztői tanúsítvánnyal aláírva, ezért az első indításnál a macOS figyelmeztet; a részletek: [Telepítés és első indítás](docs/hu/01-telepites.md#telepítés-a-kész-dmg-ből).

## Gyors indulás forrásból

Szükséges hozzá egy Mac és a .NET 11 SDK.

```bash
dotnet build Sambient.slnx
```

```bash
dotnet run --project src/Sambient.App
```

```bash
dotnet test Sambient.slnx
```

Az audioeszközök listája:

```bash
dotnet run --project src/Sambient.App -- --list-audio-devices
```

Saját DMG készítése (az `artifacts/` mappába):

```bash
packaging/macos/package.sh 1.0.0 arm64 x64
```

Részletek: [Telepítés és első indítás](docs/hu/01-telepites.md).

## Állapot

| Mérföldkő | Tartalom | |
|---|---|---|
| M0 | projektváz, PortAudio kimenet, Avalonia ablak, Launchkey felismerés | ✅ |
| M1 | BlendWave wavetable motor, első szinti réteg, képernyős billentyűzet | ✅ |
| M2 | 4 réteg, shimmer reverb, 6 master FX, 32 WAVE, zajtextúrák | ✅ |
| M3 | struktúrák, MOD LFO + 2 LFO, hangmódok, HOLD | ✅ |
| M4 | step szekvenszer, P-lockok, pattern-paletták, hangolások | ✅ |
| M5 | projektek, automatikus mentés, kattanásmentesítés | ✅ |
| M6 | piano roll | ✅ |
| M7 | magyar tooltipek minden kezelőelemen | ✅ |
| M8 | Ambient Ø import, MIDI (clock, program change, MIDI out), line in és sampling, extrák | ✅ |
| M9 | hardveres stílusú UI, UI méretezés, MIDI és SAMPLING panel, spektrumanalizátor, réteg-presetek, effektlánc | ✅ |
| M10 | FLUXY: szeletelt mintás struktúra, 12 gyári forrás, saját WAV-források, gyári FLUXY presetek | ✅ |
| később | Launchkey MK3 DAW mód, pontosabb Ambient Ø dekódolás | ⏳ |

## Projektszerkezet

| Projekt | Feladat |
|---|---|
| `src/Sambient.Dsp` | oszcillátorok, wavetable-ök, szűrők, burkolók, effektek, zajok |
| `src/Sambient.Engine` | rétegek, hangok, audiomotor, moduláció, hangolás, mérők |
| `src/Sambient.Seq` | szekvenszer, pattern-paletták, projektek, presetek, Ambient Ø import, preset-csomagok |
| `src/Sambient.Audio` | PortAudio (CoreAudio) ki- és bemenet |
| `src/Sambient.Control` | MIDI, Launchkey MK3, beállítások helye |
| `src/Sambient.App` | Avalonia felület, MVVM, súgórendszer |
| `tests/` | xUnit és fej nélküli (headless) Avalonia tesztek |
| `tools/` | MidiProbe; WaveDump (renderelés, preset-hangerő, Ambient Ø dump); NoiseDump; PresetPack (a 30 presetes csomag generátora, minőségi kapuk, demó-renderelés) |

## Licenc és jogok

Személyes használatra készült projekt. A „LIVEN” és „Ambient Ø” nevek a jogtulajdonosuk védjegyei; csak a
kompatibilitás leírására szerepelnek. A repó nem tartalmaz és nem is fogad el firmware-fájlt, gyári vagy felhasználói
`.syx` exportot vagy hangfelvételt.

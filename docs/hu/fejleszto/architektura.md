# Architektúra

## Projektek és felelősségük

| Projekt | Felelősség | Fontosabb típusok |
|---|---|---|
| `src/Sambient.Dsp` | tiszta DSP, hangmotor-függés nélkül: wavetable-ök, szűrő, burkoló, LFO, zaj-textúrák, reverb és master FX, paraméter-görbék | `WavetableBank`, `WavetableOscillator`, `StateVariableFilter`, `ArEnvelope`, `ShimmerReverb`, `MasterFx`, `ParamCurves`, `SmoothedValue`, `BackgroundBuilder`, `NoiseBank`, `SampleRecorder` |
| `src/Sambient.Audio` | PortAudio-kimenet és -bemenet, SPSC gyűrűpuffer a bemenethez | `IAudioCallback`, `PortAudioOutput`, `PortAudioInput`, `InputRing` |
| `src/Sambient.Engine` | rétegek, hangok, mixer, reverb-küldések, master FX, paramétertár, eseménysor | `AudioEngine`, `ParameterStore`, `ParamTable`, `EngineEventQueue`, `SynthLayer`, `NoiseLayer`, `PolyphonyBudget`, `NoteRouter`, `ChordMapper`, `LineInput`, `SpectrumTap`, `EngineMeters`, `EngineWarmUp` |
| `src/Sambient.Seq` | lépésszekvenszer, pattern palette-ek, projektfájl, importer | `Sequencer` (UI-oldal), `SequencerCore` (audio-oldal), `PatternPalette`, `PatternBank`, `Project`, `ProjectFile`, `LayerPresets`, `Import/*` |
| `src/Sambient.Control` | MIDI (portok, útvonalválasztás, clock, MIDI learn térkép), Launchkey-felismerés, felhasználói adatmappák | `MidiHub`, `MidiMap`, `PickupLatch`, `PortWatcher`, `LaunchkeyMk3Detector`, `AppDataPaths` |
| `src/Sambient.App` | Avalonia felület, MVVM, súgó (tooltip) rendszer | `MainViewModel` (partial fájlok), `Views/*`, `Controls/*`, `Help/*`, `Projects/ProjectSession`, `PianoRoll/*`, `FxChain/*` |
| `tests/*` | xUnit tesztek (lásd [tesztek-es-eszkozok.md](tesztek-es-eszkozok.md)) | |
| `tools/*` | parancssori eszközök: `Sambient.WaveDump`, `Sambient.NoiseDump`, `Sambient.MidiProbe`, `Sambient.PresetPack` | |

### Függőségi irány

A `ProjectReference`-ek a `.csproj` fájlokból:

```mermaid
graph TD
    App[Sambient.App] --> Engine[Sambient.Engine]
    App --> Audio[Sambient.Audio]
    App --> Control[Sambient.Control]
    App --> Seq[Sambient.Seq]
    Control --> Seq
    Seq --> Engine
    Engine --> Dsp[Sambient.Dsp]
    Engine --> Audio
```

- A `Dsp` és az `Audio` nem függ semmitől a solutionben; a `Dsp` nem ismeri a motort, az `Audio` nem ismeri a DSP-t.
- A `Seq` a motorra épül (a szekvenszer `IEngineSequencer`-ként a motor `Render`-éből fut), a `Control` a `Seq`-re (a MIDI-hub a
  szekvenszert is vezérli és `ISeqMidiSink`-ként fogadja a kimenő jegyeit). Tehát a `Control` tranzitíven látja a motort.
- Az `App` az egyetlen, amely ismeri az Avaloniát. A `Control` és `Seq` UI-függetlenek, ezért headless tesztelhetők.
- `Directory.Build.props`: közös beállítások (`net11.0`, `Nullable`, `AllowUnsafeBlocks`); a `Sambient.Dsp`, `Engine`, `Seq` és
  `Audio` projekt `Optimize=true`-val fordul Debugban is.

## Adatfolyam

```mermaid
flowchart LR
    UI[UI szál: knobok, billentyűk] -->|Set / SetParam| PS[(ParameterStore)]
    MIDI[MIDI driver szál: MidiHub] -->|NoteOn/Off, CC| Q{{EngineEventQueue<br/>MPSC, lock-free}}
    UI -->|NoteOn/Off| Q
    MIDI -->|CC a knobra| PS
    UI -->|Palette, transport| SC{{SeqCommand sor<br/>MPSC}}
    PS --> R
    Q --> R
    SC --> R
    subgraph AT[Audio szál: AudioEngine.Render]
        R[események + szekvenszer] --> L[4 réteg: hangok] --> S[küldések] --> RV[ShimmerReverb] --> FX[master FX / PTN LVL] --> OUT[VOL + soft clip]
    end
    OUT --> PA[PortAudioOutput]
    OUT -. SpectrumTap / EngineMeters .-> UI
```

### ParameterStore és eseménysor

- `ParameterStore` (`src/Sambient.Engine/Parameters.cs`) sima `float` tömb `[réteg, ParamId]` indexszel; író: UI/MIDI szál
  `Volatile.Write`-tal, olvasó: az audio szál `Volatile.Read`-del. Nincs zár, nincs allokáció a konstruktor után.
- **P-lock overlay**: minden rétegparaméternek van *alap* (base) értéke és opcionális *felülírása* (override). `Get` az **effektív**
  értéket adja (override, ha van; különben base) – ezt olvassa a motor és a rétegek. `GetBase` mindig az alapértéket – ezt mutatják a
  knobok és ezt menti a pattern. `Set` mindig a base-t írja; override-ot (`SetOverride` / `ClearOverride` / `ClearOverrides`)
  csak a szekvenszer ír az audio szálon. A globális paramétereknek nincs overlay-ük.
- `ParamTable` (ugyanebben a fájlban) a tartomány/alapérték/egész-e metaadat; a `Clamp` NaN-t is kezel.
- `EngineEventQueue` (`EngineEventQueue.cs`): korlátos **MPSC** lock-free sor (Vyukov-féle szekvenciaszámos slotok), 1024 slot,
  teli sornál az esemény elvész és a `Dropped` számláló nő (a UI státuszsorban megjelenik). Producer: bármely szál; consumer: kizárólag az audio szál.
  (A `PLAN.md` SPSC gyűrűpufferről ír; a megvalósítás több producert is enged, mert a UI és a MIDI szál is küld jegyeket.)
- A `NoteRouter` dönti el, melyik rétegre megy a jegy (kiválasztott réteg, vagy MIDI csatorna szerint), és megjegyzi, hova ment a note-on,
  hogy a note-off ugyanoda menjen.
- A `ChordMapper` (`ChordMapper.cs`) a `SynthLayer`-ben a `VoiceModeController` **előtt** áll: a billentyűből (UI / MIDI) akár 8 hangot állít elő,
  forrásbillentyűnként megjegyzi a keltett hangokat (+ hangonkénti referenciaszámláló a közös hangokhoz), így a note-off pontosan azokat engedi el,
  akkor is, ha közben a stílus változott. A szekvenszer lejátszása (`SeqNoteOn`) megkerüli. A `NoteRouter` ugyanazzal a tiszta `ChordMapper.ExpandFor`
  függvénnyel mondja el a felvevőnek (`Listener`) a kibontott hangokat. A kibontás allokációmentes (`stackalloc`, statikus táblák).

### Az AudioEngine renderelési lánca

`AudioEngine.Render` (`src/Sambient.Engine/AudioEngine.cs`), blokkonként:

1. az eseménysor kiürítése (`Dispatch`);
2. a szekvenszer `BeginBlock`; majd ciklusban: `ProcessDueEvents` → a blokk a következő szekvenszer-esemény előtt megszakad
   (`SamplesToNextEvent`) → `ApplyGlobals` → `RenderChunk` → `MixPost` → `Advance`;
3. `RenderChunk`: 4 réteg (`ILayer.Render`, szint/pan után) → mute → **dry** busz + **reverb-send** busz + **shimmer-send** busz
   (a küldések level és pan után) → line-in direkt mix → **`GrainFx.Process`** (a GRAIN send busz → szemcsefelhő; a visszatérés a dry buszhoz, és `GrainToReverb`-bel skálázva a reverb bemenetére is kerül) → `ShimmerReverb.Process` → wet visszaadás;
4. **FX routing**: POST (alap) = `MasterFx` a pattern level (`PTN LVL`) után; PRE = a master FX előtte. Kapcsolásnál a master
   ~8 ms-ra lehalkul (duck), a sorrend a csendben cserélődik;
5. line-in bypass rész, master VOL (`ParamCurves.LevelGain`, simítva), `SoftClip` (−3 dBFS térd, tanh), `MasterTap` írás.

Az `AudioEngine` implementálja az `ISequencerHost`-ot. A callback blokkmérete az eszköztől függ, ezért a motor a blokkot
legfeljebb `MaxBlock = 4096` frame-es darabokra bontja (a busz-pufferek erre vannak méretezve). Mintavételi frekvenciaváltáshoz **új motort** kell létrehozni (nem valós idejű módon), a
`ParameterStore`, `WavetableBank` és `NoiseBank` megosztható (így csinálja az `OpenStream` a `MainViewModel`-ben).

### Szekvenszer

Két fél, `src/Sambient.Seq`:

- **`Sequencer`** (UI-oldal, bármely nem-audio szál): a szerkeszthető `PatternPalette` modell (egy rövid zár alatt), felvétel,
  bank/lánc/Relaxation kezelés. Minden szerkesztés után új, változtathatatlan `CompiledPattern` készül (allokáció itt megengedett),
  amelyet `PreparedPalette.Republish` egyetlen `Volatile.Write` referenciacserével publikál. A paletták betöltése és a transport
  parancsok egy lock-free `MpscQueue<SeqCommand>` soron érkeznek (`src/Sambient.Seq/SeqCommandQueue.cs`).
- **`SequencerCore`** (audio-oldal, `IEngineSequencer`): pályánként dupla pontosságú mintaszámláló a következő lépéshatárig, a
  tört minták átvitelével, így a lépések a pontos mintán szólalnak meg, drift nélkül. A pattern-ciklus a leghosszabb pálya
  ciklusa (vagy az explicit `PatternBars`); a transzponálás, a sorba állított paletta-váltás, a lánc-ismétlés és a Relaxation-fade
  a ciklushatáron történik. Nem allokál.
- A szekvenszer a pozíciót, állapotot `volatile` mezőkön publikálja a UI felé; a UI a 30 Hz-es időzítőben hívja a `Poll()`-t.
- **P-lock**: a lépés zárolt paraméterei a lépés játszása közben `SetOverride`-dal kerülnek a store-ba (`SequencerCore`), a
  lépés végén `ClearOverrides`. Ezért a UI-nak mindig `GetBase`-t kell használnia. Ha a PRM REC be van kapcsolva, a
  `Sequencer.SetLayerParam` az élő paramétermozgást P-lockként rögzíti (`LockRules.IsLockable` szűri a nem zárolható paramétereket).

### PatternBank, Project, ProjectSession

- `Project` (`Project.cs`): a felhasználó teljes anyaga memóriában: 128 palette (8 bank × 16), a song-láncok, a projektbeállítások és
  a saját NOISE-minták. Banks 1–4 a gyári presetek másolata, 5–8 INIT. „Dirty” jelölést és `Changed` eseményt ad. Szálbiztos.
- `PatternBank` a `Project` slotjait mutatja bank/slot (0-alapú) címzéssel; mentéskor csak a memóriabeli projektet módosítja.
- `ProjectFile` a `.sambient` fájl (verziózott JSON, tűrő olvasó: ismeretlen mezőket figyelmen kívül hagy, a hibás palettából INIT lesz
  figyelmeztetéssel); a palette-ek formátuma `PatternJson`. A paraméterek **név szerint** íródnak (`Enum.GetValues<ParamId>()`), ezért új
  paraméter felvétele nem töri a régi fájlokat (a hiányzó érték alapértékre áll).
- `ProjectSession` (`src/Sambient.App/Projects/ProjectSession.cs`): UI nélküli projektkezelő: induláskori feloldás (utolsó projekt /
  `Default` / régi fájlok migrációja / új), New / Open / Save / Save As / Revert, a legutóbbiak listája, autosave és összeomlás utáni
  helyreállítás. A helyeket a `ProjectLocations` injektálja, így a tesztek soha nem nyúlnak a valódi mappákhoz.

### MIDI, line-in, spektrum, mérők

- **`MidiHub`** (`src/Sambient.Control/MidiHub.cs`): bemeneti portok (driver szál), csatorna-útvonalválasztás, program change, pitch bend,
  THRU, MIDI OUT (billentyű + szekvenszer jegyek, CC/PC), clock master/slave, active sensing. A szekvenszer az `ISeqMidiSink` felületen át az
  audio szálról csak sorba teszi a kimenő üzeneteket; egy külön munkaszál üríti a sort és futtatja az időzítőket (`Poll`; a tesztek
  szintetikus órával közvetlenül hívják). A CC-ket a hub nem értelmezi: `ControlChange` eseményként a view-model kezeli (MIDI learn,
  `MidiMap`, `PickupLatch`). A `MidiMap` olvasása a MIDI szálon, szerkesztése a UI szálon történik copy-on-write tömbbel.
- **LineIn**: `PortAudioInput` → `InputRing` (SPSC, előtöltés + túlcsordulás-védelem) → `LineInput.Fetch` az engine-chunkonként
  (GAIN, MONO, mérő) → direkt mix, a NOISE réteg LN.IN forrása és a `SampleRecorder`. A `LineInSession` a nem valós idejű vezérlő
  (alapból KI; minden hiba, pl. megtagadott mikrofonengedély, a `Status`-ba kerül, a kimenetet nem érinti).
- **`SpectrumTap`**: az audio szál mono gyűrűt tölt (16384 minta), a UI seqlock-stílusban olvassa, soha nem blokkolva az audio szálat;
  két példány van: `MasterTap` és `LayerTap` (a `SpectrumLayer` által kijelölt réteg). Az FFT a UI oldalon fut (`SpectrumModel`).
- **`GrainFx`** (`src/Sambient.Dsp/Effects/GrainFx.cs`, `GrainPatch.cs`): sztereó körpuffer (1/8 – 1 ütem), legfeljebb 32 szemcse előre lefoglalt készletből; a szemcseállapot a „puffer-író fejtől mért távolság" koordinátáiban él, így egy szemcse sosem keresztezi az írófejet. A paraméterek a szemcse indulásakor rögzülnek (patchváltás kattogásmentes). A 16 gyári patch a `GrainPatches` statikus táblában van; a projekt-szintű felülírásokat a `GrainPatchBank` (név szerint) és a `ProjectFile` `grainPatches` tömbje őrzi. A GRAIN A/B makrók `GrainMacroLink`-ek: a célparamétert normalizált értéken, a méretet és a sűrűséget logaritmikus skálán mozgatják.
- **`EngineMeters`**: 12 mérési pont (rétegek, küldések, grain send, grain kimenet, reverb wet, FX-kimenet, pattern-kimenet, VOL) csúcsértékei lock-free,
  blokkonként publikálva, lassú lecsengéssel; az FX-lánc nézet 30 Hz-en olvassa.

## Az App (MVVM)

- `src/Sambient.App/ViewModels/MainViewModel*.cs`: egyetlen nagy `partial` view-model témák szerint szétbontva:
  `Seq` (transport, lépés-panel, `ApplyLayerParam`), `Patterns` (böngésző, lánc), `Presets` (réteg-presetek, spektrum), `Project`,
  `Midi`, `Sampling`, `Extras` (budget, latch, bend range, DICE), `Tuning`, `PianoRoll`, `FxChain`, `Ui` (fiók, UI-skála, LCD).
  CommunityToolkit.Mvvm (`[ObservableProperty]`, `[RelayCommand]`), fordítási idejű kötések (`AvaloniaUseCompiledBindingsByDefault`).
- A paraméterek `ParamKnobViewModel` / `ParamChoiceViewModel` példányok. Az **összes** rétegparaméter-írás egyetlen úton megy:
  `ApplyLayerParam` → ha egy lépésgomb le van nyomva, közvetlen P-lock; különben `Sequencer.SetLayerParam` (base vagy PRM REC P-lock).
- 30 Hz-es `DispatcherTimer` (`OnTick`): szekvenszer-pozíció, LCD, spektrum, FX-lánc mérők, MIDI-panel, a MIDI-ről érkezett knobértékek
  átvétele (`ApplyPendingMidi` – így nem kell CC-nként dispatcher-poszt).
- `Views/*`: `MainWindow` + a fiók panelei (`SequencerPanel`, `RollPanel`, `PatternBrowser`, `ChainPanel`, `TuningPanel`, `MidiPanel`,
  `SamplingPanel`), `TransportBar`, `LcdDisplay`, dialógusok. `Controls/*`: saját vezérlők (`Knob`, `ChoiceStepper`, `PianoKeyboard`,
  `PianoRoll`, `SpectrumAnalyzer`, `FxChainView`, `WavePreview`, `LfoPreview`, `StructureDiagram`). A zongoragörgő logikája
  UI-típusok nélkül a `PianoRoll/*` mappában van.
- **Súgó-rendszer** (`src/Sambient.App/Help`, névtér `Sambient.App.Tips`): az axaml-ban `help:Help.Topic="knob.harmonic"` csatolt
  tulajdonság rich tooltipet ad; a szövegek a `HelpTexts.Hu.*.cs` fájlokban, stabil témakulcsokkal. A lefedettséget teszt védi
  (lásd [tesztek-es-eszkozok.md](tesztek-es-eszkozok.md)).

## Eltérések a PLAN.md-től és a README-től

- Az eseménysor MPSC (a terv SPSC-t említ).
- A wavetable-ök nem indulásnál, hanem igény szerint, egy közös alacsony prioritású háttérszálon épülnek (`BackgroundBuilder`); a
  `WavetableBank` osztálykommentje még „thread pool”-t említ, de a kód `BackgroundBuilder.Run`-t hív.
- Egy WAVE 11 mip-szintet tartalmaz (`Wavetable.LevelCount = 11`), a terv ≈10-et említ.
- A README állapotsora M4-nél áll; a kódban már van projektfájl, importer, line-in/mintavétel, zongoragörgő és hardver-stílusú felület is.

---
[Fejlesztői tartalom](README.md) · [Felhasználói kézikönyv](../README.md)

# Valós idejű audio

Az audio callback (`IAudioCallback.Render`, `src/Sambient.Audio/IAudioOutput.cs`) a PortAudio saját szálán fut, és egy hangpuffer
idején belül kell végeznie. Egy másik szálból akár egyetlen kihagyott határidő is hallható kattanás. Ez a fájl a szabályokat,
az ezeket betartató megoldásokat és a kapcsolódó tesztelési módszert foglalja össze; minden állítás mellett a forrásfájl szerepel.

## A callback szabályai

Az audio szálon (az `AudioEngine.Render` teljes hívási fáján: rétegek, hangok, szűrők, effektek, `SequencerCore`) **tilos**:

- **allokálni**: `new`, LINQ, lambda-capture, string, boxing. Minden puffer és hangobjektum a konstruktorban készül
  (pl. `AudioEngine`: `MaxBlock * 2` méretű busz-pufferek; `SynthLayer`: 16 előre létrehozott `SynthVoice`; `NoiseLayer`: 8);
- **zárolni** (`lock`, `Monitor`, blokkoló `Wait`) vagy blokkoló hívást végezni;
- **fájl- vagy hálózati I/O-t** végezni, vagy a UI szálra várni.

Amit szabad és amit használunk: `Volatile.Read/Write`, `Interlocked`, előre lefoglalt tömbök, `Span<T>`, `struct`ok
(a `WavetableOscillator`, `SmoothedValue` mutable struct, tömbelemként vagy mezőként tartva), referencia-csere publikáláshoz.

### Szálak közti kommunikáció

| Irány | Eszköz | Fájl |
|---|---|---|
| UI/MIDI → audio: jegyek, pitch bend, sustain | `EngineEventQueue`: korlátos MPSC lock-free sor, 1024 slot, nem allokál; teli sornál eldobja az eseményt és számolja (`Dropped`) | `src/Sambient.Engine/EngineEventQueue.cs` |
| UI/MIDI → audio: paraméterek | `ParameterStore`: `Volatile.Write` / `Volatile.Read`, az audio szál blokkonként (illetve 32 mintás alblokkonként) olvassa | `src/Sambient.Engine/Parameters.cs` |
| UI → szekvenszer-mag | `MpscQueue<SeqCommand>` (256 slot) + változtathatatlan `CompiledPattern`, referenciacserével publikálva | `src/Sambient.Seq/SeqCommandQueue.cs`, `CompiledPattern.cs` |
| audio → UI: spektrum | `SpectrumTap` seqlock-stílusú gyűrű; a UI sosem blokkolja az írót | `src/Sambient.Engine/SpectrumTap.cs` |
| audio → UI: mérők, hangszám, csúcsok | `EngineMeters`, `ActiveVoices`, `PeakLeft/Right`: `Volatile.Write` blokkonként | `src/Sambient.Engine/EngineMeters.cs`, `AudioEngine.cs` |
| bemeneti eszköz → audio | `InputRing`: SPSC gyűrű, előtöltéssel, aluláramláskor csenddel, túlcsordulásnál előreugrással | `src/Sambient.Audio/InputRing.cs` |

A **nem valós idejű** műveletek (wavetable-építés, mintakészítés, projektmentés, MIDI-portkeresés) soha nem az audio szálon futnak.
Ahol az audio szálnak valamilyen nem kész erőforrásra van szüksége, ott nem vár rá: pl. `WavetableBank.Get` a kész táblát adja, ha az
még épül, a SIN.S-t (index 3), ha az sincs kész, `null`-t (`src/Sambient.Dsp/Wavetables/WavetableBank.cs`); a `SynthLayer` a régi
hullámot játssza tovább, amíg az új nem épült meg.

## GC és késleltetési tartalék

- `Program.Main` az első sorában `GCSettings.LatencyMode = GCLatencyMode.SustainedLowLatency` (`src/Sambient.App/Program.cs`).
  Ez csökkenti a teljes (blokkoló) gen2 gyűjtések esélyét; a callback allokációmentessége (fent) a valódi védelem.
- Pufferméret: az app beállítása `AudioBufferFrames` ∈ {128, 256, 512, 1024}, alapértelmezés 512 (`MainViewModel.BufferFrames`,
  `AppSettings.AudioBufferFrames`). Alapértelmezett mintavétel 48 kHz; ha az eszköz nem támogatja, a natív frekvenciájára áll és új motor készül.
- **Késleltetési tartalék**: `PortAudioOutput.Open` a javasolt késleltetést `max(defaultLowOutputLatency, 3 × puffer / mintavétel)` értékre állítja
  (`src/Sambient.Audio/PortAudioOutput.cs`), hogy a menedzselt audio szál rövid megakadása (GC, CPU-versengés) ne ürítse ki az eszköz pufferét.
  A kimenetre `StreamFlags.ClipOff` kerül, a vágást a motor `SoftClip`-je végzi.
- Diagnosztika a callbackben (csak `Interlocked`): `Underflows`, `LateCallbacks` (a két callback közti rés > 1,5 puffer), `MaxRenderMs`,
  `MaxCallbackGapMs`. Az `IAudioDiagnostics` interfészen olvashatók (`src/Sambient.Audio/AudioDiagnostics.cs`), a `ResetDiagnostics()` nullázza őket. Az App a UI-időzítőből fél másodpercenként lekérdezi őket (`DropoutMonitor`, `MainViewModel.Audio.cs`): AUDIO panel DROPOUTS sora, állapotsor-jelzés. Stream-indításkor a callback-rés mérése újraindul (`_lastTs = 0`), így egy eszköz- vagy pufferváltás nem számít kiesésnek.

### Alacsony prioritású háttérszál és JIT-bemelegítés

- **`BackgroundBuilder`** (`src/Sambient.Dsp/BackgroundBuilder.cs`): egyetlen közös, `ThreadPriority.BelowNormal` szál, amely sorban futtatja
  a nehéz, nem valós idejű építéseket (wavetable-ök `WavetableBank.EnsureBuiltAsync`, zajtextúrák `NoiseBank`). Egyszerre egy épül;
  a párhuzamos thread-pool építés hallható kiesést okozott WAVE- vagy paletta-váltáskor.
- **`EngineWarmUp.WarmUp`** (`src/Sambient.Engine/EngineWarmUp.cs`): egy eldobható `AudioEngine`-en ~2 másodpercnyi hangot renderel úgy, hogy minden
  kódút lefusson (struktúrák, szűrőtípusok, LFO-formák, hullámcserék, hangmódok, arp-típusok, reverb/FX-típusok), így a JIT nem az
  audio szálon fordít. Az első WAVE-csere mért költsége 9 ms volt 10,7 ms-os pufferkeret mellett (kommentár a fájlban). A `MainViewModel` konstruktora
  egy külön, `BelowNormal` prioritású `Sambient warm-up` szálon hívja – *nem* a `BackgroundBuilderen`, mert a `WarmUp` megvárja a
  SIN.S és az 1-es zajslot építését, amelyek ott futnak. Az **audio stream csak a bemelegítés után indul** (`OpenStream`),
  mert egy épp fordítás alatt álló metódust elérő callback blokkolódna.
- `Directory.Build.props`: a `Sambient.Dsp`, `Engine`, `Seq`, `Audio` `Optimize=true` Debugban is (a `dotnet run` Debug); optimalizálatlan kód
  a kommentár szerint ~4× annyi callback-időt használ. A `Sambient.Tests` ezen felül `TieredCompilation=false`
  (a rétegzett JIT újrafordítása allokálhat; lásd [tesztek-es-eszkozok.md](tesztek-es-eszkozok.md)).

## Kattogásmentesség

Minden folytonos paraméter simítva változik, és minden szakadásra hajlamos váltás átúsztatott:

| Mi | Hogyan | Hol |
|---|---|---|
| folytonos paraméterek (VOL, PTN LVL, mute, send-ek, line-in) | `SmoothedValue`: lineáris rámpa, 10–20 ms; ugyanaz a cél nem indítja újra a rámpát | `src/Sambient.Dsp/Params/SmoothedValue.cs`, `AudioEngine` konstruktor |
| WAVE-váltás szóló hangban | régi → új keresztúsztatás minden oszcillátorban, 1024 minta (~21 ms) | `SynthVoice.WaveFadeSamples` |
| zajminta-váltás | ugyanígy 1024 minta | `NoiseVoice.SampleFadeSamples` |
| STRUCTURE-váltás szóló hangban | a kimenet 10 ms alatt nullára esik, váltás, 10 ms felúszás | `SynthVoice` (kommentár) |
| hangelvétel (voice steal), budget | a burkoló `Kill` fázisa, ~5 ms, majd az új hang indul | `ArEnvelope.Kill`, `SynthLayer` |
| LFO-alakváltás | ~15 ms-os keresztúsztatás | `src/Sambient.Dsp/Modulation/Lfo.cs` |
| balance | 32 mintás alblokkonként rámpázott érték | `SynthVoice` (kommentár), `SynthLayer.SubBlock = 32` |
| szűrőtípus-váltás | ~15 ms-os keresztúsztatás a régi és az új tap között (új hangnál azonnali) | `src/Sambient.Dsp/Filters/StateVariableFilter.cs` |
| GRAIN patchváltás | a szemcsék paraméterei az induláskor rögzülnek: a régi szemcsék a régi beállítással szólnak le, az újak az újjal indulnak; a FREEZE kikapcsolásakor az írási átmenetet ~6 ms-os le- és felúsztatás simítja | `GrainFx.Process`, `GrainFx.BeginUnfreeze` |
| FX routing PRE/POST | a master ~8 ms-ra lehalkul, a sorrend a csendben cserélődik | `AudioEngine.RenderChunk` (`_duck`) |
| mip-szintek a wavetable-ben | két szint közti rövid keresztúsztatás (0,15 oktáv) | `WavetableOscillator` |
| Stop (kill) | a Release felülírása ~5 ms-ra, nem hirtelen vágás | `SequencerCore.KillVoices` (`KillReleaseKnob`) |
| kimenet | `SoftClip`: −3 dBFS alatt lineáris, felette tanh; NaN → 0 | `AudioEngine.SoftClip` |

Az automatikus ellenőrzés a **click audit**: `tools/Sambient.WaveDump/ClickAudit.cs`. Egy fenntartott textúrán egyetlen paramétert változtat egy ismert
mintán, és a „tüskésség” (második differencia / lokális RMS) arányát méri a változás körül az állandósult állapothoz képest; 6 dB
fölött kattanás. Futtatás: `dotnet run --project tools/Sambient.WaveDump -- --click-audit` (további kapcsolók: lásd
[tesztek-es-eszkozok.md](tesztek-es-eszkozok.md)); regressziós tesztként `tests/Sambient.Tests/ClickAuditTests.cs` használja ugyanezt a kódot.

## Wavetable-ök (BlendWave)

`src/Sambient.Dsp/Wavetables`:

- **32 WAVE × 128 frame**: a `Wavetable` egy WAVE 128 frame-et tartalmaz (`FrameCount`), a HARMONIC 0–127 a frame-index. Minden WAVE egy
  recept (`IWaveRecipe`, `Recipes/*.cs`, a `WaveRecipes` regiszterben); ismeretlen vagy nem implementált index a SIN.S-re (3) esik vissza (`WavetableBank.Resolve`).
- **FFT-sávkorlátozott mipmapek**: minden frame-et a `WavetableBuilder` egy 8192 pontos ciklusból (`CycleResolution`) építi, FFT-vel
  (`Fft`, radix-2, előre számolt twiddle-ök) oktávonként vágja a felharmonikusokat: **11 szint** (`LevelCount`), a k. szint 1024 >> k felharmonikust
  tart meg (a felső 20 % lecsengetve). Egy WAVE ~5,8 MB. Az 1–2. szint (40 Hz alatti hangokhoz) 4× felharmonikus-számú, a többi 8×
  túlmintázott (min. 256), hogy a köbös interpoláció képei halkak legyenek (`Wavetable.TableLength`).
- **Lejátszás** (`WavetableOscillator`): a szint a lejátszott frekvenciából adódik, hogy a felharmonikusok 0,45·fs alatt maradjanak;
  frame-ek között lineáris interpoláció (HARMONIC folytonosan, akár mintánként modulálható), a táblán belül Hermite (Catmull-Rom).
  A tábla változtathatatlan, bármennyi oszcillátor megoszthatja; a mutable oszcillátor-struct nem szálbiztos, egy szálon használandó.
- **Építés**: igény szerint (`WavetableBank.EnsureBuiltAsync`) a `BackgroundBuilder`en; a kész táblát `Volatile.Write` publikálja. A
  motor és a szekvenszer a `SetParam(Wave)` / `RequestWave` hívással kéri az építést. Mivel a SIN.S a tartalék, az `AudioEngine` konstruktora
  mindig elindítja az építését. Egy build ideje a `tools/Sambient.WaveDump --list` kimenetében látható.

## ParamCurves

`src/Sambient.Dsp/Params/ParamCurves.cs`: tiszta, allokációmentes függvények, amelyek a hardveres 0–127 gombértéket fizikai mennyiséggé
alakítják. A leglényegesebbek:

- **`LevelGain`**: 0 → néma, 63,5 → 0 dB, 127 → +6 dB; 0 és 63,5 között **dB-lineáris** −60 dB-ig, az 1 alatti tartományban valódi nullára
  halkul. Ezt használja a réteg LEVEL, a master VOL és a PTN LVL; az FX-lánc nézet dB-kijelzése ugyanezt hívja.
- Idők (`AttackMs`, `ReleaseMs`, `GlideMs`): exponenciális; 64 ≈ 775 ms a 10 s-os tartományban; a DRONE struktúrák release-ének tartománya 20 s.
- `CutoffHz` (70 Hz – 14,4 kHz, exponenciális), `ResonanceQ`, `BandpassOctaves`, `LfoRateHz`, `PanGains` (állandó teljesítményű pán).
- `SendGain`: lineáris 0 → 0, 127 → 1.

Új paraméternél a megjelenített érték és a motor ugyanazt a függvényt használja, hogy a kijelző ne térjen el a hallottól.

## Polifónia

- `SynthLayer`: 16 hang rétegenként (`VoiceCount`); `NoiseLayer`: 8. Hangfoglalás: ugyanaz a hang újra → újrahasznosítja; különben szabad hang;
  különben a legrégebbi *elengedett* hangot, végül a legrégebbi *tartottat* lopja el (~5 ms-os kioltással, utána indul az új hang).
- UNISON: négy hang jegyenként (`SynthLayer.UnisonVoices`), ezért 4 jegy tölti meg a 16 hangot.
- **Klasszikus budget** (`PolyphonyBudget`, opcionális, `GlobalParamId.ClassicBudget`): 34 közös oszcillátor; költség: DRONE 2, PAD 3, ATMOS1 3, ATMOS2 3 (`StructureInfo.OscillatorCost`),
  NOISE 1. Túllépéskor a legalacsonyabb prioritású réteg (L4, majd L3, L2, L1) legrégebbi elengedett, majd legrégebbi tartott hangját kioltja; a frissen
  megszólaltatott jegy sosem áldozat. Kikapcsolva nincs korlát. Determinisztikus és allokációmentes; a UI az „OSC 27/34” felirattal mutatja.
- A `VoiceMixScale = 0,5` (kb. −6 dB) fejteret ad, hogy néhány egyidejű hang ne érje el a `SoftClip`-et.

## Ellenőrzés: allokációmentesség

A callbackre vonatkozó szabályt tesztek védik, `GC.GetAllocatedBytesForCurrentThread()` különbségével, például:
`EngineTests.Render_AllocatesNothing_AfterWarmup`, `EngineMixerTests.Render_AllocatesNothing_AllFourLayers_WithEffects`,
`PatternTests.RenderDoesNotAllocateWhileTheSequencerPlaysPLocksAndAChainSwitches`, `VoiceModeTests.Arp_ZeroAllocationsInRender`,
`FilterEnvelopeTests.Process_DoesNotAllocate`, `GrainFxTests.Process_AndAllSetters_NeverAllocate`, `GrainFxTests.Engine_Render_WithGrain_NeverAllocates`. Új, a callbackből hívott kódhoz érdemes hasonló tesztet írni.

---
[Fejlesztői tartalom](README.md) · [Felhasználói kézikönyv](../README.md)

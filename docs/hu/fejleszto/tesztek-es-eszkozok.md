# Tesztek és eszközök

## Tesztprojektek

| Projekt | Mit tesztel | Megjegyzés |
|---|---|---|
| `tests/Sambient.Tests` | DSP, hangmotor, szekvenszer, projektfájl, importer, MIDI-hub, zaj/minta, click audit | xUnit 2.9.3; referál: Dsp, Engine, Audio, Seq, Control. `InternalsVisibleTo` a `Sambient.Engine`-től |
| `tests/Sambient.Control.Tests` | `LaunchkeyMk3Detector`, `MidiMap`, `PickupLatch` | csak a `Sambient.Control`-ra épül |
| `tests/Sambient.App.Tests` | view-modellek, panelek, súgólefedettség, projektkezelés, zongoragörgő, spektrum | `Avalonia.Headless.XUnit` 11.3.23; referál: App, Seq, Engine |

Futtatás (a repó gyökeréből):

```bash
dotnet test Sambient.slnx                          # mind a három projekt
dotnet test tests/Sambient.Tests                   # csak a motor / szekvenszer / DSP tesztek
dotnet test tests/Sambient.App.Tests               # headless UI-tesztek
dotnet test tests/Sambient.Tests --filter "FullyQualifiedName~ClickAudit"
```

Érdemes a teljes csomagot kétszer lefuttatni egy nagyobb változtatás után: az időzítésre vagy allokációra érzékeny tesztek így fedezik
fel az időnként jelentkező hibákat.

## Konvenciók

### Engine-tesztek soros futtatása és nulla-allokációs ellenőrzések

- `tests/Sambient.Tests/xunit.runner.json`: `"parallelizeTestCollections": false`; a `.csproj` a `CopyToOutputDirectory`-val másolja. A projekt
  kommentárja szerint a nulla-allokációs állítások (`GC.GetAllocatedBytesForCurrentThread()` különbsége) párhuzamos futásnál
  időnként elbuktak, mert más tesztosztályok futása közben egyszeri runtime-allokációk is keletkeztek.
- A `.csproj` `TieredCompilation=false`: a rétegzett JIT (tier-up / OSR) allokálhat a teszt szálon terhelés alatt; így az első hívástól teljesen optimalizált kód fut.
- Az allokációs tesztek mintája: bemelegítő ciklus (JIT) → `before = GC.GetAllocatedBytesForCurrentThread()` → sok `Render` → `Assert.Equal(0, after - before)`
  (`EngineTests.Render_AllocatesNothing_AfterWarmup`; további példák: [valos-ideju-audio.md](valos-ideju-audio.md), „Ellenőrzés” szakasz).
- A click audit eszköz (`tools/Sambient.WaveDump/ClickAudit.cs`) forrásfájlként be van linkelve a `Sambient.Tests` projektbe
  (`<Compile Include="..\..\tools\Sambient.WaveDump\ClickAudit.cs" Link=... />`), ezért a CLI és a regressziós teszt ugyanazt a kódot futtatja.
- Offline renderelésnél a tesztek nem nyitnak audioeszközt: közvetlenül hívják az `AudioEngine.Render`-t; wavetable-re `EnsureBuiltAsync(...).Wait()`-tel várnak.

### Ideiglenes adatmappák: `SAMBIENT_DATA_DIR`, `SAMBIENT_PROJECTS_DIR`

Az `AppDataPaths` (`src/Sambient.Control/AppDataPaths.cs`) a két környezeti változóval felülírható mappát használ (alap: `~/Library/Application Support/Sambient` és
`~/Documents/Sambient`). Az értéket a `MainViewModel` létrehozása **előtt** kell beállítani, mert az útvonalakat az `AppDataPaths` statikus tulajdonságai egyszer oldják fel.
Minden olyan teszt, amely view-modellt, beállítást vagy projektet hoz létre, egyedi ideiglenes mappát használ, és `Dispose`-ban visszaállítja a környezetet,
majd törli a mappát (`HelpCoverageTests.Rig`: `Path.GetTempPath()/sambient-help-<guid>`). A `ProjectSession`-tesztek a `ProjectLocations(dataDir, projectsDir)` rekordot
közvetlenül injektálják (`tests/Sambient.App.Tests/ProjectSessionTests.cs`).
Sosem szabad a tesztből a felhasználó valódi mappáihoz hozzányúlni.

### Headless Avalonia UI-tesztek

- `tests/Sambient.App.Tests/HelpCoverageTests.cs` deklarálja az alkalmazást: `[assembly: AvaloniaTestApplication(typeof(TestAppBuilder))]`, ahol a `TestAppBuilder`
  `AppBuilder.Configure<Sambient.App.App>().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = true })`.
- A UI-t érintő tesztek `[AvaloniaFact]` attribútumot és `[Collection("headless-ui")]` gyűjteményt használnak (a gyűjtemény sorosítja őket, mert egyetlen Avalonia-alkalmazás van).
- A tipikus rig: env változók → `new MainViewModel()` → **`Vm.MasterKnob.Value = 0`** (master hangerő 0) → `new MainWindow { DataContext = Vm, ... }` → `Show()` → 3× `UpdateLayout()`.
  A hangerőnullázás azért kell, mert a view-model elindítja a bemelegítést, utána pedig megnyithatja a valódi audio streamet; a tesztek soha nem indítják a transportot, és nem szólaltatnak meg semmit.
- A teszt végén: `Window.Close()`, `Vm.Dispose()`, környezet visszaállítása, mappa törlése.
- Ha a Mac kijelzője alszik, az élő app nem indul; a headless tesztek ettől függetlenül futnak.

### HelpCoverageTests: minden vezérlőnek súgó kell

`tests/Sambient.App.Tests/HelpCoverageTests.cs` védi, hogy a felhasználói súgó teljes maradjon:

1. `Every_store_topic_has_a_title_and_a_body`: a magyar tábla (`HelpTexts.Hungarian`, > 300 téma) minden bejegyzésének van címe és szövege.
2. `Every_topic_referenced_in_axaml_and_code_exists`: reguláris kifejezéssel végigolvassa a `src/Sambient.App` összes `*.axaml` fájlját (`Help.Topic="..."`, `Help.HeaderTopic="..."`)
   és a `*.cs` kódban a témakulcs-alakú string literálokat (ismert előtag + pont, pl. `"knob.harmonic"`); mindnek léteznie kell a táblában. A teszt a repó gyökerét a `Sambient.slnx` felkeresésével találja meg.
3. `Every_visible_interactive_control_has_a_tooltip` (headless): minden réteg, hangmód és fiók-fül állapotában bejárja a látható, interaktív vezérlőket
   (gomb, kapcsoló, combo, `Knob`, szövegmező, szegmentált lista elem), és mindegyiknek tooltipje kell, hogy legyen (`help:Help.Topic`).
4. `Context_dependent_tooltips_follow_the_state`, `Every_option_entry_has_an_existing_topic`: a kontextusfüggő témák (pl. struktúrafüggő knob, FX-típus) követik az állapotot, a választólisták minden eleméhez létezik téma.
5. Elrendezés-regressziók (a tartalom ablakba fér, paletta/réteg választása nem mozdítja el az elrendezést).

Következmény új vezérlőnél: a `help:Help.Topic` hozzáadása kötelező, és a **magyar** szöveg a `src/Sambient.App/Help/HelpTexts.Hu.*.cs` fájlok egyikében (`Hu(id, cím, szöveg, ...)`, knobhoz `Knob(...)`) szerepeljen;
a duplikált kulcs kivételt dob a statikus konstruktorban. Részletes lépések: [hozzajarulas.md](hozzajarulas.md).

## Parancssori eszközök (`tools/*`)

Mindegyik önálló konzolalkalmazás, a `Sambient.slnx`-ben szerepel. A példák a repó gyökeréből futnak, a kapcsolók a `Program.cs` argumentumfeldolgozásából valók.

### `tools/Sambient.WaveDump`

Offline renderelő és diagnosztikai eszköz; audioeszközt nem nyit. Referál: Dsp, Engine, Seq.

```bash
# implementált WAVE-ek listája: index, név, build-idő, memória, leírás
dotnet run --project tools/Sambient.WaveDump -- --list

# egy WAVE HARMONIC-söprése 0 -> 127 mono 48 kHz WAV-ba (alap: --note 48, --seconds 8)
dotnet run --project tools/Sambient.WaveDump -- --wave 8 --out /tmp/evod.wav --note 48 --seconds 8

# 30 másodperces offline motor-demó (4 réteg, reverb, FX), valamint reverb/FX- és szekvenszer-demó
dotnet run --project tools/Sambient.WaveDump -- --engine-demo /tmp/engine.wav
dotnet run --project tools/Sambient.WaveDump -- --fx-demo /tmp/fx.wav
dotnet run --project tools/Sambient.WaveDump -- --seq-demo /tmp/seq.wav

# a gyári paletták hangosságjelentése (bank 1..4; --bank, --seconds, --out-dir elhagyható)
dotnet run --project tools/Sambient.WaveDump -- --preset-report --bank 1 --seconds 30 --out-dir /tmp/presets

# click audit: egy-egy paraméterváltás kattanás-mérése
dotnet run --project tools/Sambient.WaveDump -- --click-audit
dotnet run --project tools/Sambient.WaveDump -- --click-audit --filter cutoff --flagged --with-reverb
```

`--click-audit` további kapcsolói a `ClickAudit.RunCli`-ből: `--filter <névrészlet>`, `--flagged` (csak a hibásak), `--with-reverb`, `--reverb-only`, `--palettes` (paletta-betöltés tartott hangokkal),
`--diag`, `--solo2 <réteg>`, `--no-rst`, `--bisect <a> <b>`. A határérték alapból +6 dB (`ClickAudit.DefaultLimitDb`).

**Ambient Ø import diagnosztika** (a kimenet a konvertálás során észlelt figyelmeztetéseket is kiírja):

```bash
# egy exportált .syx (vagy zip) mezőinek kiírása, opcionális offline rendereléssel
dotnet run --project tools/Sambient.WaveDump -- --ambient-dump <export.syx|csomag.zip> --render /tmp/out.wav --seconds 20 --solo 2

# a firmware-képben lévő gyári patternek (opcionális --name szűrővel)
dotnet run --project tools/Sambient.WaveDump -- --ambient-factory <firmware.syx> --name ZER0 --render /tmp/zer0.wav --seconds 20
```

Az `--ambient-factory` elutasítja az `AmbientFirmware.MaxFirmwareBytes` (8 MiB) fölötti fájlt. Az eszköz **bemenetként** olvas ilyen fájlokat, de a repóba ilyet nem szabad tenni
(lásd [hozzajarulas.md](hozzajarulas.md), „Publikus repó”). A formátumot a [ambient-pattern-format.md](../../ambient-pattern-format.md) írja le.

Az ismeretlen `--kapcsoló érték` párok az `opts` szótárba kerülnek; egy hibás argumentum esetén az eszköz a `Usage` sort írja és 1-gyel lép ki.

### `tools/Sambient.NoiseDump`

A 8 procedurális zajtextúra (`NoiseTextures.Generate`) listája és exportja; referál: Dsp.

```bash
dotnet run --project tools/Sambient.NoiseDump -- --list                 # slot, név, build ms, RMS, csúcs, varrat-lépés
dotnet run --project tools/Sambient.NoiseDump -- --out /tmp/noise       # 16 bites sztereó 32 kHz WAV-ok (+ 3× ismételt _x3 változat a hurok meghallgatásához)
```

Argumentum nélkül a `--list` az alapértelmezés; `--list --out <mappa>` egyszerre írja ki a táblázatot és a fájlokat.

### `tools/Sambient.MidiProbe`

MIDI portok listázása és Launchkey MK3 felismerés (`MidiPortCatalog`, `LaunchkeyMk3Detector`), opcionálisan a bejövő üzenetek figyelése; referál: Control.

```bash
dotnet run --project tools/Sambient.MidiProbe                   # csak lista + felismerés
dotnet run --project tools/Sambient.MidiProbe -- --listen 10    # 10 másodpercig kiírja a Note On/Off, CC, pitch bend, nyomás üzeneteket (csak fogad)
```

Érvénytelen `--listen` érték esetén `usage: MidiProbe [--listen <seconds>]` és 2-es kilépési kód.

### Az App `--list-audio-devices` kapcsolója

`dotnet run --project src/Sambient.App -- --list-audio-devices` kiírja a kimeneti eszközöket (azonosító, név, alapértelmezett mintavétel, csatornaszám, `DEFAULT` jelölés) és kilép, ablak nélkül.

---
[Fejlesztői tartalom](README.md) · [Felhasználói kézikönyv](../README.md)

## macOS-csomag (DMG) készítése

A `packaging/macos/package.sh` önálló (self-contained) `Sambient.app`-ot és abból DMG-t készít architektúránként:

```bash
packaging/macos/package.sh 1.0.0 arm64 x64
```

* `dotnet publish -r osx-<arch> --self-contained` → `Contents/MacOS`, a `libportaudio.dylib` is bekerül;
* az `Info.plist` a `packaging/macos/Info.plist.in` sablonból készül (verzió, bundle id, `NSMicrophoneUsageDescription` a LINE IN-hez);
* ikon: `packaging/macos/Sambient.icns`, a `make_icon.py` rajzolja csak a Python standard könyvtárával (`python3 -I make_icon.py out.png`, majd `sips` + `iconutil`);
* ad-hoc aláírás (`codesign --sign -`), mert nincs Developer ID; ezért nincs notarizáció sem, a felhasználónak első indításkor jóvá kell hagynia az appot;
* a DMG az `artifacts/` mappába kerül (git-ignorált), mellette a SHA-256 kivonat a kimeneten.

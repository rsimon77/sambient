# Hozzájárulás

## Munkafolyamat

- **Egy ág egy feladathoz**: minden feladat külön feature-ágon készül (az ágak nevei a `mN-téma` mintát követik, pl. `m6-piano-roll`,
  `m9-hardware-ui`, `docs-hu`). Az ágak a `develop`-ból indulnak, és pull requesten át oda kerülnek vissza; a `main` a kiadott állapot. Közvetlenül sem a `main`-re, sem a `develop`-ra nem commitolunk.
- **Pull request**: a leírás összefoglalja a változást és az ellenőrzést; a merge commitként történik (a történetben `Merge pull request #7 from ...`).
- **Nyelvek**:
  - commit üzenetek **angolul** (rövid, tárgyias első sor, pl. „Fix crash when picking a layer preset from the list”);
  - a **kódkommentek angolul** (`/// <summary>` XML-doc a publikus típusokon);
  - a **felhasználói súgószövegek (tooltipek) magyarul**, a `src/Sambient.App/Help/HelpTexts.Hu.*.cs` fájlokban;
  - a dokumentáció (`docs/hu`) magyarul; a már meglévő protokoll- és formátumjegyzetek angolul maradtak.
- **Ellenőrzés commit előtt**: `dotnet build Sambient.slnx` és `dotnet test Sambient.slnx` (lásd [tesztek-es-eszkozok.md](tesztek-es-eszkozok.md)). Hangmotor-módosításnál
  futtasd a click auditot is, és tartsd be a [valos-ideju-audio.md](valos-ideju-audio.md) szabályait.
- A UI-t headless módon vagy ideiglenes adatmappákkal próbáld ki (`SAMBIENT_DATA_DIR`, `SAMBIENT_PROJECTS_DIR`), hogy a saját projektjeid és beállításaid ne sérüljenek.

## Új paraméter lépésről lépésre

A lépések a meglévő paraméterek bekötéséből következnek (példa: `ParamId.ArpProbability`, a „DICE” knob). Rétegparaméterről van szó; a globális paraméter eltéréseit külön jelöljük.

1. **Paraméter felvétele** – `src/Sambient.Engine/Parameters.cs`
   - Új érték a `ParamId` enum **végére** (globálisnál: `GlobalParamId`), XML-doc a mértékegységgel és a tartománnyal.
   - Ugyanabban a fájlban a `ParamTable` megfelelő tömbjébe (`Layer` / `Global`) **ugyanarra a pozícióra** egy `new(min, max, alapérték, egész-e)` sor: a tömb az enum értékével van indexelve,
     eltérés esetén a paraméterek elcsúsznak. A `ParameterStore`, a `Clamp` és a pattern-modell a táblából veszi a tartományt és az alapértéket.
   - A **végére** illesztés azért fontos, mert a palette- és projektfájlok a paramétereket név szerint írják (`PatternJson`: `Enum.GetValues<ParamId>()`), így a régi fájlok betöltődnek, a hiányzó érték az alapértékre áll.
     Nem kell külön mentési kódot írni; a `PatternPalette.CaptureParams` és a betöltés is az enum összes elemén iterál.
2. **Perzisztencia-szabályok átgondolása**
   - Zárolható-e lépésenként (P-lock)? A `LockRules.IsLockable` (`src/Sambient.Seq/PatternModel.cs`) kivétellistája szerint minden paraméter zárolható, kivéve a felsoroltakat
     (Mute, SeqLength, RndStep, TuningKey, StepNote, Structure, VoiceMode). Ha az új paraméter a réteget vagy a szekvenszert állítja át, nem hangot formál, vedd fel a kivételek közé.
   - Része-e a réteg-presetnek? A `LayerPreset.SoundParams` (`src/Sambient.Seq/LayerPresets.cs`) alapból az összes paramétert tartalmazza, kivéve Mute, SeqLength, RndStep, StepNote; kivétel itt adható.
   - Globális paraméternél: ha pattern-szintű, vedd fel a `PatternPalette.PatternGlobals` tömbbe (`PatternModel.cs`); a projekt-szintű beállítások a `ProjectSettings`-ben vannak.
3. **Motor** – a réteg/hang kódja olvassa az **effektív** értéket: `Parameters.Get(layer, id)` (a P-lock overlay miatt, nem `GetBase`). A valós idejű szabályokat tartsd be:
   nincs allokáció/zár; folytonos paramétert simíts (`SmoothedValue`) vagy rámpázz alblokkonként; diszkrét váltást úsztass át. A 0–127 gombérték → fizikai érték leképezése a
   `src/Sambient.Dsp/Params/ParamCurves.cs`-be kerüljön, hogy a motor és a kijelző ugyanazt a függvényt használja. Ha a paraméter változása építést kér (mint a WAVE), azt a `AudioEngine.SetParam` kezeli.
   Ha a hangmódok vagy az `EngineWarmUp` új kódutat kapnak, bővítsd a bemelegítést, hogy az első használat ne az audio szálon fordítson.
4. **View-model** – `src/Sambient.App/ViewModels/MainViewModel*.cs`
   - Publikus tulajdonság + létrehozás a megfelelő helper-rel: `AddKnob` (a kiválasztott réteg szerkesztő-knobja), `AddSelKnob` (a kiválasztott réteg bármely knobja, `_selKnobs`),
     `AddStripKnob` (rétegsáv), `AddGlobalKnob` (globális), `Choice(...)` (felsorolt érték). Példa: `ArpProbabilityKnob = AddSelKnob("DICE", ParamId.ArpProbability, v => $"{v:0}%")` a `MainViewModel.Extras.cs`-ben.
   - A `ParamKnobViewModel` `MidiTarget` neve a paraméter enum-neve. A rétegváltáskor a `_selKnobs` elemeit a `Enum.Parse<ParamId>(k.MidiTarget)` tölti újra a store-ból, ezért a név ne térjen el.
   - A rétegparaméterek **minden** írása az `ApplyLayerParam`-on megy át (lépésgomb lenyomva = közvetlen P-lock, egyébként `Sequencer.SetLayerParam`); a helperek ezt már használják. Közvetlenül `Engine.SetParam`-ot ne hívj a UI-ból.
   - Globális knobnál a `MainViewModel.Seq.cs` palette-betöltő blokkjába is vedd fel a `.Load(_params.Get(...))` sort, hogy a paletta váltásakor a knob frissüljön.
   - A kijelzett szöveg formázója (`Func<double,string>`) használja a `ParamCurves` függvényeit.
5. **MIDI-célpont** (ha MIDI learn-nel kezelhető legyen) – `src/Sambient.Control/MidiTargets.cs`: új `const string`, és vedd fel a `Layer` vagy `Global` listába. A kötés a view-model `_knobsByTarget` szótárán át a knobhoz ér.
6. **Axaml** – `src/Sambient.App/Views/MainWindow.axaml` (vagy az adott panel): `<ContentControl Content="{Binding XyzKnob}" />`. A `ParamKnobViewModel` DataTemplate `Knob` vezérlőt rajzol, és a
   `help:Help.Topic="{Binding HelpId}"` kötést már tartalmazza. Választólistánál `c:ChoiceStepper` a `Topic` kötéssel. Az új vezérlő kerüljön a `Panel.axaml` stílusai szerinti konténerbe (`k80` / `k72`), hogy a méret egyezzen.
7. **Súgószöveg (magyarul)** – a `ParamKnobViewModel.HelpId` alapértéke `"knob." + MidiTarget.ToLowerInvariant()` (pl. `knob.arpprobability`). Ehhez add meg a szöveget a
   `src/Sambient.App/Help/HelpTexts.Hu.*.cs` megfelelő fájljában: `Knob("knob.xyz", "CÍM", "Leírás...", "0 – 127");` (a knob-helper bekapcsolja a MIDI-learn jelzést). Kontextusfüggő témánál a `HelpId` futás közben cserélhető.
   A kulcsok egyediek (a duplikátum kivételt dob), és minden témának kell címe és szövege.
8. **Tesztek**
   - Motor/DSP: `tests/Sambient.Tests` – az alap- és tartományértéket (`ParamTable.Get(...)`, mint `InstrumentExtrasTests` az `ArpProbability`-nél), a hallható hatást (offline `Render`, a kimenet mérése) és szükség esetén az allokációmentességet.
   - Perzisztencia: palette/projekt oda-vissza menetelés (`PatternTests`, `ProjectTests`) és a réteg-preset (`LayerPresetTests`), ha érintett.
   - UI: `tests/Sambient.App.Tests` – a `HelpCoverageTests` automatikusan megbukik, ha az új vezérlőnek nincs `Help.Topic`-ja vagy a témakulcs nem létezik a magyar táblában.
   - Ha a változás csatornán/paraméteren át kattanásveszélyes, vedd fel a `tools/Sambient.WaveDump/ClickAudit.cs` forgatókönyvei közé.
9. **Dokumentáció** – ha a felhasználói viselkedés változik, a [Felhasználói kézikönyv](../README.md) érintett oldalát frissítsd.

## Publikus repó: mit nem szabad commitolni

A repó publikus (`github.com/rsimon77/sambient`), ezért:

- **Soha ne kerüljön be firmware `.syx` fájl** (pl. a LIVEN Ambient Ø firmware-képe), és más gyártói szoftver sem.
- **Felhasználói exportok sem**: Ambient Ø pattern-exportok (`.syx`, `.zip`), saját `.sambient` projektek, felvett vagy importált minták (`.wav`).
- **Referencia-hanganyag sem** (összehasonlításhoz használt felvételek, rendereltek).
- A [Ambient Ø pattern-formátum jegyzete](../../ambient-pattern-format.md) kifejezetten kimondja, hogy a mintaadat nem része a repónak; a tesztek a bemeneteket
  programból állítják elő (pl. `AmbientSyx.Encode` + ideiglenes mappa), a `--ambient-dump` / `--ambient-factory` eszköz pedig csak a saját gépeden lévő fájlokat olvassa.
- A gyári tartalom (nevek, preset-adatok) használata a `PLAN.md` szerint kerülendő; a Sambient saját neveket, presetet és hangmintát használ.

**Védőháló**: a `.gitignore` a build-kimeneteken túl kizárja a `*.syx`, `*.zip`, `*.wav`, `*.flac`, `*.mp3`, `*.aif(f)`, `*.sambient(.bak)` fájlokat és a `_reference/` mappát.
Ez csak védőháló: a `git add` előtt akkor is nézd át a `git status` kimenetét, és ilyen fájlokat ne tarts a repóban (a `git add -f` felülírja a szabályt).

---
[Fejlesztői tartalom](README.md) · [Felhasználói kézikönyv](../README.md)

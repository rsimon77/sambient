# 1. Telepítés és első indítás

A Sambient egy önálló (standalone) macOS ambient szintetizátor: nem plugin, nem kell hozzá DAW, a saját ablakában fut, és közvetlenül a hangkártyára játszik. Ez a fejezet azt írja le, mit kell előkészítened, hogyan fordítsd le és indítsd el, hol tárolja a program az adataidat, és mi történik az első indításkor.

> A Sambient független, hobbi jellegű projekt. A négyrétegű ambient generátorok (pl. a LIVEN Ambient Ø) ihlették, de nincs kapcsolata a gyártójával, és nem tartalmaz tőle származó anyagot.

## Követelmények

| Mi | Részlet |
|---|---|
| Operációs rendszer | macOS, Apple Silicon (M1 vagy újabb) |
| SDK | .NET 11 SDK (a projekt `net11.0`-ra fordul) |
| Hangkimenet | bármelyik CoreAudio kimenet (beépített hangszóró, fejhallgató, USB hangkártya) |
| Opcionális | MIDI-vezérlő (a program a Novation Launchkey MK3 49-hez készült, de bármelyik MIDI-billentyűzet használható), vonali / mikrofon bemenet a mintavételezéshez |

A hangmotor valós idejű, ezért a DSP-t tartalmazó projektek (Dsp, Engine, Seq, Audio) Debug fordításban is optimalizálva készülnek. Így a `dotnet run` alapértelmezett Debug módja sem okoz hallható pattogást a gépek többségén.

## Fordítás és indítás

A repó gyökeréből (ahol a `Sambient.slnx` van):

```bash
dotnet build Sambient.slnx
dotnet run --project src/Sambient.App
```

Az első `build` letölti a NuGet-csomagokat (Avalonia, CommunityToolkit.Mvvm), ezért internetkapcsolat kell hozzá. Ha szeretnéd lefuttatni a teszteket is:

```bash
dotnet test Sambient.slnx
```

Tipp: a program indulás előtt ellenőrzi, hogy a fő kijelző nincs-e alvó állapotban. Ha igen, ezt írja ki: `Display is asleep or unavailable – wake the screen and start Sambient again`, és kilép. Ébreszd fel a képernyőt, és indítsd újra.

### Hangeszközök listázása

Ha nem tudod, melyik kimenetet választja a program, vagy hibát keresel, listázd ki az elérhető kimeneteket (az ablak megnyitása nélkül):

```bash
dotnet run --project src/Sambient.App -- --list-audio-devices
```

Minden sor így néz ki: `[azonosító] eszköznév | default 48000 Hz | max out ch 2`, az alapértelmezett eszköz végén `| DEFAULT` jelzéssel.

## Hangkimenet kiválasztása

A fejléc jobb oldalán van az **AUDIO ▾** gomb. Rákattintva legördül egy panel:

- **OUTPUT DEVICE**: a kimeneti eszköz. Váltáskor az audio-stream újraindul az új eszközzel.
- **BUFFER SIZE (FRAMES)**: 128 / 256 / 512 / 1024 frame. Kisebb puffer kisebb késleltetést ad, de nagyobb az esélye a pattogásnak; a nagyobb puffer megbízhatóbb, de lomhább. Az alapérték 512 (kb. 10,7 ms 48 kHz-en). A kiválasztott puffer megmarad a következő indításra.
- **UI SCALE**: a felület mérete (lásd a [2. fejezetet](02-felulet.md)).
- **Classic polyphony budget (34 shared oscillators)**: kapcsoló a hangszerhez hű, 34 oszcillátoros polifónia-keretre (a rétegek fejezetében részletezve).
- Alatta az állapotsor (pl. `48000 Hz, 512 frames, latency … ms`) és egy rövid emlékeztető a pufferről.

Tipp: az első indításkor a program a **rendszer alapértelmezett kimenetét** nyitja meg. Ha az AUDIO panelen másik eszközt választasz, a program név szerint megjegyzi (a pufferméret mellé, a `settings.json`-ba), és a következő indításkor is azt nyitja meg. Ha az eszköz épp nincs csatlakoztatva, az alapértelmezett kimenet szól, az állapotsor ezt jelzi (`saved output "…" not found`), de a mentett választás megmarad: amint újra bedugod, a következő indításkor ismét azt használja.

Ha az eszköz nem támogatja a 48 kHz-et, a program a saját natív mintavételi frekvenciájára esik vissza, és ezen újraépíti a hangmotort.

## Hol tárolja a program az adataidat?

| Mi | Hol | Tartalom |
|---|---|---|
| Alkalmazás-adatmappa | `~/Library/Application Support/Sambient/` | beállítások, MIDI-térkép, saját layer presetek, autosave |
| Projektfájlok | `~/Documents/Sambient/` | a `.sambient` projektek (az alapértelmezett projekt: `Default.sambient`) |

Az alkalmazás-adatmappa tartalma:

| Fájl | Mire való |
|---|---|
| `settings.json` | felület-beállítások (UI-méret, kiválasztott fül, puffer, MIDI-beállítások, utoljára használt projekt és legutóbbi projektek, LINE IN / sampling beállítások ...) |
| `midimap.json` | a MIDI CC → paraméter hozzárendelések (MIDI learn) |
| `layer-presets.json` | a saját (USER) layer presetek, minden projekt számára közösek |
| `autosave.sambient`, `autosave.json` | az automatikus mentés a hirtelen leállás utáni visszaállításhoz (lásd a [13. fejezetet](13-projektek.md)) |

### Környezeti változók

A két mappa a következő környezeti változókkal írható felül. Ez főleg tesztelésre és kísérletezésre hasznos, hogy ne a valódi adataidhoz nyúlj:

| Változó | Hatás |
|---|---|
| `SAMBIENT_DATA_DIR` | az alkalmazás-adatmappa helye |
| `SAMBIENT_PROJECTS_DIR` | a projektek alapértelmezett mappája |

Példa:

```bash
SAMBIENT_DATA_DIR=/tmp/sambient-data SAMBIENT_PROJECTS_DIR=/tmp/sambient-projects \
  dotnet run --project src/Sambient.App
```

## Az első indítás

Amikor a program elindul, a következő sorrendben keres projektet:

1. Ha az utoljára használt projekt fájlja még megvan, azt nyitja meg.
2. Ha nem, a `~/Documents/Sambient/Default.sambient` fájlt keresi.
3. Ha az sincs, új **Default** projektet hoz létre, és azonnal ki is írja a lemezre. (Ha találja a program régebbi, slotonkénti palette-fájljait az alkalmazás-adatmappa `patterns` almappájában, azokat beolvassa ebbe a Default projektbe; a régi mappához nem nyúl.)

Egy új projektben az 1–4. bank a gyári palette-eket tartalmazza (64 darab), az 5–8. bank pedig üres `INIT` palette-ekkel kezdődik. Az első indításkor tehát azonnal van mit játszani: a fejléc LCD-kijelzőjén az aktuális palette látszik (pl. `B1-01 ...`).

Ha az utoljára használt projekt fájlja hibás, a program a Default projektre esik vissza, és figyelmeztető ablakban megmondja a hibát. Ha a Default fájl is olvashatatlan, új, még el nem mentett Default projekttel indul.

Ha az előző futás nem szabályosan zárult le (pl. összeomlás), és van újabb autosave, a program megkérdezi, visszaállítsa-e a nem mentett változásokat.

### Az első hang

1. Kattints a **PLAY** gombra, vagy nyomd meg a szóközt: a betöltött palette lejátszódik.
2. Vagy nyisd meg a **KEYBOARD** fület a fiókban, és kattints a képernyő-zongorára. A számítógép billentyűzete is zongora: `A W S E D F T G Y/Z H U J K O L P`.
3. Ha MIDI-billentyűzetet csatlakoztatsz, a program magától észleli (a Launchkey MK3-at külön is felismeri), a MIDI részleteket a [14. fejezet](14-midi-es-launchkey.md) tárgyalja.

Folytasd a [felület bemutatásával](02-felulet.md).

---

[← Előző](README.md) · [Tartalom](README.md) · [Következő →](02-felulet.md)

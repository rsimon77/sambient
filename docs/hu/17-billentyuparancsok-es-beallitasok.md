# 17. Billentyűparancsok és beállítások

Ebben a fejezetben egy helyen találod az összes gyorsbillentyűt, a számítógép-billentyűzet zongorakiosztását, a piano roll vezérlőit, valamint a program beállításait és azt, hol tárolja őket. A listát a program is megmutatja: a fejléc **?** gombja megnyitja a gyorsbillentyűk listáját.

> macOS-en a **Cmd** a módosító billentyű; más rendszeren ugyanezek **Ctrl**-lal működnek.

## 1. Globális gyorsbillentyűk

Ezek az ablak bármely pontján működnek, kivéve ha szövegmező (névmező, átnevezés) kapja a billentyűket. Egyik sem zongorabillentyű. Módosító billentyűvel (Cmd, Ctrl, Alt) nem működnek, a Shift csak ott számít, ahol meg van adva.

| Billentyű | Funkció | Hol |
|---|---|---|
| `Szóköz` | Lejátszás / leállítás | Transzport |
| `Shift+Szóköz` | Leállítás természetes lecsengéssel (a hangok a saját release-ükkel cseng ki) | Transzport |
| `R` | Felvétel (REC) be / ki | Transzport |
| `N` | PRM REC (paraméterfelvétel) be / ki | Transzport |
| `M` | Metronóm be / ki | Transzport |
| `←` / `→` | Lépéskurzor mozgatása | Szekvenszer |
| `Delete` / `Backspace` | A kijelölt lépés törlése | Szekvenszer |
| `1` – `4` | Réteg kiválasztása (L1 – L4) | Rétegek |

## 2. Projekt és nézet (File és View menü)

| Billentyű | Funkció |
|---|---|
| `Cmd+N` | Új projekt |
| `Cmd+O` | Projekt megnyitása |
| `Cmd+S` | Mentés |
| `Cmd+Shift+S` | Mentés másként |
| `Cmd +` (Zoom In) | Felület nagyítása a következő lépésre |
| `Cmd −` (Zoom Out) | Felület kicsinyítése az előző lépésre |
| `Cmd 0` (Actual Size) | Vissza 100 %-ra |

macOS-en ezek a rendszer menüsorának **File** és **View** menüjében is megvannak. A **Revert to Saved** és a LIVEN Ambient Ø preset importját végző menüpontnak nincs gyorsbillentyűje. A fejléc **FILE ▾** gombja ugyanezeket a projektparancsokat tartalmazza.

A **View** menü a nagyítási lépéseket (80, 90, 100, 110, 120, 135, 150 %) is felsorolja.

## 3. Számítógép-billentyűzet mint zongora

A billentyűzet **KEYBOARD** fül nélkül is játszik. A kiosztás a kezdősoron (fehér billentyűk) és az efölötti soron (fekete billentyűk) áll:

```
   W E   T Y U   O P        (C# D#  F# G# A#  C# D#)
  A S D F G H J K L         (C  D  E  F  G  A  B  C  D)
```

| Billentyűk | Hangok |
|---|---|
| `A S D F G H J K L` | C D E F G A B C D (az `A` a bal szélső C) |
| `W E T Y U O P` | C# D# F# G# A# C# D# |
| `Z` | Ugyanaz, mint az `Y` (G#), így QWERTY és QWERTZ kiosztáson is működik. |
| `,` (vessző) / `.` (pont) | A billentyűzet oktávja lejjebb / feljebb |

Tudnivalók:

* A számítógép-billentyűknek nincs sebességérzékelésük: a hangok a réteg fix **VELO** paraméterével szólnak.
* Az ismétlődő (auto-repeat) billentyűleütést a program figyelmen kívül hagyja. A felengedéskor az a hang áll le, amelyet a billentyű elindított, akkor is, ha közben oktávot váltottál.
* A Cmd / Ctrl / Alt nyomva tartásakor a zongorabillentyűk nem szólnak.
* Az ablak háttérbe kerülésekor (másik programra váltasz) a program minden hangot elenged.
* A képernyő-zongora a **KEYBOARD** fülön látható (HOLD móddal, oktáv-választóval). Az utolsó oktáv és a láthatóság mentődik.

## 4. Piano roll

A PIANO ROLL vezérlői. A billentyűk akkor számítanak, ha a piano rollra kattintottál (az kapta a fókuszt); egyébként a globális gyorsbillentyűk érvényesek.

| Vezérlés | Funkció |
|---|---|
| Kattintás üres cellára | Hang hozzáadása (húzással a hossza állítható) |
| Hang húzása / a jobb szélének húzása | Mozgatás / átméretezés |
| Jobb klikk vagy söprés | Törlés |
| `Shift`+kattintás | Kijelölés bővítése |
| `Cmd`+húzás | Téglalapos kijelölés |
| `Cmd+A` / `Cmd+C` / `Cmd+X` / `Cmd+V` | Mind kijelölése / másolás / kivágás / beillesztés (az egér alatti lépésre) |
| `Cmd+Z` / `Shift+Cmd+Z` (vagy `Cmd+Y`) | Visszavonás / újra |
| `←` `→` `↑` `↓` | A kijelölt hangok léptetése (↑ ↓ + `Shift` = oktáv) |
| `Delete` / `Backspace` | A kijelölt hangok törlése |
| `Esc` | Folyamatban lévő mozdulat megszakítása, majd a kijelölés megszüntetése |
| `Cmd`+görgő | Időtengely nagyítása |
| `Alt`+görgő | Hangmagasság-tengely nagyítása |
| `Shift`+görgő | Oldalra görgetés |
| Lépésléc alsó csíkja: kattintás / húzás | Lejátszófej mozgatása (`Alt` = lépések között is) |

Ha nincs kijelölt hang, a nyilak és a Delete a globális jelentésüket kapják (lépéskurzor, lépés törlése).

## 5. Egyéb egérparancsok és billentyűk

| Parancs | Funkció |
|---|---|
| Jobb klikk egy knobon | **MIDI Learn** / **Clear MIDI mapping** |
| Jobb klikk egy transzport gombon (PLAY, STOP, REC, PRM REC) | MIDI learn a gombra |
| Jobb klikk a metronóm gombon | Hangerő (0–15) és előszámlálás (0–8) |
| Jobb klikk egy lépésgombon | Lépésmenü |
| Jobb klikk egy palette-en | Betöltés azonnal / mentés ide / init / átnevezés / gyári visszaállítás |
| `Shift`+kattintás a STOP-on | Természetes leállítás |
| `Shift`+kattintás a „Release holds" gombon | Az összes réteg rögzített (HOLD) hangjának elengedése |
| `Enter` / `Esc` névmezőben | Jóváhagy / elvet (projektnév, palette-, WAVE-, presetnév, slot átnevezése) |
| `Esc` párbeszédablakban | Az ablak bezárása (az alapvető, „mégse" jellegű választással) |

Tipp: vidd az egeret bármelyik kezelőelem fölé, és megjelenik a magyar tooltip, amely a gyorsbillentyűt is kiírja, ha van.

## 6. Beállítások

A program beállításai **nem külön ablakban** vannak: a kezelőelemeknél módosítod őket, és a program magától menti. A legtöbb a fejléc **AUDIO ▾** gombjára nyíló panelen vagy a fiók fülein található.

### Mi hol állítható?

| Beállítás | Hol | Alapérték |
|---|---|---|
| **UI SCALE** (felület mérete) | AUDIO ▾ panel; `Cmd +`, `Cmd −`, `Cmd 0`; View menü | 100 % |
| **OUTPUT DEVICE** (kimeneti eszköz, név szerint megjegyzi) | AUDIO ▾ panel | a rendszer alapértelmezett kimenete |
| **BUFFER SIZE** (128 / 256 / 512 / 1024 frame) | AUDIO ▾ panel | 512 |
| **Classic polyphony budget** (34 megosztott oszcillátor) | AUDIO ▾ panel | ki |
| Spektrum forrása (LAYER / MASTER) | Spektrumanalizátor kapcsolója | LAYER |
| Kiválasztott fiókfül | A fiók fülsora | STEPS |
| MIDI-portok, csatornák, óra, program change | MIDI fül | lásd a [14. fejezetet](14-midi-es-launchkey.md) |
| LATCH, PITCH BEND tartomány | MIDI fül | ki; 2 félhang |
| LINE IN eszköz, GAIN, →REV, →SHIM, MONO, →FX | SAMPLING fül | lásd a [15. fejezetet](15-sampling-es-line-in.md) |
| AUTO-REC, LOOP XFADE, CURVE, NORM | SAMPLING fül | OFF, OFF, EXP, be |
| Képernyő-zongora láthatósága, oktávja | KEYBOARD fül | rejtett, C3 |

A **BUFFER SIZE** a késleltetés és a megbízhatóság közti kompromisszum: kisebb puffer kisebb késleltetés, de pattoghatnak a hangok; nagyobb puffer stabilabb, de lomhább (128 frame ≈ 2,7 ms, 512 ≈ 10,7 ms, 1024 ≈ 21,3 ms 48 kHz-en). Váltáskor az audio-stream újraindul. Az AUDIO ▾ panelen az állapotsor a tényleges mintavételi frekvenciát, a puffert és a késleltetést is kiírja (például `48000 Hz, 512 frames, latency 25.0 ms`).

### Hol tárolja a program?

A program három helyen tart fájlokat:

| Mi | Hol (macOS) |
|---|---|
| Alkalmazásbeállítások: **`settings.json`** | `~/Library/Application Support/Sambient/` |
| MIDI CC-térkép: **`midimap.json`** | ugyanott |
| Automatikus mentés: `autosave.sambient` és `autosave.json` | ugyanott (csak amíg van nem mentett változás, ill. összeomlás után) |
| Projektek (`.sambient`) | alapból `~/Documents/Sambient/`, az alap projekt: `Default.sambient` |

Mentéskor a projekt előző változata `.bak` kiterjesztésű másolatként megmarad a projektfájl mellett. A rétegpresetek (saját presetek) szintén JSON-fájlban tárolódnak az adatmappában.

Az adatmappát és a projektmappát két környezeti változóval át lehet irányítani (teszteléshez, hordozható használathoz): `SAMBIENT_DATA_DIR` és `SAMBIENT_PROJECTS_DIR`.

### Mi van a `settings.json`-ben?

A fájl egyszerű, szerkeszthető JSON. A program tűri a hibás vagy hiányzó fájlt (alapértékekkel indul), és a kézzel beírt, tartományon kívüli értékeket a megengedett tartományba vágja. A fontosabb elemek:

| Kulcs | Jelentés |
|---|---|
| `UiScale` | Felületméret százalékban (80, 90, 100, 110, 120, 135, 150) |
| `AudioBufferFrames` | Puffer mérete (128 / 256 / 512 / 1024) |
| `OutputDeviceName` | A kiválasztott kimeneti eszköz neve (üres = rendszer alapértelmezett) |
| `ClassicBudget` | Klasszikus polifónia-keret |
| `SpectrumMaster` | Spektrum forrása: igaz = MASTER |
| `DrawerTab` | Fiókfül (`steps`, `roll`, `patterns`, `song`, `tuning`, `midi`, `sampling`, `keyboard`) |
| `Expanders` | A lenyitható szakaszok állapota |
| `KeyboardVisible`, `KeyboardOctave` | Képernyő-zongora (oktáv 1–4, alap 3) |
| `LastProjectPath`, `RecentProjects` | Utoljára megnyitott projekt, a legutóbbiak listája (legfeljebb 10) |
| `LastBank`, `LastSlot` | Utoljára használt palette |
| `MidiLatch`, `PitchBendRange` | Knob latch; pitch bend tartomány (0–24) |
| `Midi` | Az összes MIDI-beállítás (portok, csatornák, óra, kapcsolók) |
| `LineInGain`, `LineInMono`, `LineInReverbSend`, `LineInShimmerSend`, `LineInFx`, `InputDeviceName` | LINE IN |
| `SamplingAutoRecDb`, `SamplingCrossfade`, `SamplingCurveLine`, `SamplingNormalize` | Mintavétel |

Néhány régebbi kulcs (BPM-mód, reverb-reset, metronóm, pre-count, master tune) a projektfájlba költözött; a `settings.json`-ben már csak az első indítási átvitelhez maradnak meg.

Tipp: a beállítások visszaállításáról lásd a [18. fejezetet](18-hibaelharitas.md).

---

[← Előző](16-hardver-import.md) · [Tartalom](README.md) · [Következő →](18-hibaelharitas.md)

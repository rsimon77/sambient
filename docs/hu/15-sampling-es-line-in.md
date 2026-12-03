# 15. Sampling és line in

A **SAMPLING** fül két dolgot ad: egy **hangbemenetet** (mikrofon, vonali bemenet, hangkártya), amelyet élőben a keverékbe, a reverbbe és a NOISE rétegbe lehet küldeni, valamint egy **mintavevőt**, amellyel a bemenetből vagy WAV fájlból a NOISE réteg saját mintái készíthetők.

A fül bal oldalán a **LINE IN** (bemenet), jobb oldalán a **SAMPLING · TARGET SLOT** (mintavétel) csoport áll.

> **Biztonság:** a program mindig **kikapcsolt bemenettel** indul, és a bemenet csak akkor kezd hallgatni, ha te elindítod (**START INPUT**). Így nem keletkezhet váratlan visszacsatolás. Hangszóróval együtt viszont visszacsatolás lehet: használj fejhallgatót, ha a mikrofon közel van a hangszóróhoz.

## 1. Line in

### Eszköz és indítás

| Elem | Funkció |
|---|---|
| Eszköz legördülő | A hangbemenet. A `System default input` a rendszer alapértelmezett bemenete. A választás mentődik (név szerint); ha a program indulásakor az eszköz már nincs ott, az alapértelmezett bemenet jelenik meg. |
| **⟳** gomb | Újra felsorolja a hangbemeneteket (például egy frissen csatlakoztatott hangkártya után). A fül megnyitásakor is magától frissül. |
| **START INPUT** / **STOP INPUT** | Elindítja, illetve leállítja a bemenetet. Futás közben eszközt váltva a bemenet az új eszközre vált. |
| Állapotsor | Mutatja, hogy a bemenet fut-e és melyik eszközön (`Input on: …`), vagy mi a gond. |

Az állapotsor lehetséges szövegei:

* `Input off — pick a device and press START INPUT.`: a bemenet ki van kapcsolva.
* `Input on: <eszköz>`: fut.
* `Audio input unavailable: …` / más hibaszöveg: nincs eszköz, az eszköz foglalt, vagy a hangkártya nem nyitható meg.
* **Csak csendet ad:** macOS-en első indításkor a rendszer rákérdez a **mikrofon-hozzáférésre**. Ha elutasítottad, a bemenet csak csendet ad. Engedélyezd a **Rendszerbeállítások › Adatvédelem és biztonság › Mikrofon** alatt (arra az alkalmazásra, amelyből a Sambient-et indítod, például a Terminálra), majd válaszd ki újra a bemenetet.

A bemenet leállításakor a folyamatban lévő (várakozó vagy futó) felvétel is megszakad.

### Szintmérő és CLIP

A bemenet bal (L) és jobb (R) csatornájának csúcsszintje látszik −60 … 0 dBFS skálán. A mérő a **GAIN előtt** mér, azaz a hangkártya felől érkező nyers jelet mutatja.

A **CLIP** jelzés pirosra vált, ha a bemenet elérte a teljes kivezérlést (torzulás veszélye). Kattintásra törlődik. Ilyenkor a **forrás** szintjét csökkentsd (a hangkártya erősítőjét, a mikrofon előfokát), ne a GAIN-t: a GAIN a mérő után hat.

### GAIN, küldések, MONO, →FX

| Elem | Értékek | Funkció |
|---|---|---|
| **GAIN** (LINE IN GAIN) | MUTE, −60 … +6 dB (0 dB középen) | A bemenet erősítése **mindenhol**: a közvetlen keverékben, a NOISE réteg LN.IN forrásában és a felvételnél is. |
| **→REV** | OFF, 1 – 127 | Mennyi megy a bemenet közvetlen keverékéből a reverbbe. |
| **→SHIM** | OFF, 1 – 127 | Mennyi megy a bemenet közvetlen keverékéből a shimmer reverbbe. |
| **MONO** | be / ki | A két csatornát mono-ra összegzi (L = R). Hasznos, ha egy hangszeres vagy mikrofonos forrás a hangkártyán csak az egyik csatornán jön. |
| **→FX** | be / ki (alap: be) | Be: a bemenet közvetlen keveréke átmegy a mester FX-en. Ki: megkerüli azt (csak a reverb- és a shimmer-küldés hat rá). |

A knobok jobb klikkre MIDI learn-nel kontrollerhez köthetők, és a LATCH beállítást is követik (lásd [14. fejezet](14-midi-es-launchkey.md)). A GAIN, a küldések, a MONO és a →FX beállításai **alkalmazásszintűek** (nem a projekt részei), és mentődnek.

### Élő hallgatás (monitor)

Amíg a NOISE réteg nem veszi át a bemenetet, a **közvetlen keverék** a bemenetet a master kimenetre keveri (a →FX, →REV és →SHIM beállítások szerint). Vagyis amint elindítod a bemenetet és felhúzod a GAIN-t, hallod a bemenetet a Sambient hangjai mellett. A MASTER VOL a közvetlen keverékre is hat.

### LN.IN: a bemenet mint a NOISE réteg forrása

A NOISE réteg (L4) WAVE listájának utolsó eleme az **LN.IN** (WAVE 9). Ezt választva a réteg forrása a hangbemenet a minták helyett:

* A jel átmegy a réteg szűrőjén, az AR burkolón (**ATTACK** / **RELEASE**), a **LEVEL**-en és a **PAN**-on, valamint az LFO-k célpontjain (CUTOFF, RESO, PAN, LEVEL, küldések). A burkoló az LN.IN kiválasztásakor kinyílik (ATTACK), másik WAVE választásakor lezár (RELEASE).
* **Nem hat:** a billentyűzet és a szekvenszer hangjai (a hangokat a réteg figyelmen kívül hagyja), a HARMONIC, valamint a hangmagassággal kapcsolatos modulációk (TUNE, BALANCE, DETUNE, MOD RATE / DEPTH, OSC LEVEL).
* Amíg az LN.IN aktív, a program **elnémítja a közvetlen keveréket**, így a bemenetet nem hallod kétszer.

Tipp: LN.IN-nel élő hangforrásból (mikrofon, szintetizátor) ambient textúrát gyúrhatsz: lassú ATTACK / hosszú RELEASE, aluláteresztő szűrő, LFO a CUTOFF-on, majd reverb és shimmer.

## 2. Slotok: a NOISE réteg mintái

A NOISE réteg 8 mintahelyet (**slot**) kezel. Gyárilag mind generált textúra; a saját mintáid ezeket írják felül.

| Elem | Funkció |
|---|---|
| **TARGET SLOT** (1 – 8) | Melyik slotba kerül a felvétel vagy az importált WAV, és melyiket érintik az alatta lévő műveletek. |
| Slot állapotsor | Pl. `SLOT 3: RAIN · factory` vagy `SLOT 3: REC3 · user sample`: a kiválasztott slot neve és forrása (gyári vagy saját minta). |
| Névmező + **RENAME** | A slot nevének átírása (4–8 karakter: A–Z, 0–9, szóköz, `. - _ + #`). Enterrel is jóváhagyható. A gyári textúra átnevezése is saját mintának számít, és a névvel együtt a projekt része lesz. |
| **REVERT** | Eldobja a slot saját mintáját, és visszaállítja a gyári textúrát. Csak saját mintánál használható. |
| **IMPORT WAV…** | WAV fájl betöltése a slotba (lásd lent). |
| **EXPORT WAV…** | A slot mintájának mentése 16 bites sztereó WAV fájlba. A javasolt fájlnév a slot neve. |

A műveletek eredménye (`Renamed to …`, `Imported … into slot …`, `Exported …`, hibaüzenetek) a gombok alatti sorban jelenik meg. Felvétel közben (várakozó vagy futó állapotban) a slot szerkesztése le van tiltva.

A mintát a NOISE réteg WAVE listájából választod ki (1–8 = a slotok, 9 = LN.IN). A C4 (60-as MIDI hang) a minta eredeti hangmagasságán szólaltatja meg, a többi billentyű ehhez képest transzponál. A LOOP / SHOT lejátszási mód a NOISE réteg saját beállítása.

## 3. Felvétel

1. Indítsd el a bemenetet (**START INPUT**), és állítsd be a szintet úgy, hogy a mérő ne érje el a CLIP-et.
2. Válaszd ki a cél-slotot.
3. Állítsd be a feldolgozást (AUTO-REC, LOOP XFADE, CURVE, NORM, lásd lent).
4. Nyomd meg az **ARM** gombot.
5. A felvétel akár a hangjel hatására (AUTO-REC), akár azonnal elindul, legfeljebb **8 másodpercig** tart. A **STOP** az eddig rögzítettel lezárja, a **CANCEL** eldobja.
6. A feldolgozás (átmintavételezés, crossfade, normalizálás) után a minta a slotban van.

Az **ARM** csak futó bemenettel használható (különben semmi nem érkezne).

### Beállítások

| Elem | Értékek | Funkció |
|---|---|---|
| **AUTO-REC** | OFF, −60 … −20 dB (5 dB-es lépés) | OFF: a felvétel az ARM után azonnal indul. Küszöbértéknél az ARM után a program megvárja, amíg a bemenet jele átlépi a küszöböt, és csak akkor kezd rögzíteni. A küszöböt a GAIN **utáni** jel értékeli. |
| **LOOP XFADE** | OFF, 1 s, 2 s, 3 s, 4 s | A minta végét a kezdetére keveri, hogy a hurok ne kattanjon. A keverés hossza a minta hosszát **rövidíti** (a felére korlátozva). Importra is érvényes. |
| **CURVE** | EXP, LINE | **EXP**: egyenlő teljesítményű (szinusz / koszinusz) átúsztatás, nem esik be a szint nem korrelált anyagnál. **LINE**: lineáris átúsztatás. |
| **NORM** | be / ki (alap: be) | A kész minta legerősebb csúcsát −1 dBFS-re emeli. Felvételre és importra is érvényes. |

### Felvétel állapota

| Szöveg | Jelentés |
|---|---|
| `Start the input first` | A bemenet nincs bekapcsolva. |
| `Ready` | Kész egy új felvételre. |
| `Starting…` / `Waiting for signal above … dB…` | ARM után: indulásra vagy a küszöb átlépésére vár. |
| `Recording…` | Rögzít. Mellette a folyamatjelző (`x.x s / 8 s`). |
| `Processing…` | Átmintavételez, crossfade-el, normalizál. |
| `Done` | A minta a slotban van. |

Az eredmény sora kiírja, melyik slotba és milyen néven került a minta (`Stored in slot 3 as REC3.`), vagy mi volt a hiba (`Recording failed: …`).

**Névadás:** gyári slotba felvéve a minta neve `REC` + a slot száma (pl. `REC3`); ha a slotban már saját minta van, megtartja annak nevét. Átnevezni bármikor lehet.

### Hossz és minőség

* A felvétel legfeljebb **8 másodperc** hosszú. A tárolt minta **32 kHz**-es mintavételi frekvenciára van átmintavételezve, sztereó (vagy mono forrásnál ugyanaz a jel mindkét oldalon).
* A rögzített hang a **GAIN és a MONO beállítás után** kerül a mintába, vagyis amit a felvétel előtt hallasz a bemeneten, azt veszi fel.

## 4. WAV importálás és exportálás

### IMPORT WAV…

Egy WAV fájlt tölt a kiválasztott slotba. A fájlválasztó csak `.wav` fájlokat mutat; a cím megmondja, melyik slotba importálsz.

* **Támogatott formátumok:** PCM 8 / 16 / 24 / 32 bit, IEEE float 32 / 64 bit, WAVE_FORMAT_EXTENSIBLE; 1–8 csatorna (az első kettőt használja), 1 kHz–384 kHz mintavételi frekvencia.
* A fájlból **legfeljebb az első 8 másodperc** kerül be, 32 kHz-re átmintavételezve, a panelen beállított hurok-crossfade-del és normalizálással.
* A minta neve a fájlnévből készül (normalizálva: nagybetű, legfeljebb 8 karakter, legalább 4: rövidebb nevet `_` egészít ki).
* **Korlát:** a 256 MB-nál nagyobb fájlokat a program el sem olvassa. Hibás, sérült vagy nem támogatott fájlnál a gombok alatti sor `Import failed: …` üzenettel mondja meg az okot, a slot nem változik.

### EXPORT WAV…

A kiválasztott slot mintáját 16 bites sztereó WAV-ba menti (32 kHz). Hasznos mintakönyvtár építéséhez, vagy ha a mintát külső programban akarod tovább szerkeszteni.

Tipp: így lehet a gyári textúrákat is kimenteni, átdolgozni egy hangszerkesztőben, és visszaimportálni.

## 5. A minták a projektben

A saját minták (felvétel, import, átnevezett gyári textúra) a **projektfájl (`.sambient`) része**: 16 bites PCM-ként, a mintavételi frekvenciával és a névvel együtt tárolódnak. Ha a projektet másik gépre másolod, a minták vele mennek. A gyári (generált) textúrák nem kerülnek a fájlba, azokat a program mindig újra előállítja.

* A minták a projekt többi részével együtt, mentéskor (`Cmd+S`) kerülnek a fájlba; a módosítás a projektet „nem mentettnek" jelöli.
* A fájlba egy minta legfeljebb 8 másodpercnyi anyagot (48 kHz-en számolva) fogadhat el; ennél hosszabbat betöltéskor a program elutasít.
* A **REVERT** a slotot gyárira állítja, ezzel a minta a projektből is törlődik (mentés után).

A LINE IN beállításai (eszköz, GAIN, küldések, MONO, →FX) és a mintavétel beállításai (AUTO-REC, LOOP XFADE, CURVE, NORM) viszont az alkalmazás beállításai, nem a projekté (részletek: [17. fejezet](17-billentyuparancsok-es-beallitasok.md)).

---

[← Előző](14-midi-es-launchkey.md) · [Tartalom](README.md) · [Következő →](16-hardver-import.md)

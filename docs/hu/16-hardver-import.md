# 16. Ambient Ø import

A Sambient be tudja olvasni a **LIVEN Ambient Ø** pattern-palette exportjait (`.syx`, vagy `.syx` fájlokat tartalmazó `.zip`), és a Sambient saját palette-jeivé alakítja őket. Így a készüléken készített mintázataidat a számítógépen is tovább szerkesztheted, vagy kiindulópontként használhatod.

> **Fontos tudnivalók**
>
> * A Sambient **független projekt**, nem az eredeti hardver gyártójának terméke, és nem áll kapcsolatban vele. A formátumot kizárólag **saját exportokból** fejtették meg; vendor-dokumentáció nem szolgált alapul.
> * A Sambient **nem tartalmaz gyári adatot**: se firmware-t, se gyári mintákat. Az importhoz a **saját készülékedről exportált** fájlokat kell használnod. Más ember exportját csak az ő engedélyével használd.
> * Az import **közelítés**. A formátum nagy része már dekódolt, de van, ami nem (lásd lent), és a Sambient saját hullámformái és zajmintái eltérnek a készülékéétől, ezért **az import sosem fog pontosan úgy szólni, mint a hardver**.

## 1. Honnan jönnek a fájlok?

A készülék a pattern-palette-eket SysEx formában tudja kiexportálni; az export pontos menetét a készülék saját dokumentációja írja le (a Sambient ehhez nem ad segítséget). Az eredmény `.syx` fájl palette-enként; több fájlt `.zip`-be is csomagolhatsz. A Sambient a SysEx-formátumot ismeri, a fájlt neked kell beszerezned a saját készülékedről.

## 2. Az import lépései

1. Nyisd meg a **File** menüt (vagy a fejléc **FILE ▾** gombját), és válaszd az **Import Ambient Ø preset…** menüpontot. (Nincs hozzá gyorsbillentyű.)
2. A fájlválasztóban jelölj ki egy vagy több `.syx` / `.zip` fájlt. Egy `.zip`-ből minden benne lévő `.syx` bekerül.
3. Megnyílik az **Import Ambient Ø preset** ablak (lásd lent): válaszd ki a palette-eket és a célhelyeket.
4. Nyomd meg az **Import** gombot. Ha meglévő palette-eket írnál felül, a program külön megerősítést kér (**Overwrite palettes?**).
5. Az **Import finished** ablak összegzi, mi került be, és hány figyelmeztetés volt.

Az import után a projekt módosítottnak számít: **mentsd** (`Cmd+S`), különben a változás nem kerül fájlba. Ha az épp betöltött palette helyére importáltál, az azonnal betöltődik.

### Az importablak

| Elem | Funkció |
|---|---|
| Fejléc | `N pattern(s) found`, és ha vannak olvashatatlan fájlok, azok száma. |
| Lista | Minden talált palette külön sor jelölőnégyzettel, névvel, a forrásfájl nevével és a figyelmeztetések számával (`· 3 warning(s)`). A **pipa nélküli** palette kimarad. A sor fölé víve az egeret a tooltip kiírja a figyelmeztetések teljes listáját. Az olvashatatlan fájlok pirosan, `⚠ fájlnév: ok` formában látszanak. |
| **Next free user slots (banks 5–8)** | Alap. A palette-ek a felhasználói bankok (5–8) első szabad, **INIT** nevű helyeire kerülnek, sorban. **Semmi nem íródik felül.** |
| **Starting at bank / slot** | A palette-ek a megadott **Bank** (1–8) és **Slot** (1–16) helytől kezdve, egymás után kerülnek be. A már használt (nem INIT nevű) helyek **felülíródnak**. Az 1–4. bank a gyári palette-eket tartalmazza: ha oda célzol, azokat írod felül. |
| Előnézet | Felsorolja, melyik palette melyik helyre kerül (pl. `B5-03 PLNT`), és hogy hány meglévő palette íródna felül, illetve hány nem fér el (`will not fit`). |
| **Import** / **Cancel** | Beírás a tervezett helyekre, illetve kilépés változtatás nélkül (az `Esc` is bezárja). |

Tipp: ha bizonytalan vagy, hagyd az alapot (**Next free user slots**): így biztosan nem veszítesz el semmit. Az **INIT** nevű, üres palette-ek a felhasználói bankokban (5–8) vannak.

Korlátok: egy fájl legfeljebb 8 MB lehet, egy `.zip` legfeljebb 512 bejegyzést tartalmazhat (bejegyzésenként legfeljebb 1 MB, összesen legfeljebb 32 MB). A program ellenőrzi a SysEx keretezést és a CRC32 ellenőrzőösszeget; hibás összegnél vagy hiányzó záróüzenetnél figyelmeztetéssel mégis betölti.

## 3. Mi kerül be?

Az alábbi táblázat a tényleges viselkedést írja le. A „megbízhatóság" azt jelzi, mennyire biztos a leképezés (a pontos részletek a fejlesztői dokumentációban vannak: `docs/ambient-pattern-format.md`).

### Pattern-szint

| Mi | Állapot |
|---|---|
| Palette **neve** | Átvéve (4–8 karakter). |
| **BPM** | Átvéve, **egész BPM-re kerekítve** (a készülék tizedes felbontású), 40–250-re vágva. Figyelmeztetés jelzi a kerekítést. |
| Pattern **szint** (PATTERN LEVEL) | Átvéve, a Sambient hangerőskálájára átszámítva (közepes megbízhatóság). |
| **Master FX** típusa, sebessége, mennyisége | Átvéve (jó megbízhatóság). |
| **Reverb** típusa és mixe | Átvéve (a típus közepes, a mix gyenge megbízhatóságú). |
| FX útvonal (PRE/POST) | Átvéve (gyenge megbízhatóság). |
| Pattern TUNE ALL eltolás | **Nem alkalmazza** a program (figyelmeztetés). |
| **Hangolás / temperamentum** és tonika | **Nincs dekódolva**: mindig egyenletes (EQUA) hangolás. |
| Transzponálás, RND SEQ | Nem található a fájlban, nem importálódik. |
| Pattern hossza ütemben | A fájl nem tárolja; a Sambient a sávok hosszából számolja. |

### Rétegek (L1 – L3 synth, L4 NOISE)

| Mi | Állapot |
|---|---|
| **PITCH**, **STRUCTURE**, **WAVE**, **HARMONIC** | Átvéve (jó megbízhatóság). NOISE rétegnél a WAVE a Sambient saját 1–8 mintahelyére képződik. |
| **Szűrő**: típus, CUTOFF, RESONANCE | Átvéve (a típus és a vágási frekvencia jó, a rezonancia közepes). |
| **Hangmód** (POLY / MONO / LEGATO / UNISON / ARP) | Átvéve (jó megbízhatóság); a GLIDE, illetve UNISON DETUNE közepes. |
| **Oktáv** (OCTAVE) | **Az importált réteg OCTAVE értéke 0.** A készüléken az OCTAVE csak a billentyűzet bemenetét tolja el: a lépések hangjai már eltolva tárolódnak, és pontosan a tárolt magasságon szólnak (a felvételeken a DRONE basszus is a leírt hangon szól, pl. A1 = 55 Hz). Ezért a Sambient nem alkalmazza újra az oktávot a szekvenált hangokra; ha eltolt oktávú réteget importálsz, figyelmeztetés jelzi (jó megbízhatóság). |
| **ATTACK**, **RELEASE** | Átvéve (közepes megbízhatóság). |
| **LFO 1 és 2**: cél, alak, trigger, mélység, sebesség | Átvéve; a cél, az alak és a trigger megbízható, a mélység / sebesség sorrendje közepes. Érvénytelen LFO-cél (Sambient-ben nem létező) OFF-ra áll, figyelmeztetéssel. |
| **MOD SHAPE** | Átvéve (közepes). |
| **MOD RATE / DEPTH, DETUNE, BALANCE** | Átvéve, de **gyenge megbízhatóságú**: a bájtok jelentése bizonytalan, előfordulhat, hogy felcserélődtek. Fülre finomhangold. |
| **REVERB / SHIMMER küldés** | Átvéve (közepesen gyenge). |
| **LEVEL** és **PAN** | Átvéve. A LEVEL-t a program amplitúdó-lineáris skáláról a Sambient dB-lineáris LEVEL-jére számolja át, hogy a halk gyári padok is hallhatók legyenek. |
| Sáv **hossza** (LENGTH), **NOTE** (lépéshossz), **RND STEP** | Átvéve (a hossz jó, a NOTE és RND STEP közepes). |
| **VELOCITY** (réteg) | Átvéve (gyenge). |
| NOISE: LOOP/SHOT mód, LN.IN választás, MIDI-csatornák | **Nem találhatók a fájlban**, nem importálódnak. Ismeretlen NOISE-minta a 8. slotra vágódik (nem az LN.IN-re). |

### Lépések

| Mi | Állapot |
|---|---|
| **Hangok** (magasság, velocity) | Átvéve. Lépésenként akár 6 hang (a készülék határa). |
| **Kötések (tie)** | Átvéve: a START / HOLD / END jelölésű hangok egyetlen, többlépéses hanggá állnak össze, a sáv hosszára vágva. A pattern végéről körbeforduló kötés új hangként kezdődik (a Sambient kötése nem fordulhat körbe). |
| **Paraméterzárak (P-lock)** | **Csak három** azonosított zár importálódik: HARMONIC, RESONANCE és CUTOFF. A többi (kb. 25 azonosítatlan slot) elvész, a darabszámukat figyelmeztetés mondja meg. |
| **Valószínűség (DICE)** | **Nincs dekódolva**: minden lépés 100%-os valószínűséggel szól. |

## 4. Figyelmeztetések

Minden importált palette-hez a program figyelmeztetéseket gyűjt arról, amit nem tudott hűen átvenni. A figyelmeztetések **nem hibák**: azt jelzik, hogy az adott beállítás a Sambient alapértékén maradt, vagy közelítve került át. Gyakori üzenetek:

* `temperament / tuning key are not decoded: EQUA is assumed`
* `step probability (DICE) is not decoded: every step plays with 100% probability`
* `N parameter lock(s) of not-yet-identified parameters dropped`
* `tempo … rounded to a whole BPM`
* `pattern TUNE ALL offset … is not applied`
* `N layer(s) have an OCTAVE offset: …` (az OCTAVE 0-ra áll, a hangok a tárolt magasságon szólnak)
* `L4: sample slot N unknown, clamped to 8`
* `checksum message missing` (a fájl vége hiányzik, de a palette-et betöltöttük)

## 5. Miért szól mégis másképp?

Még tökéletes paraméter-átvétel esetén is eltér a hang a hardveres hangtól, mert:

* a Sambient **hullámformái és NOISE-mintái saját receptek**, nem a készülék mintái;
* a bizonytalanul dekódolt paraméterek (MOD / DETUNE / BALANCE, GLIDE, a küldések) hibás értéket kaphatnak;
* a hangolás mindig EQUA, a valószínűség mindig 100%, a legtöbb P-lock hiányzik;
* a hangerő-leképezés (LEVEL, PATTERN LEVEL) közelítés: a hardveres felvételekhez képest a hangerőviszonyok eltérhetnek;
* a hardveres felvételeken az **ATTACK** magas értékeinél (kb. 110–127) a hang már fél–egy másodpercen belül teljes erejű, a Sambient attack-görbéje viszont ezen az értéken ~6–10 másodperces felfutást ad, ezért a lassú pad- és drone-hangok az importnál halkabban, később "nyílnak ki" (a mérés megvan, de a helyes görbe még nem ismert, ezért nem módosítottuk; ha zavar, csökkentsd az ATTACK-ot);
* a világosság (a szűrő CUTOFF leképezése) a felvételekhez képest nem mutat egyirányú eltérést (egyes patternek sötétebbek, mások világosabbak), ezért ezt nem korrigáltuk.

**Tipp:** az import után hallgasd végig a palette-et, és fülre igazítsd a legfontosabb paramétereket (szűrő, burkoló, szintek, küldések). Az átvett hangok, ritmusok és kötések viszont jellemzően pontosak.

---

[← Előző](15-sampling-es-line-in.md) · [Tartalom](README.md) · [Következő →](17-billentyuparancsok-es-beallitasok.md)

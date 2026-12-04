# 8. Réteg-presetek

A **réteg-preset** egyetlen réteg hangját tárolja: a hullámformát, a struktúrát, a szűrőt, a burkolót, az LFO-kat, a hangmódot, a szintet, a panokat és a send-eket. A preset betöltése nem érinti a szekvenciát, így gyorsan kipróbálhatsz másik hangszínt ugyanazon a mintán. A réteg-presetek a Sambient saját kiegészítései, az eredeti hangszer csak teljes pattern palette-eket ismer (lásd a [12. fejezetet](12-patternek-es-song.md)).

## A PRESET sor

A kiválasztott réteg szakaszának fejlécében, a `LAYER n · NÉV` felirat mellett találod:

`PRESET  ◀  [ preset neve ]  ▶  ⋯`

| Elem | Leírás |
|---|---|
| `◀` / `▶` | Az előző / következő preset a listában. Csak a réteg típusának megfelelő presetek között lépked: az L1–L3 rétegen a SYNTH, az L4-en a NOISE presetek között. |
| név-mező | Az aktuális preset neve. Kattintásra megnyílik a kereshető lista. |
| `⋯` | A preset-menü: mentés, átnevezés, törlés. |

A név-mezőben (és a réteg-csíkon, a wave neve alatt) háromféle kijelzés lehet:

| Kijelzés | Jelentés |
|---|---|
| `NÉV` | A réteg hangja megegyezik a betöltött presettel. |
| `NÉV •` | A preset betöltése óta módosítottál valamit a rétegen (a **„módosított" jelölő**). |
| `—` | Nincs betöltött preset (pl. új palette betöltése után). |

A • jel élőben követi a változtatásokat: ha egy gombot elmozdítasz, megjelenik; ha visszaállítod az eredeti értékre, eltűnik.

## A kereshető lista

A név-mezőre kattintva egy lista nyílik meg, felül egy szűrő-mezővel (`Filter presets…`). Gépelj egy részletet a névből: a lista azonnal szűkül, a kis- és nagybetűk között nem tesz különbséget. A listát két csoport alkotja:

- **USER**: a saját presetjeid (ha van ilyen; a lista tetején áll),
- **FACTORY**: a gyári presetek,
- **FLUXY**: a nyolc gyári FLUXY preset (csak synth rétegen, lásd a [22. fejezetet](22-fluxy.md#gyári-fluxy-presetek)).

A csoportfejlécek nem választhatók. Egy preset kattintásra azonnal betöltődik a kiválasztott rétegre; az aktuális preset kiemelve látszik. A `◀ ▶` léptetés sorrendje a lista fordítottja: előbb a gyári, utána a saját presetek jönnek.

### Gyári presetek

A gyári presetek a program 64 gyári pattern palette-jéből származnak: minden palette minden rétegéből egy preset lesz `PALETTENÉV · L1` (… `L4`) elnevezéssel. A program kihagyja a teljesen alapállapotú (INIT) rétegeket és az egymással hangban azonos duplikátumokat. A FLUXY presetek külön listát alkotnak a FACTORY után (a 64 palette nem változott). A gyári presetek nem módosíthatók, nem nevezhetők át és nem törölhetők; ha át akarod alakítani, töltsd be, módosítsd, és mentsd saját presetként.

## A ⋯ menü

| Menüpont | Mit csinál |
|---|---|
| `Save as preset…` | A réteg jelenlegi hangját elmenti a saját (USER) könyvtáradba. |
| `Rename preset…` | A kiválasztott saját preset átnevezése. |
| `Delete preset` | A kiválasztott saját preset törlése a könyvtárból. A réteg hangja nem változik, csak a preset tűnik el a listából. |

A `Rename` és a `Delete` csak akkor aktív, ha a réteg épp egy **saját** presetet tart betöltve: gyári presetre nem működnek.

### Mentés

1. Állítsd be a kívánt hangot a rétegen.
2. `⋯` → **Save as preset…**
3. Add meg a nevet (legfeljebb **24 karakter**). Az ablak javaslata: ha éppen egy saját preset van betöltve, annak a neve, egyébként `MY L1`, `MY L2` stb. (a réteg számával).
4. Enter vagy `OK`.

A preset **minden projekt számára** elérhető lesz. Ha már van azonos nevű (kis- és nagybetűre való tekintet nélkül), azonos típusú (SYNTH / NOISE) saját preset, az **felülíródik**. A mentett preset azonnal az aktuális preset lesz.

## Mi kerül a presetbe

A preset a réteg **hang-paramétereit** tárolja:

- wave, `HARMONIC`, struktúra, `PITCH`, `DETUNE`, `BALANCE`, MOD (rate, depth, shape), FLUXY-nál a forrás, a `LOOP` és a `SUB OCT` (a saját U-hely tartalma nem: az a projekthez tartozik),
- szűrő (típus, `CUTOFF`, `RESO`), `ATTACK`, `RELEASE`, `VELO`, oktáv,
- LFO 1 és LFO 2 teljes beállítása,
- hangmód (és `GLIDE`, `UNISON DETUNE`, ARP `TYPE`, `DICE`),
- `LEVEL`, `PAN`, `REVERB` és `SHIMMER` send,
- a réteg hangolási kulcsa (KEY, lásd [9. fejezet](09-hangolas.md)), a NOISE rétegnél a LOOP / SHOT mód.

**Nem** kerül bele:

- a szekvencia (lépések, hangok),
- a sáv beállításai (hossz, lépéshossz `NOTE`, `RND STEP`),
- a `MUTE`.

A SYNTH preset csak szintetizátor-rétegre (L1–L3), a NOISE preset csak az L4-re tölthető be. Ha egy NOISE presetben UNISON hangmód szerepelne, az L4-en POLY lesz belőle (ott nincs UNISON).

A preset betöltésekor a szűrők és a szintek simítva váltanak, a wave-et a program a háttérben építi fel, és a projekt „módosított" állapotba kerül (lásd [13. fejezet](13-projektek.md)).

## Hol tárolódnak a saját presetek

A saját presetek egy JSON-fájlban vannak, az alkalmazás adat-mappájában:

```
~/Library/Application Support/Sambient/layer-presets.json
```

Ez a mappa a `SAMBIENT_DATA_DIR` környezeti változóval átirányítható. A fájl emberi olvasásra is alkalmas (behúzott JSON), a program atomikusan menti (először ideiglenes fájlba ír). Ha a fájl hiányzik vagy sérült, a saját könyvtár üresen indul; ha egy bejegyzés hibás, azt kihagyja. A gyári presetek nincsenek a fájlban, azokat a program indításkor állítja elő.

**Tipp:** a fájlt átmásolhatod másik gépre, vagy biztonsági mentést készíthetsz róla: ez a saját hangszín-könyvtárad.

## Preset és pattern palette: mi a különbség?

| | Réteg-preset | Pattern palette |
|---|---|---|
| Mit tárol | **egy réteg hangját** | mind a négy réteg hangját, a szekvenciákat, az effekteket, a tempót, a hangolást |
| Hatókör | a kiválasztott réteg | az egész pattern |
| Szekvencia | nem érinti | része |
| Tárolás | `layer-presets.json` (minden projektben elérhető) | a projekt fájlja (128 slot = 8 bank × 16) |

A preset tehát egy hangszín-könyvtár, a palette pedig egy teljes „jelenet". A palette-ekről, a bankokról és a song-láncról a [12. fejezet](12-patternek-es-song.md) szól; a projektek mentéséről a [13. fejezet](13-projektek.md).

---

[← Előző](07-effektek.md) · [Tartalom](README.md) · [Következő →](09-hangolas.md)

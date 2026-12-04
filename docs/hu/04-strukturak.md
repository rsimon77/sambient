# 4. Struktúrák

A szintetizátor-rétegek (L1–L3) hangmotorja, a **BlendWave** hét különböző **struktúrával** (STRUCTURE) működhet. A struktúra azt dönti el, hány oszcillátor szól hangonként, hogyan viszonyulnak egymáshoz, és mit mozgat az a saját LFO, amit **MOD**-nak hívunk. Ugyanaz a wave más struktúrában egészen más karaktert kap, ezért a struktúra a réteg hangjának egyik legfontosabb döntése.

A NOISE rétegnek (L4) nincs struktúrája; az ott használt vezérlőket a [3. fejezet](03-retegek-es-hangforras.md#a-noise-réteg) írja le.

## Kiválasztás

Az OSC szakasz tetején a `STRUCTURE` felirat mellett hét szegmens-gomb áll:

`DRN1` · `DRN2` · `PAD1` · `PAD2` · `ATM1` · `ATM2` · `FLXY`

A mellettük lévő kis **Yin–Yang ábra** az aktuális struktúra oszcillátorait mutatja: a fehér és fekete pontok a Yang és a Yin szerepű oszcillátorokat jelölik.

A DRONE1 vagy DRONE2 kiválasztásakor a réteg oktávja automatikusan **−2** lesz, és a `RELEASE` tartománya 20 másodpercig terjed (a többi struktúrán 10 másodpercig).

## Yin és Yang

A struktúrák oszcillátorai kétféle szerepet tölthetnek be:

- **Yang** oszcillátor: a MOD hatására a `HARMONIC` pozíciója **felfelé** (a magasabb keretek felé) mozdul.
- **Yin** oszcillátor: a MOD hatására a `HARMONIC` pozíciója az ellenkező irányba, **lefelé** mozdul.

Ha egy struktúrában mindkét fajta van (DRONE2, PAD1, PAD2), a MOD-dal a két oszcillátor hangszíne **ellentétesen** morfol: míg az egyik élesedik, a másik tompul. Ez élő, tágas, mozgó hangzást eredményez. A struktúra-nézetben a Yin–Yang ábra ezt a felosztást mutatja.

## Áttekintés

| Struktúra | Oszcillátorok | MOD célja | `PITCH` | `DETUNE` | `BALANCE` |
|---|---|---|---|---|---|
| **DRONE1** | 2 Yang | a 2. oszcillátor detune-ja | a 2. osc. hangmagassága | a 2. osc. finomhangolása | 1. ↔ 2. osc. |
| **DRONE2** | 1 Yang + 1 Yin | `HARMONIC` (Yang fel, Yin le) | a 2. osc. hangmagassága | a 2. osc. finomhangolása | 1. ↔ 2. osc. |
| **PAD1** | 1 Yang + 2 Yin | `HARMONIC` | a két Yin közös eltolása | a két Yin ellentétes szétnyitása | Yin ↔ Yang |
| **PAD2** | 2 Yang + 1 Yin | `HARMONIC` | a 3. (Yin) osc. hangmagassága | a Yin finomhangolása | 1–2. osc. ↔ 3. osc. |
| **ATMOS1** | 1 Yang | a kimenet gyűrűmodulációja | az osc. hangmagassága | az osc. finomhangolása | nincs (szürke) |
| **ATMOS2** | FM-pár (vivő + szinuszos modulátor) | a modulátor aránya | `RATIO` | `FEEDBK` | `FM AMT` |
| **FLUXY** | szeletelt minta + al-oszcillátor | a szeletek söprése (`SCAN`) | a minta hangmagassága | `SUB DET` (a sub finomhangolása) | `SMP<>SUB` |

A `PITCH` tartománya általában −12 … +12 félhang, 5 centes lépésekben; a `DETUNE` ±50 cent (négyzetes görbe, a közepe körül finom); a `BALANCE` egyenlő teljesítményű keverés, ahol a gomb közepe `CNTR`, a két szélén csak az egyik oszcillátor szól (`OSC1 63` … `OSC2 63`).

## A struktúrák részletesen

### DRONE1

Két Yang oszcillátor. A 2. oszcillátor hangmagassága *hang + PITCH + DETUNE*. A MOD ennek **finomhangolását** (detune) ringatja, vagyis a két oszcillátor közti lebegést mozgatja: a hatás teljes mélységnél legfeljebb ±1 félhang, négyzetes görbével (kis mélységnél finom).

- `BALANCE`: az 1. és a 2. oszcillátor aránya.
- Alapoktáv −2, a release 20 s-ig állítható.
- Mély, lebegő drone-okhoz való: kis `DETUNE` és lassú, mélységében alig érezhető MOD.

### DRONE2

Egy Yang és egy Yin oszcillátor. A 2. oszcillátor hangmagassága *hang + PITCH + DETUNE*. A MOD a `HARMONIC`-ot húzza: a Yang felé, a Yin ellenkező irányba.

- `BALANCE`: az 1. és a 2. oszcillátor aránya.
- Alapoktáv −2, release 20 s-ig.
- A két oszcillátor eltérő irányú morfolása miatt mozgalmasabb, mint a DRONE1.

### PAD1

Egy Yang és két Yin oszcillátor. A két Yin hangmagassága *hang + PITCH ± DETUNE*: az egyik felfelé, a másik lefelé hangolódik, így a hang szétnyílik. A MOD a `HARMONIC`-ot mozgatja.

- `BALANCE`: a Yin pár és a Yang oszcillátor aránya (balra a Yin, jobbra a Yang szól erősebben).
- Tágas, kórusos padokhoz való.

### PAD2

Két Yang oszcillátor és egy Yin. A 2. oszcillátor az 1.-hez képest fix **+3 cent** eltolást kap (állandó kórushatás), a Yin hangmagassága *hang + PITCH + DETUNE*. A MOD a `HARMONIC`-ot mozgatja.

- `BALANCE`: az 1–2. oszcillátor (a Yang pár) és a 3. (Yin) oszcillátor aránya (balra a pár, jobbra a Yin).

### ATMOS1

Egyetlen Yang oszcillátor (hangmagassága *hang + PITCH + DETUNE*), amelynek kimenetét a MOD **gyűrűmodulálja**: lassú sebességen tremolo, gyors sebességen fémes, csengő gyűrűmoduláció. Ennek a struktúrának a MOD sebessége a szokásosnál tovább, **audio-frekvenciáig (2 kHz-ig)** állítható.

- `BALANCE` nincs (egyetlen oszcillátor), a gomb szürke.
- Polifónia-keretben 3 oszcillátornak számít (lásd [3. fejezet](03-retegek-es-hangforras.md#polifónia-és-oszcillátor-keret)).
- Tipp: lassú `MOD RATE`-tel tremolo-szerű lüktetést, a skála felső részén harang- és fémhangzást kapsz.

### ATMOS2

FM-pár: a `WAVE`-ből (a `HARMONIC` pozícióval) képzett **vivőt** egy szinuszos **modulátor** fázismodulálja. Ennél a struktúránál a három gomb átnevezi magát:

| Gomb | Jelentés | Tartomány |
|---|---|---|
| `RATIO` (a `PITCH` helyén) | a modulátor frekvenciaaránya a vivőhöz képest; középen pontosan 1,00 | ×0,50 … ×15,99 |
| `FEEDBK` (a `DETUNE` helyén) | a modulátor önvisszacsatolása: 0-nál tiszta szinusz, magasabb értéknél a modulátor spektruma gazdagodik | 0 – 127 (0 – 1,6 rad) |
| `FM AMT` (a `BALANCE` helyén) | az FM mennyisége (modulációs index): 0-nál tiszta vivő, magasabb értéknél egyre több oldalsáv | 0 – 127 (0 – 10 rad, négyzetes) |

A MOD a ratio-t söpri **±1 oktávnyit**. Egész arányok harmonikus, tört arányok harsogó, harang-szerű színt adnak. A motor a legmagasabb oldalsávot hangonként korlátozza, hogy ne keletkezzen aliasing.

Az ATMOS2 az indulási hangolásban a harang-szerű, FM-es L3 réteg (kb. 3,5-ös ratio, kis feedbackkel).

### FLUXY

Szeletelt mintás oszcillátor: egy rövid hangszerfelvétel (12 gyári forrás vagy saját WAV) 256 szeletre vágva, szeletenként végtelenül ismétlődve. Itt a gombok átnevezik magukat: a `HARMONIC` a `POSITION` (a szelet helye a felvételben), a MOD a `SCAN RATE` / `SCAN WIDTH` (a szeletek söprése), a `DETUNE` a `SUB DET`, a `BALANCE` az `SMP<>SUB` (minta ↔ al-oszcillátor), a `WAVE` pedig az al-oszcillátor hullámformája (`SUB WAVE`). A `WAVE` alatt új vezérlők jelennek meg: `SRC` (forrás), `LOAD…`, `CLR`, `LOOP`, `SUB OCT` és saját forrásnál `ROOT`. Részletesen a [22. fejezetben](22-fluxy.md).

## A MOD LFO

Minden synth rétegnek van egy struktúra-függő **MOD LFO**-ja, amely a fenti táblázat szerinti célt mozgatja. Ez független a két általános LFO-tól (LFO1, LFO2, lásd [6. fejezet](06-modulacio.md)), de azok is képesek a MOD sebességét és mélységét modulálni (`MD.RT`, `MD.DP` célok).

A MOD **hangonként újraindul** a hang elején (note-on).

| Vezérlő | Tartomány | Leírás |
|---|---|---|
| `MOD RATE` | 0 – 127 → 0,02 – 30 Hz (ATMOS1: 0,02 Hz – 2 kHz) | A MOD LFO sebessége, exponenciális skálán. |
| `MOD DEPTH` | 0 – 127 | A MOD hatásának mértéke. 0 = nincs moduláció. |
| MOD SHAPE | 24 hullámforma | A MOD LFO alakja (`SINE`, `SQAR`, `TRI`, …): ugyanaz a 24 forma, mint az LFO-knál, lásd [6. fejezet](06-modulacio.md#a-24-hullámforma). |

A `MOD SHAPE` léptető alatt egy kis előnézet mutatja a kiválasztott hullámforma két periódusát, a `MOD DEPTH` mértékével skálázva.

### A MOD felirata

A MOD SHAPE fölött egy kék felirat mutatja, hogy az aktuális struktúrán mit mozgat a MOD:

| Felirat | Struktúra / réteg |
|---|---|
| `MOD → DETUNE` | DRONE1 |
| `MOD → HARMONIC` | DRONE2, PAD1, PAD2 |
| `MOD → RING` | ATMOS1 |
| `MOD → RATIO` | ATMOS2 |
| `MOD → SCAN` | FLUXY (a szeletek söprése) |
| `MOD → PITCH` | NOISE réteg (vibrato a minta hangmagasságán) |

## Kontextusfüggő feliratok

A `PITCH`, `DETUNE` és `BALANCE` gombok jelentése a struktúrától függ, ezért a kijelzés és az egérmutató-súgó (tooltip) is változik:

| Struktúra | `PITCH` felirat / kijelzés | `DETUNE` felirat / kijelzés | `BALANCE` felirat / kijelzés |
|---|---|---|---|
| DRONE1, DRONE2, PAD1, PAD2 | `PITCH`, pl. `+7.00 st` | `DETUNE`, pl. `+12` | `BALANCE`, pl. `CNTR`, `OSC2 20` |
| ATMOS1 | `PITCH`, pl. `+7.00 st` | `DETUNE` | `BALANCE`, inaktív (`—`) |
| ATMOS2 | `RATIO` (`x…` kijelzés) | `FEEDBK`, 0 – 127 | `FM AMT`, 0 – 127 |
| FLUXY | `PITCH` (a minta hangmagassága) | `SUB DET` (az al-oszcillátor finomhangolása) | `SMP<>SUB` (minta ↔ sub) |
| NOISE réteg | `PITCH` (a minta sebessége) | `DETUNE` | inaktív (`—`) |

(Az ATMOS2 `RATIO` gombja alatti `x…` szám a tényleges modulátor-arány: exponenciális görbén ×0,50-től a gomb közepén pontosan ×1,00-n át ×15,99-ig. Egész számú arányoknál (×2,00, ×3,00 …) harmonikus, köztük inharmonikus, harangszerű hangot kapsz. A DETUNE kijelzése a gomb közepétől mért eltérést mutatja −63 … +63 egységben; a tényleges eltérés cent-ben ennél nagyobb mértékben nő a szélek felé, mert a görbe négyzetes.)

## Tippek

- **Drone építése:** DRONE1, `SIN.S` vagy `TRI.S` wave, kis `DETUNE` (pár egység), lassú `MOD RATE`, hosszú `ATTACK` és `RELEASE`. Fülhallgatóval jól hallható a két oszcillátor lassú lebegése.
- **Kórus-pad:** PAD1, a `DETUNE`-t kicsit kinyitva; a `BALANCE`-szal keverd a Yin párt a Yang oszcillátorhoz.
- **Harang, üvegszerű hang:** ATMOS2, `RATIO` ×2–4 körül, mérsékelt `FM AMT`, kevés `FEEDBK`, lassú MOD a ratio-n.
- **Intervallum:** DRONE1 / DRONE2 és PAD2 `PITCH`-ét állítsd +7 (kvint) vagy +12 (oktáv) félhangra, hogy a drone egy akkordot adjon.

---

[← Előző](03-retegek-es-hangforras.md) · [Tartalom](README.md) · [Következő →](05-szuro-burkolo-hangmodok.md)

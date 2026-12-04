# 2. A felület áttekintése

A Sambient felülete egy hardver szintetizátor előlapjára hasonlít: matt antracit panel, tintával nyomtatott feliratok, tekerőgombok, LED-es nyomógombok és egy zöld LCD-kijelző. Az ablak alapméretben 1280 × 800 pixel, és 100 %-os méretnél görgetés nélkül elfér rajta minden. Ez a fejezet fentről lefelé végigvezet az elrendezésen; a részletek a későbbi fejezetekben vannak.

Az ablak felépítése:

1. **Fejléc**: LCD-kijelző, transzport, BPM, projekt, FILE és AUDIO menü, master VOL
2. **Réteg-csíkok** (L1–L4)
3. **A kiválasztott réteg hangszerkesztő szakasza**
4. **Szekvencer-csík**: 16 lépésgomb, oldalak, LENGTH / NOTE / RND STEP
5. **Fiók (drawer)** fülekkel
6. **FX-sor** és a jelút (FX chain) csík
7. **Állapotsor**

## 1. A fejléc

Balról jobbra:

### LCD-kijelző

A zöld, kétsoros kijelző első sora az aktuális palette-et mutatja (pl. `B1-03 GLASSARP`). Ha lejátszás közben másik palette-et választottál, a következő palette azonosítója a nyíllal jelölve, villogva mellette látszik: az a pattern-ciklus végén lép be.

A második sor alapállapotban a kiválasztott réteget és a tempót írja ki (pl. `L2 PAD   90 BPM`). Bármelyik gombot, listát vagy kapcsolót érintesz, a második sor kb. 2 másodpercre a paraméter nevét és az új értékét mutatja (pl. `CUTOFF  1.2 kHz`), aztán visszaáll.

### Transzport

Két sor LED-es gomb:

- felső sor: **PLAY**, **STOP**, **REC**, **OVR**, **PRM REC**
- alsó sor: **NAT**, **METRO**, a **▶ PLAY SONG** gomb és mellette a dal-pozíció kijelzése

Mellettük a **BPM** mező (40–250), alatta a BPM-mód kapcsoló (**PTN** / **GLBL**), a ciklusszámláló (`CYC n`) és a felvételi állapot jelzése (`STEP REC`, `REC · realtime`, `pre-count n`). A jobb szélen a **?** gomb a gyorsbillentyűk listáját nyitja meg. A transzport részleteit a [10. fejezet](10-szekvencer.md) írja le.

### Projekt, FILE és AUDIO

Egy sorban:

- **PROJECT**: a projekt neve szerkeszthető mező. Írd át, és nyomj Entert az átnevezéshez.
- A narancs **●** pont azt jelzi, hogy a projektnek vannak nem mentett változásai.
- **FILE ▾**: a projekt menü (New, Open…, Recent, Save, Save As…, Revert to Saved, Import Ambient Ø preset…, Import Preset Pack…). Részletek a [13. fejezetben](13-projektek.md).
- **AUDIO ▾**: kimeneti eszköz, pufferméret, UI-méret, a klasszikus polifónia-keret kapcsolója, az állapotsor és a kiesésszámláló (DROPOUTS) (lásd az [1. fejezetet](01-telepites.md)).

A sor alatt a projektfájl elérési útja látszik (vagy `not saved yet`, ha a projektet még nem mentetted).

macOS-en a File és View menü a rendszer menüsorában is megvan ugyanezekkel a gyorsbillentyűkkel.

### Master VOL

A jobb szélen a **VOL** gomb a teljes kimenet hangereje a pattern szint és az effektek után: 0 = néma, középállás = 0 dB, maximum = +6 dB.

## 2. Réteg-csíkok

Négy csík van egymás mellett, **L1**, **L2**, **L3** és **L4**. Az L1–L3 BlendWave wavetable szintetizátor-réteg, az L4 a NOISE (zaj / mintalejátszó) réteg. Minden csíkon:

- a réteg neve LED-es gombként: kattintással kiválasztod a réteget (a kiválasztott piros keretet kap). Billentyűre: `1`–`4`.
- **MUTE**: némítja a réteget (a SND / SEQ módot lásd a [10. fejezetben](10-szekvencer.md)).
- a réteg WAVE-neve és a betöltött layer preset neve (a `•` jel azt mutatja, hogy a preset betöltése óta módosítottad; a `—` azt, hogy nincs betöltött preset).
- négy kis gomb: **LEVEL**, **PAN**, **REVERB**, **SHIMMER**.

A kiválasztott réteg számít: a hangszerkesztő szakasz, a képernyő-zongora, a számítógép-billentyűzet, a szekvencer-szerkesztés és a piano roll is erre vonatkozik.

## 3. A kiválasztott réteg hangszerkesztő szakasza

A réteg-csíkok alatt a kiválasztott réteg teljes hangszerkesztője van. Itt csak a fő részeit nevezem meg, a részleteket a megfelelő fejezet tárgyalja:

| Rész | Mit találsz benne | Fejezet |
|---|---|---|
| Fejléc: **PRESET** | ◀ név ▶ léptető, kattintásra kereshető lista (FACTORY / USER), mentés / átnevezés / törlés | [8](08-presetek.md) |
| **WAVE** + előnézet | a hullámforma kiválasztása, HARMONIC; a NOISE rétegnél a PLAY (LOOP / SHOT) kapcsoló | [3](03-retegek-es-hangforras.md) |
| **STRUCTURE**, PITCH, DETUNE, BALANCE, MOD RATE, MOD DEPTH | a struktúra és a belső moduláció | [4](04-strukturak.md) |
| Spektrumanalizátor | valós idejű spektrum, a **LAYER** / **MASTER** kapcsolóval | [3](03-retegek-es-hangforras.md) |
| **FILTER** és burkoló | szűrőtípus, CUTOFF, RESO, ATTACK, RELEASE, VELO, OCTAVE (− / +) | [5](05-szuro-burkolo-hangmodok.md) |
| **LFO 1**, **LFO 2** | SHAPE, ASSIGN, TRIG, RATE, DEPTH | [6](06-modulacio.md) |
| **VOICE** | hangmód (POLY / MONO / LEGATO / UNISON / ARP) és a hozzá tartozó gomb (GLIDE, UNISON-detune, ARP TYPE / NOTE / DICE) | [5](05-szuro-burkolo-hangmodok.md) |

Ez a szakasz a fiók maximalizálásakor (lásd lent) átmenetileg eltűnik.

## 4. A szekvencer-csík

Mindig látható, a hangszerkesztő alatt:

- **16 LED-es lépésgomb**: a kiválasztott réteg sávjának aktuális 16 lépéses oldala. A gombokon a lépés száma, a hangok száma, az esetleges valószínűség, a P-lock jelző pont és a kötés (tie) zöld csíkja látszik; a lejátszófej és a kijelölt lépés kiemelve.
- **Oldalgombok** (`1–16`, `17–32`, `33–48`, `49–64`): váltás az oldalak között. Csak azok az oldalak aktívak, amelyek legalább egy lépése a sáv hosszán belül van.
- **LENGTH** (1–64 lépés), **NOTE** (a lépés hossza a tempóhoz képest) és **RND STEP** (OFF / 1 / 2 / 4 / 8 / 16).
- Jobbra egy narancs súgószöveg, ha kötés-bevitel (TIE) van folyamatban.

A lépésgombok kezelését és a sequencer működését a [10. fejezet](10-szekvencer.md) tárgyalja.

## 5. A fiók (drawer) és a fülek

A szekvencer-csík alatti nagy terület egy **fiók**, amelyben egyszerre egy panel látszik. A fülek:

| Fül | Tartalom | Fejezet |
|---|---|---|
| **STEPS** | a lépés-sequencer részletei: AUTO-STEP, TIE, FOLLOW, a kijelölt lépés hangjai és P-lockjai, DUPLICATE, CLEAR, RND SEQ, TRANSPOSE, MUTE: SEQ | [10](10-szekvencer.md) |
| **PIANO ROLL** | zongorahenger-szerkesztő a kiválasztott réteg sávjához | [11](11-piano-roll.md) |
| **PATTERNS** | a 8 × 16 palette-böngésző | [12](12-patternek-es-song.md) |
| **SONG** | a dal-lánc (chain), LOOP, REPEATS, RELAXATION | [12](12-patternek-es-song.md) |
| **TUNING** | temperamentum, KEY, MASTER TUNE, TUNE ALL | [9](09-hangolas.md) |
| **MIDI** | portok, csatornák, óra, program change, latch, pitch bend | [14](14-midi-es-launchkey.md) |
| **SAMPLING** | LINE IN, felvétel a NOISE-rétegbe, WAV import / export | [15](15-sampling-es-line-in.md) |
| **KEYBOARD** | képernyő-zongora, HOLD, oktáv-választó | lent |

A fül jobb oldalán két kis gomb:

- **MAX / MIN**: a fiók átveszi a hangszerkesztő szakasz helyét (több hely a zongorahengernek), vagy visszaadja. A PIANO ROLL fülre váltáskor magától bekapcsol, más fülre váltva kikapcsol; a gombbal bármikor átállítható.
- **▾ / ▴**: a fiók összecsukása a fülsorra, illetve újranyitása. Ha összecsukott állapotban a már kiválasztott fülre kattintasz, a fiók újra kinyílik.

A kiválasztott fül és az összecsukott / kinyitott állapot megmarad a következő indításig. A STEPS és a PIANO ROLL ugyanannak a sávnak két nézete: ugyanazokat az adatokat szerkeszted bennük.

### A KEYBOARD fül és a képernyő-zongora

A fül három oktávos zongorát mutat:

- Kattints egy billentyűre a hang megszólaltatásához a kiválasztott rétegen. A billentyű alsó részére kattintva erősebb a hang (velocity 40–127). Lenyomott gombbal végighúzva glissando.
- **◀ / ▶**: az oktáv le / fel. A számítógép `,` és `.` billentyűje ugyanezt teszi.
- **HOLD**: bekapcsolva a kattintás (vagy a számítógép-billentyű) rögzíti / feloldja a hangot, így az magától szól tovább.
- **Release holds**: elengedi a kiválasztott réteg rögzített hangjait. Shift+kattintás az összes réteg hangjait elengedi.

A **számítógép billentyűzete** a KEYBOARD fül nélkül is zongorázik: `A W S E D F T G Y/Z H U J K O L P` (a fehér billentyűk az alsó, a feketék a felső sorban). Ezek a billentyűk soha nem parancsok, így a gyorsbillentyűkkel nem ütköznek.

## 6. FX-sor és a jelút csík

A fiók alatt két sor van:

- A **jelút (FX chain) csík**: a hang útja a rétegektől a kimenetig, blokkokra bontva (LINE IN, LAYERS, SENDS, REVERB, MASTER FX, PTN LVL, VOL, OUT), élő szintjelzőkkel. Egy blokkra kattintva a hozzá tartozó vezérlők felvillannak. Részletek a [7. fejezetben](07-effektek.md).
- Az **FX-sor** három szekcióval: **REVERB** (típus + MIX), **MASTER FX** (típus + SPEED + AMOUNT, típusonként más felirattal) és **PATTERN** (PTN LVL gomb és a **FX ROUTING** PRE / POST kapcsoló).

## 7. Állapotsor

Legalul balra az audio állapota (mintavételi frekvencia, puffer, késleltetés), a Launchkey / MIDI állapota, az utolsó MIDI-üzenet, és ha a hangkimenet akadt, piros **⚠ n DROPOUTS** jelzés (részletek: [18. fejezet](18-hibaelharitas.md#a-kiesésszámláló)). Jobbra a megszólaló hangok száma (`Voices n`; klasszikus polifónia-kerettel az oszcillátor-használat is) és a master kimenet bal / jobb szintjelzője.

## UI-méret

A teljes ablak vektoros nagyítása (nem bitmap-nagyítás, ezért éles marad): **80 %, 90 %, 100 %, 110 %, 120 %, 135 %, 150 %**. Az ablak minimális mérete együtt skálázódik.

| Billentyű | Funkció |
|---|---|
| `Cmd +` | nagyobb méret |
| `Cmd −` | kisebb méret |
| `Cmd 0` | vissza 100 %-ra |

Ugyanez megvan a macOS **View** menüben (Zoom In, Zoom Out, Actual Size, plusz a lépések listája), és az **AUDIO ▾ → UI SCALE** listában is. A beállítás megmarad.

## Súgó-szövegek (tooltipek)

Szinte minden vezérlőhöz tartozik magyar nyelvű súgó: vidd az egeret a vezérlő fölé, és kb. fél másodperc után kis ablakban megjelenik a neve, a magyarázata, az értéktartománya, a gyorsbillentyűje és (ha van) a MIDI learn tippje. A letiltott (szürke) vezérlőkön is működik. A **?** gomb a gyorsbillentyűk teljes listáját is megnyitja.

## A gombok kezelése

A tekerőgombok (knobok) körül egy értékgyűrű mutatja az aktuális értéket; a középpontos (bipoláris) gomboknál (pl. PAN) a gyűrű a középállásból indul.

| Művelet | Hatás |
|---|---|
| Húzás fel / le | az érték változik (kb. 200 képpontnyi húzás = a teljes tartomány) |
| `Shift` + húzás | finom állítás (tizedakkora lépések) |
| Egérgörgő | lépésenként állítja (a tartomány 1 %-a; `Shift` + görgő tizedakkora) |
| Dupla kattintás | visszaáll az alapértékre |
| Jobb kattintás | menü: **MIDI Learn** / **Clear MIDI mapping** |

Tipp: a **MIDI learn** így működik: jobb kattintás a gombon → *MIDI Learn*, majd mozgass egy gombot a MIDI-vezérlőn; a CC hozzárendelődik, és elmentődik a `midimap.json` fájlba. A transzport-gombokon (PLAY, STOP, REC, PRM REC) is van jobb gombos menü ugyanezzel. Részletek a [14. fejezetben](14-midi-es-launchkey.md).

A **léptetők** (◀ név ▶) egy lista elemei között lépkednek: a nyilak az előző / következő elemre ugranak, a név közepére kattintva az egész lista kinyílik. A **szegmentált gombok** (pl. a MASTER FX típusai) egy kattintással választanak.

Ha lenyomva tartasz egy lépésgombot, és közben egy tekerőgombot mozgatsz, az érték a lépés P-lockjává válik, nem az alapértéket módosítja (lásd a [10. fejezetet](10-szekvencer.md)).

## Gyors útmutató a billentyűkhöz

A teljes lista a [17. fejezetben](17-billentyuparancsok-es-beallitasok.md) van; a leggyakoribbak:

| Billentyű | Funkció |
|---|---|
| `Szóköz` | lejátszás / leállítás |
| `1` – `4` | réteg kiválasztása |
| `Cmd+S` | projekt mentése |

---

[← Előző](01-telepites.md) · [Tartalom](README.md) · [Következő →](03-retegek-es-hangforras.md)

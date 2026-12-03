# 6. Moduláció és spektrum-analizátor

Minden réteghez két általános **LFO** (alacsony frekvenciás oszcillátor) tartozik: **LFO 1** és **LFO 2**. Mindkettő a réteg egy kiválasztott paraméterét mozgatja lassan, ciklikusan vagy véletlenszerűen, így a hang élővé, hullámzóvá válik. A fejezet végén a spektrum-analizátort is megtalálod, amivel a modulációk hatását követheted.

Az LFO-k a struktúra saját **MOD** LFO-jától függetlenek (lásd [4. fejezet](04-strukturak.md#a-mod-lfo)), de elérhetik azt is célként.

## Az LFO panel

Az LFO 1 és az LFO 2 a szerkesztő panel alsó sorában, a `VOICE` szakasz mellett áll. Mindegyik egy `SHAPE`, `ASSIGN` és `TRIG` léptetőt, valamint egy `RATE` és egy `DEPTH` gombot tartalmaz. A léptetők `◀ érték ▶` alakúak: a nyilakkal lépkedhetsz, a közepére kattintva az egész lista kinyílik.

| Vezérlő | Tartomány | Leírás |
|---|---|---|
| `SHAPE` | 24 hullámforma | Az LFO alakja (lásd lent). |
| `ASSIGN` | 17 cél (a rétegtől függően kevesebb) | Melyik paramétert mozgatja az LFO. |
| `TRIG` | `OFF`, `1` – `8`, `INF` | Hogyan indul újra az LFO a hangokkal. |
| `RATE` | 0 – 127 → 0,02 – 30 Hz | Az LFO sebessége, exponenciális skálán (a gomb közepe kb. 0,8 Hz; alapérték 40, kb. 0,2 Hz). |
| `DEPTH` | 0 – 127 | Az LFO hatásának mértéke a célon. 0 = nincs hatás (alapérték). |

Az LFO csak akkor hat, ha az `ASSIGN` nem `OFF`, és a `DEPTH` nagyobb 0-nál. Az `ASSIGN` váltásakor a régi cél hatása fokozatosan elhalkul, az újé fokozatosan belép, ezért például a `LVL` cél sem lépked hallhatóan. A hullámforma váltása is ~15 ms alatt úszik át.

**Előnézet:** az LFO mellett (és a MOD SHAPE alatt) kis rajz mutatja a kiválasztott hullámforma két periódusát, a `DEPTH`-hez igazított amplitúdóval. Ez csak szemléltetés, a tényleges sebességet a `RATE` adja.

## A 24 hullámforma

| Név | Leírás |
|---|---|
| `SINE` | Szinusz: lágy, szabályos hullám, természetes vibrato / tremolo. |
| `SQAR` | Négyszög: két szint között ugrál, kapcsolgatós hatás. |
| `TRI` | Háromszög: lineárisan fel-le, a szinusznál kicsit élesebb, egyenletes mozgás. |
| `SAW` | Fűrész: lassan emelkedik, majd hirtelen visszaugrik. |
| `R.SAW` | Fordított fűrész: hirtelen felugrik, majd lassan lecsúszik. |
| `RND` | Véletlen (sample & hold): minden ciklusban új, véletlen szintre ugrik. |
| `S.RND` | Sima véletlen: véletlen szintek között lágyan úszik át. |
| `LOG` | Logaritmikus: gyorsan emelkedik, majd lelassulva ellaposodik; minden ciklusban újraindul. |
| `R.LOG` | Fordított logaritmikus: lassan indul, majd gyorsulva esik vissza. |
| `PL.10` | Impulzus 10 %: a ciklus 10 %-ában magas, egyébként alacsony. |
| `PL.25` | Impulzus 25 %. |
| `PL.75` | Impulzus 75 %. |
| `PL.90` | Impulzus 90 %. |
| `STP.2` | Lépcső 2 szinttel: két szint közti váltogatás. |
| `STP.3` – `STP.7` | Lépcső 3 – 7 szinttel: egyenletes szintek, ciklusonként végigjárva. |
| `RMP+` | Rámpa fel: lineáris emelkedés a ciklus alatt; `TRIG 1–8` mellett egyszeri felfutás, ami a végén megáll. |
| `RMP−` | Rámpa le: lineáris csökkenés; `TRIG 1–8` mellett egyszeri lefutás. |
| `L.SIN` | Lassú szinusz: a `SINE` 1/8 sebességgel. |
| `L.TRI` | Lassú háromszög: a `TRI` 1/8 sebességgel. |
| `L.S.RN` | Lassú sima véletlen: az `S.RND` 1/8 sebességgel, lassan sodródó, kiszámíthatatlan mozgás. |

Az `L.` kezdetű három forma ugyanaz a hullám, mint az alapja, de a beállított sebesség **nyolcadával** fut: így a 0,02 Hz-nél is lassabb, percekig tartó mozgásokat is elérsz. Az éles váltású alakokat (négyszög, fűrész, impulzus) a program néhány ezredmásodpercnyi simítással látja el, hogy a cél ne kattogjon.

## ASSIGN: a célok

Az LFO a következő célok valamelyikét mozgatja. A mélység teljes kitérésnél a leírt hatást adja; kisebb `DEPTH` arányosan kisebb hatást.

| Cél | Mit mozgat |
|---|---|
| `OFF` | Nincs cél. |
| `TUNE` | A réteg hangmagassága (vibrato): teljes mélységnél ±12 félhang; a mélység négyzetesen hat (kis értéken finom). |
| `HARM` | A wavetable pozíciója (`HARMONIC`): a hangszín hullámzik. |
| `BAL` | Az oszcillátorok aránya (`BALANCE`). A NOISE rétegen nem választható. |
| `PTCH` | A `PITCH` gomb értéke (ATMOS2-nél az FM arány). |
| `DT.FB` | A `DETUNE` gomb (ATMOS2-nél az FM visszacsatolás): lebegő, kórusos mozgás. |
| `L1.RT` | Az LFO 1 sebessége. **Csak LFO 2-nek** választható (LFO az LFO-n). |
| `L1.DP` | Az LFO 1 mélysége. **Csak LFO 2-nek** választható. |
| `MD.RT` | A struktúra MOD LFO-jának sebessége. |
| `MD.DP` | A struktúra MOD LFO-jának mélysége. |
| `FL.CO` | A szűrő vágási frekvenciája (`CUTOFF`): wah-szerű, lélegző hangszín. |
| `FL.RS` | A szűrő rezonanciája (`RESO`). |
| `PAN` | A réteg sztereó helyzete: autopan. |
| `LVL` | A réteg hangereje: tremolo (a szint nem megy az alap fölé, csak lefelé ingadozik). |
| `→SM` | A shimmer send mennyisége: a csillogó reverb szintje hullámzik. |
| `→RV` | A reverb send mennyisége: a visszhang mennyisége hullámzik. |
| `O.LVL` | Az oszcillátor szintje a szűrő előtt. **Csak LFO 1-nek** választható; a szűrőt hajtja kevésbé / jobban. |

Az LFO 2 tehát az LFO 1-et is modulálhatja (`L1.RT`, `L1.DP`), az LFO 1 pedig nem hat az LFO 2-re. Ha egy rétegen az LFO-hoz olyan célt rendelnél, ami az adott helyen nincs (pl. `L1.RT` az LFO 1-en), a lista azt nem is kínálja.

**Tipp:** a send-modulációs célok (`→SM`, `→RV`) lassú `L.S.RN` hullámmal organikusan változó „térérzetet" adnak; a `FL.CO` + lassú `TRI` a klasszikus „lélegző" pad.

## TRIG: az indítás módja

| Érték | Viselkedés |
|---|---|
| `OFF` | **Szabadon futó** LFO: nem indul újra a hangokkal, folyamatosan kering. Az azonos rétegen szóló hangok ugyanazt a hullámot követik. |
| `1` – `8` | A hang kezdetén az LFO újraindul, a megadott számú ciklust lefuttatja, majd az utolsó értéken megáll. Egyszeri mozgásokhoz, burkoló-szerű hatáshoz. |
| `INF` | Az LFO minden hang kezdetén újraindul, és végtelenül ismétlődik. |

A rétegszintű célok (`→SM`, `→RV`) a rétegre egyben hatnak, ezért itt a `TRIG 1–8` / `INF` azt jelenti, hogy a réteg minden új hangja újraindítja az LFO-t.

**Tipp:** `RMP+` hullámmal és `TRIG 1`-gyel az `FL.CO` célon egyszeri „szűrő-nyitás" burkolót kapsz minden hanghoz, amit a sima AR burkoló nem tud.

## Spektrum-analizátor

A szerkesztő panel OSC szakaszának jobb szélén valós idejű **spektrum-analizátor** mutatja a hang frekvencia-összetételét.

### Mit látsz

- **Vízszintes tengely:** 20 Hz – 20 kHz, logaritmikus skálán.
- **Függőleges tengely:** −90 dBFS … 0 dBFS (a teljes kivezérlésű szinusz 0 dB-t mutat).
- **Kitöltött görbe:** a pillanatnyi szint, 1/6 oktávos simítással; gyorsan felfut, lassan (kb. 300 ms) lecseng.
- **Sárga vonal:** a csúcsérték (peak hold): kb. 1,2 másodpercig megtartja a csúcsot, majd lassan lecseng.

### LAYER / MASTER kapcsoló

Az analizátor jobb felső sarkában álló kék kapcsoló a **forrást** választja ki:

| Állás | Mit mutat |
|---|---|
| `LAYER` | A kiválasztott réteg kimenetét (szint és pan után, mono összegként). A réteg váltásakor a kép újraindul. |
| `MASTER` | A teljes master kimenetet (a reverb, az FX és a hangerő után). |

A kapcsoló állása megmarad a következő indításig. Az analizátor csak akkor számol, ha látható: ha a fiókot maximalizálod (lásd [2. fejezet](02-felulet.md)), és az eltakarja a hangszínszerkesztőt, szünetel.

**Tipp:** a `LAYER` állásban jól látod, hogyan hat a `CUTOFF`, a `RESO` vagy a `HARMONIC` a réteg spektrumára; a `MASTER` állásban pedig a teljes keverék egyensúlyát és az effektek (reverb, FX) hatását követheted.

---

[← Előző](05-szuro-burkolo-hangmodok.md) · [Tartalom](README.md) · [Következő →](07-effektek.md)

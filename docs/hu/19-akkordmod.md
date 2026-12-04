# 19. Akkordmód (CHORD)

Az akkordmóddal **egyetlen billentyű egy egész akkordot** szólaltat meg a kiválasztott rétegen. Ambient játékban ez azt jelenti, hogy egy ujjal játszhatsz gazdag, hangnemhez igazodó harmóniákat, és az akkord rögtön működik a `HOLD`-dal, az `ARP`-pal és a szekvenszer felvételével is.

Az akkordmód **szintetizátor-rétegenként** (L1–L3) állítható; a zaj-rétegen (L4) nincs. A vezérlők a kiválasztott réteg `VOICE` szakaszának alján, a `CHORD` sorban vannak, a hangnemet (skálát) pedig a `TUNING` fülön állítod be (lásd [9. fejezet](09-hangolas.md)).

## A három vezérlő

| Vezérlő | Értékek | Mit csinál |
|---|---|---|
| `CHORD` (stílus) | `OFF`, 16 stílus | Az akkord típusa. `OFF` = egy billentyű, egy hang (alapérték). |
| `VOICING` | `CLOSE`, `OPEN`, `SPREAD` | Az akkordhangok elosztása. |
| `INV` | 0 … 3 | A fordítás: ahányat állítasz, annyiszor kerül a legmélyebb hang egy oktávval feljebb. |

Mindhárom egy `◀ név ▶` léptető: a nyilak léptetnek, az értékre kattintva az egész lista megnyílik. Az akkordbeállítások **rétegenként** tárolódnak, a pattern palette-tel, a projekttel és a réteg-presettel együtt mentődnek (lásd [8. fejezet](08-presetek.md) és [13. fejezet](13-projektek.md)). Régebbi projektek akkordmód nélkül, `OFF` állással töltődnek be.

## A skála (SCALE)

A diatonikus stílusok és az akkordpadok egy **hangnemre** épülnek. A hangnemet így kapja a program:

- **Tiszta dúr / moll temperamentumnál** (`PR.MJ`, `PR.MN`) a réteg `KEY` értéke az alaphang, a skála pedig dúr, illetve természetes moll. Ilyenkor a `SCALE` választók szürkék.
- **Minden más temperamentumnál** (EQUA, PY.SH, PY.FL, SLFG, CHKR, PLNT) a **`SCALE (CHORD)`** választók döntenek a `TUNING` fülön: bal oldalon az alaphang (C … B), jobb oldalon a skála típusa.

Skálatípusok: `MAJOR`, `MINOR`, `DORIAN`, `LYDIAN`, `MIXOLYD`, `MAJ.PENT` (dúr pentaton), `MIN.PENT` (moll pentaton). A skála **globális** (nem rétegenkénti), és a pattern palette-tel együtt mentődik.

## Diatonikus stílusok (1–8)

A lejátszott hang a **legközelebbi skálafokra igazodik** (két fok között félúton lefelé), és az akkord erre a fokra épül, a skála hangjaiból. Így a fehér billentyűk C-dúrban a skála összes „valódi" akkordját adják (C, Dm, Em, F, G, Am, Bdim), és egy kakukktojás billentyű sem szól „hamisan".

Az alábbi táblázat C-dúrban, a C billentyűre, szűk fekvéssel és alaphelyzetben mutatja a hangokat:

| Stílus | Felirat | Hangok C-n | Jelleg |
|---|---|---|---|
| 1 | `TRIAD` | C E G | hármashangzat |
| 2 | `7TH` | C E G H | szeptim: lágy, jazzes |
| 3 | `9TH` | C E G H D' | nóna: öt hang, teli |
| 4 | `SUS2` | C D G | nyitott, lebegő |
| 5 | `SUS4` | C F G | feszes, feloldásra váró |
| 6 | `ADD9` | C E G D' | fényes, modern |
| 7 | `QUART` | C F H | kvartokra épülő akkord: kereső, funkciómentes |
| 8 | `POWER` | C G C' | gyökér, kvint, oktáv (fix intervallumok) |

Az akkord a skála fokaiból épül, ezért a hangzása a fokhoz igazodik: `TRIAD` stílusban a D billentyű d-mollt (D F A), a G billentyű G-dúrt ad. Pentaton skálán a fokok egymásra rakása nyitottabb, szuszpendált akkordokat eredményez, ami ambientben gyakran éppen jó.

> A `POWER` az egyetlen kivétel: mindig tiszta kvint és oktáv, a skálától függetlenül (a gyökér persze a skálához igazodik).

## Akkordpad stílusok (9–16)

Az akkordpadoknál a billentyű **hangneme** (a skála alaphangjától számított félhang-távolsága) választja ki az akkordot egy rögzített, négyakkordos menetből. A 12 félhang-billentyű így 4 akkordot ad **három színben**:

| Billentyű az alaphang fölött | Akkord | Szín |
|---|---|---|
| 0, 1, 2, 3 félhang | 1., 2., 3., 4. akkord | alap hármashangzat (vagy sus) |
| 4, 5, 6, 7 félhang | 1., 2., 3., 4. akkord | hetedikkel |
| 8, 9, 10, 11 félhang | 1., 2., 3., 4. akkord | kilencedikkel / színhanggal |

Az akkord gyökere a lenyomott billentyűhöz legközelebbi előfordulás, így az **akkord magassága a billentyű oktávját követi**. A menet a `SCALE ROOT` (vagy tiszta temperamentumnál a `KEY`) hangnemében szól.

| Stílus | Felirat | Menet | Hangulat |
|---|---|---|---|
| 9 | `P:1645` | I – vi – IV – V | a klasszikus pop-menet, nyitott és érzelmes |
| 10 | `P:251` | ii – V – I – vi | jazzes, szeptimes, lágyan feloldó |
| 11 | `P:LYD` | I – II – vii – V (lydian) | fényes, lebegő, filmzenés |
| 12 | `P:AEO` | i – VI – III – VII (aeolian) | a klasszikus moll ambient-menet |
| 13 | `P:DOR` | i – IV – bVII – v (dór) | melankolikus, mégis reményteli |
| 14 | `P:SUS` | Isus2 – IVsus2 – Vsus4 – VIsus2 | feloldás nélküli, lebegő pad |
| 15 | `P:M251` | iiø – V – i – VI (moll ii–V–i) | sötétebb jazzes színek |
| 16 | `P:MIX` | I – bVII – IV – v (mixolíd) | nyitott, népies-rockos |

**Példa:** `SCALE ROOT` = C, stílus `P:1645`. A C billentyű C-dúrt ad, a C# billentyű a-mollt, a D billentyű F-dúrt, a D# billentyű G-dúrt; az E, F, F#, G billentyűk ugyanezt szeptimes színnel.

## VOICING és INV

Az akkord felépítése után először a **fordítás**, aztán a **hangelosztás** alkalmazódik.

| Beállítás | Hatás (C-dúr hármashangzat) |
|---|---|
| `INV 0` | C E G (alaphelyzet) |
| `INV 1` | E G C' |
| `INV 2` | G C' E' |
| `INV 3` | C' E' G' (egy oktávval feljebb) |
| `CLOSE` | szűk fekvés: a hangok egymás fölött, ahogy épültek |
| `OPEN` | a második legmélyebb hang egy oktávval feljebb: C G E' (levegősebb) |
| `SPREAD` | `OPEN` plusz a gyökér egy oktávval lejjebb basszusnak: C₋₁ C G E' |

Egy akkord legfeljebb **8 hangból** áll; a MIDI-tartományon (0–127) kívül eső hangok elmaradnak.

## Együttműködés a többi funkcióval

- **Bemenetek:** a számítógép-billentyűzet, a képernyő-zongora és a MIDI bemenet egyaránt akkordot játszik a kiválasztott (vagy MIDI-csatornával megcímzett) rétegen.
- **Felengedés:** egy billentyű felengedése pontosan azokat a hangokat engedi el, amelyeket a billentyű lenyomásakor megszólaltatott, akkor is, ha közben megváltoztattad a stílust, a fordítást vagy a skálát. Ha két lenyomott billentyű akkordja közös hangot tartalmaz, a közös hang addig szól, amíg az utolsó, azt használó billentyűt is fel nem engeded.
- **ARP:** az arpeggiátor az akkord összes hangját végigjárja (lásd [5. fejezet](05-szuro-burkolo-hangmodok.md)).
- **HOLD:** a billentyű kattintása az egész akkordot rögzíti, a következő kattintás az **ugyanazt az** akkordot oldja fel, akkor is, ha időközben átállítottad a stílust.
- **MONO / LEGATO:** egyszerre egy hang szólhat; az akkord legmagasabb hangja marad meg, így ezekben a módokban az akkordmódnak kevés értelme van.
- **UNISON:** hangonként négy hang szól, a rétegnek 16 hangja van, ezért az akkord legfeljebb **4 hangú** lehet; a legmagasabb hangok elmaradnak.
- **Polifónia-keret:** ha a klasszikus 34 oszcillátoros keret be van kapcsolva (lásd [3. fejezet](03-retegek-es-hangforras.md)), az akkord csak annyi hangot indít, amennyi a rétegnek és a magasabb prioritású rétegeknek még szabad helyet hagy; a **legmagasabb hangok maradnak el**, a gyökér mindig megszólal.
- **Szekvenszer-felvétel:** felvételkor és lépés-bevitelkor a **kibontott hangok** kerülnek a lépésekre (legfeljebb 8 hang lépésenként), a piano roll tehát az egész akkordot mutatja. Lejátszáskor ezeket a hangokat a program egyenként játssza vissza, **nem bontja ki újra**, így az akkordmód később is átállítható vagy kikapcsolható, a felvétel ugyanúgy szól.
- **MIDI out:** a billentyűzet hangjai kibontatlanul mennek ki a MIDI kimenetre (a kimenet azt játssza, amit lenyomtál, nem az akkordot).

## Tippek

- Állíts be egy hangnemet (`SCALE ROOT` + `MINOR`/`DORIAN`), válassz egy `P:` stílust, kapcsold be a `HOLD`-ot, és állítsd a `VOICING`-ot `SPREAD`-re: a billentyűk váltogatásával lassan hömpölygő akkordmenetet kapsz.
- `TRIAD` + `ARP` + hosszú release + shimmer reverb: egyetlen billentyűből gyöngyöző, hangnemben maradó arpeggio.
- A rétegenként külön stílus hangzásrétegezéshez jó: L1-en `POWER` basszus (alacsony oktávval), L2-n `P:SUS` pad.
- Ha az akkordok „idegennek" hangzanak, ellenőrizd a `SCALE` választókat: a hangnem téves beállítása a leggyakoribb ok.

## Mit nem tud

- Az akkordmód paraméterei nem zárolhatók lépésenként (nincs P-lock), és MIDI-vezérlőre sem köthetők: ezek stílus-választók, nem folyamatos gombok.
- A szekvenszer már eltárolt hangjait nem bontja ki akkordokká (lásd fent: csak az élő játék és a felvétel bontódik ki).

---

[← Előző](18-hibaelharitas.md) · [Tartalom](README.md)

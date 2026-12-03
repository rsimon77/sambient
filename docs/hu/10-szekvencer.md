# 10. A lépés-sequencer

A Sambient sequencere négy független sávból áll, rétegenként egy-egy sáv (L1–L4). Minden sáv akár **64 lépés** hosszú, saját lépéshosszal és saját hosszal, ezért a rétegek poliritmusban futhatnak, és a ciklusok fázisban eltolódnak egymáshoz képest, ami az ambient hangzás egyik fő eszköze. Egy lépésen legfeljebb **8 hang** állhat, és a lépéseken valószínűség, kötés (tie) és paraméterzár (P-lock) is lehet.

A sequencer adatai a **pattern palette-hez** tartoznak (lásd a [12. fejezetet](12-patternek-es-song.md)): a palette tartalmazza a négy sávot a rétegek hangjával és az effektbeállításokkal együtt.

## Alapfogalmak

| Fogalom | Jelentés |
|---|---|
| Sáv (track) | egy réteg lépéssorozata; a kiválasztott réteg sávját szerkeszted |
| Lépés (step) | a sáv egy cellája: hangok, valószínűség, P-lockok |
| LENGTH | a sáv hossza lépésben (1–64) |
| NOTE | egy lépés időtartama a tempóhoz képest |
| Oldal | 16 lépés; a lépésgombok mindig egy oldalt mutatnak |
| Ciklus | a leghosszabb sáv egyszeri lejátszása (vagy a palette BARS beállítása), lásd a [12. fejezetet](12-patternek-es-song.md) |

## A lépéssor: a szekvencer-csík

A szekvencer-csík a fiók felett mindig látszik ([a felületről lásd a 2. fejezetet](02-felulet.md)).

### Lépésgombok

A 16 gomb a kiválasztott réteg sávjának aktuális oldalát mutatja. Egy gombon:

- a lépés száma,
- a hangok száma (kék kitöltésű a lépés, ha van rajta hang),
- az esetleges valószínűség százalékban (ha 100 % alatti),
- egy narancs **jelző pont**, ha van rajta P-lock,
- egy **zöld sáv** a gomb alján, ha a hang kötött (a kötés az előző vagy a következő lépésre folytatódik),
- a lejátszófej (lejátszás közben) és a kijelölt lépés kiemelése.

A sáv hosszán túli lépések elhalványulnak, és nem kattinthatók.

| Művelet | Hatás |
|---|---|
| Kattintás | kijelöli a lépést (ez a lépéskurzor) |
| Lenyomva tartott lépés + játszott billentyű | a hang közvetlenül a lépésre kerül |
| Lenyomva tartott lépés + gomb (knob) mozgatása | P-lock: az érték a lépéshez kötődik |
| Jobb kattintás | lépésmenü (lásd lent) |
| `←` / `→` | a lépéskurzor mozgatása (a sáv végén körbefordul) |
| `Delete` / `Backspace` | a kijelölt lépés törlése |

A **lépésmenü** (jobb kattintás egy lépésen):

| Menüpont | Hatás |
|---|---|
| Clear step | törli a lépés hangjait, zárait és valószínűségét |
| Copy / Paste | a lépés (hangok, valószínűség, zárak) másolása és beillesztése másik lépésre |
| Probability | 25 / 50 / 75 / 90 / 100 % |
| Clear locks | a lépés P-lockjainak törlése |
| Sound lock | a réteg jelenlegi hangzásának rögzítése a lépésre: WAVE, HARMONIC, balance, PITCH, detune, MOD rate és MOD depth együtt |

### Oldalak

Az oldalgombok (`1–16`, `17–32`, `33–48`, `49–64`) között váltasz. Csak az az oldal aktív, amelynek az első lépése a sáv hosszán belül van. A **FOLLOW** kapcsoló (STEPS fül) bekapcsolt állapotában a látható oldal követi a lejátszófejet.

### LENGTH, NOTE és RND STEP

- **LENGTH**: a kiválasztott réteg sávjának hossza, 1–64 lépés. A rétegek hossza különböző lehet.
- **NOTE**: egy lépés hossza a tempóhoz képest. A választható értékek: `8/1`, `4/1`, `3/1`, `2/1`, `1/1`, `1/2`, `1/.4`, `1/4`, `1/.8`, `1/2T`, `1/8`, `1/.16`, `1/4T`, `1/16` (alapérték), `1/32`. A `.` pontozott, a `T` triola értéket jelent. Rövidebb érték = gyorsabb sáv. Ugyanez a sebesség az arpeggiátoré is (lásd az [5. fejezetet](05-szuro-burkolo-hangmodok.md)).
- **RND STEP**: az **RND SEQ** kapcsolóval együtt működik (lásd lent): a sáv ekkora lépésblokkokra oszlik. Értékei: OFF / 1 / 2 / 4 / 8 / 16.

## A STEPS fül

A fiók **STEPS** füle a lépés-szerkesztés részleteit tartalmazza.

### Bevitel-módok

- **AUTO-STEP**: lépésenkénti felvételnél (REC be, leállítva) a kurzor automatikusan a következő lépésre ugrik, amint elengedted az összes lenyomott billentyűt. Így akkordokat és sorokat gyorsan bevihetsz.
- **TIE**: kötött (hosszú) hang bevitele. Kattints a kezdő lépésre, játssz le és tarts nyomva egy billentyűt, majd kattints a végső lépésre. A hang a két lépés között végig szól (a végső lépést is beleértve). A végső lépésnek a kezdő után kell lennie, a kötés nem fordulhat körbe a sáv végén. A narancs súgósor végigvezet a lépéseken.
- **FOLLOW**: a látható oldal követi a lejátszófejet.

### A kijelölt lépés

A panel mutatja a kijelölt lépés számát (`STEP n`), a valószínűségét, a **NOTES** listát (a lépés hangjai) és a **LOCKS** listát (a P-lockok). Mindkét listában az elemek melletti **✕** törli az adott hangot vagy zárat.

### Sáv-eszközök

| Gomb | Hatás |
|---|---|
| **DUPLICATE ×2 / ×4** | megduplázza / megnégyszerezi a sáv hosszát: a meglévő lépéseket lemásolja a hosszabbított részre (legfeljebb 64 lépésig) |
| **CLEAR NOTES** | a kiválasztott réteg sávjának minden hangját törli (a P-lockok megmaradnak) |
| **CLEAR LOCKS** | a sáv minden P-lockját törli (a hangok megmaradnak) |
| **RND SEQ** | véletlenszerű lépéssorrend, minden rétegre bekapcsolva; a blokk méretét rétegenként az RND STEP adja. Ha az RND STEP értéke OFF, a sáv a megszokott sorrendben játszik |
| **TRANSPOSE** | az egész pattern eltolása félhangokban (−12 … +12); a tárolt hangok nem változnak, csak a lejátszás. Az eltolás a következő ciklus elején lép érvénybe |
| **MUTE: SEQ** | a némítás módja: kikapcsolva (SND) a lenémított réteg teljesen néma, bárki játssza; bekapcsolva (SEQ) csak a sequencer hangjai némulnak, a billentyűzettel továbbra is játszhatsz. A beállítás a projekttel mentődik |

Az RND SEQ bekapcsolt állapotában az RND STEP szerinti blokkok véletlen sorrendben játszódnak le, a blokkon belül a lépések sorban.

## Valószínűség (DICE) és P-lockok

### Valószínűség

Minden lépésnek lehet valószínűsége: **25 / 50 / 75 / 90 / 100 %**. Kisebb érték esetén a lépés csak olykor szólal meg, és a döntés minden ciklusban újra, véletlenszerűen születik. Beállítható a lépésmenüből és a piano roll PROB gombjaival.

Az arpeggiátor külön **DICE** gombja (ARP módban, lásd az [5. fejezetet](05-szuro-burkolo-hangmodok.md)) más funkció: az arpeggio hangjainak megszólalási esélyét állítja.

### P-lockok (paraméterzárak)

A P-lock egy réteg-paraméter értéke, amely csak az adott lépés lejátszása alatt érvényes. Háromféleképpen hozhatsz létre:

1. **Közvetlenül**: tartsd lenyomva a lépésgombot, és mozgass egy gombot. A gombok közben a lépés zárolt értékeit mutatják; a lépés elengedésekor visszaállnak az alapértékek.
2. **Felvétellel (PRM REC)**: lejátszás közben a gombok mozgatása az aktuális lépés P-lockja lesz (lásd lent).
3. **Sound lock**: a lépésmenüből, egyszerre hét hangzás-paraméterre.

Nem zárolható paraméterek: MUTE, LENGTH (SeqLength), RND STEP, a réteg KEY-e, NOTE, STRUCTURE és a hangmód (VOICE MODE). A globális paraméterek (VOL, BPM, FX, TUNE ALL ...) nem rétegparaméterek, ezért nem is zárolhatók.

A zárak a lépés lejátszásakor lépnek érvénybe, és a következő lépésnél visszaállnak az alapértékre. A lépésgombon és a piano roll vonalzóján narancs pont jelzi őket, a **LOCKS** listában pedig egyenként törölhetők.

## Felvétel

A felvételhez a transzport gombjai tartoznak (lásd a következő részt).

### Lépésenkénti felvétel (step recording)

1. Kapcsold be a **REC** gombot, és legyen leállítva a lejátszás (`STEP REC` kiírás).
2. Jelölj ki egy lépést (kattintás vagy `←` / `→`).
3. Játssz le egy hangot: a hang a kijelölt lépésre kerül. Ugyanannak a hangnak újabb lejátszása **kikapcsolja** (a billentyű kapcsolóként működik).
4. Ha az **AUTO-STEP** be van kapcsolva, a kurzor a billentyűk elengedése után a következő lépésre lép.

A tárolt hang a TRANSPOSE ellenében kerül a lépésre, így a hangok eltolás nélkül maradnak meg a mintában.

### Valós idejű felvétel

REC bekapcsolva, lejátszás közben a játszott hangok a lejátszófej aktuális lépésébe kerülnek (a legközelebbi lépéshatárra kerekítve). A billentyű lenyomvatartásának ideje lépésekben mérve a hang kötése lesz (legalább 1 lépés, a sáv végén nem fordul körbe).

Ha a REC be van kapcsolva, a PLAY indításakor előszámlálás (pre-count) fut: a metronóm kattan a beállított ütésszámig (alapérték 2 ütés), és csak utána indul a minta. Kikapcsolt REC-nél a PLAY azonnal indul.

### A felvételi gombok

| Gomb | Funkció |
|---|---|
| **REC** | felvételi mód: leállítva lépésenkénti, lejátszás közben valós idejű felvétel. Billentyű: `R` |
| **OVR** | overwrite: felvétel közben a lejátszófej által érintett lépések régi hangjai törlődnek, mielőtt az újak bekerülnének. Kikapcsolva a felvétel csak hozzáad a meglévő hangokhoz |
| **PRM REC** | paraméterfelvétel: lejátszás közben a gombok mozgatása az aktuális lépés P-lockjává válik, és azonnal hallható. Billentyű: `N` |

A felvételi állapotot a transzport mellett a `STEP REC`, `REC · realtime` és `pre-count n` felirat mutatja.

## Transzport

| Gomb | Funkció |
|---|---|
| **PLAY** | elindítja az aktuális pattern lejátszását az 1. lépéstől (vagy a beállított kezdőpontról, lásd a [11. fejezetet](11-piano-roll.md)); lejátszás közben újraindítja. Normál PLAY mindig az aktuális patternt játssza, a dal-láncot a **PLAY SONG** gomb. Billentyű: `Szóköz` |
| **STOP** | leállítja a lejátszást, és gyors, kattogásmentes lecsengéssel elengedi az összes sequencer-hangot. `Shift`+kattintás természetes leállítás: a hangok a saját release-ükkel cseng ki. Billentyű: `Szóköz` lejátszás közben, `Shift+Szóköz` a természetes leállításhoz |
| **NAT** | ha be van kapcsolva, a STOP mindig természetesen állít le |
| **METRO** | metronóm be / ki. Billentyű: `M` |
| **PLAY SONG** | a SONG-lánc lejátszása (lásd a [12. fejezetet](12-patternek-es-song.md)) |

A PLAY, STOP, REC és PRM REC gombokon jobb kattintásra megnyílik a **MIDI Learn** menü, így külső vezérlő gombjaihoz rendelheted őket.

Egy leállított lejátszó STOP-ja újból megnyomva törli a piano rollban beállított kezdőpontot (a részletek a [11. fejezetben](11-piano-roll.md)).

### Metronóm és előszámlálás

A **METRO** gombon jobb kattintásra egy menü nyílik:

- **Volume**: a metronóm hangereje, 0–15 (az alapérték 8; 0 = néma).
- **Pre-count (realtime REC)**: az előszámlálás hossza OFF, 1 … 8 ütés. Az előszámlálás csak REC bekapcsolt állapotában fut.

A metronóm minden negyedik ütésnél magasabb hangot ad (hangsúly). Az előszámlálás kattogása akkor is szól, ha a METRO ki van kapcsolva. Mindkét érték a projekt része, vele együtt mentődik.

### BPM

A **BPM** mező a tempó ütés per percben (40–250). Ez határozza meg a lépések hosszát, az arpeggiátor sebességét és a tempóhoz kötött effektek időzítését. A tempó a palette-hez tartozik (lásd a [12. fejezetet](12-patternek-es-song.md)). Alatta a **PTN / GLBL** kapcsoló dönti el, hogy palette-váltáskor átveszed-e a palette tempóját (PTN) vagy megmarad a jelenlegi (GLBL).

Ha a MIDI fülön az óra-forrás MIDI-re van állítva, a tempót a külső óra határozza meg, és a BPM nem állítható kézzel (lásd a [14. fejezetet](14-midi-es-launchkey.md)).

## Tippek

Tipp: ha poliritmust szeretnél, adj a rétegeknek eltérő LENGTH-et (pl. 16, 12 és 7 lépés). A hosszabb sáv ciklusa határozza meg a pattern ciklusát, a rövidebbek közben többször körbefordulnak, és minden ciklusban más hangkombinációk ütköznek.

Tipp: ha ambient anyaghoz hosszú, lassan változó hangokat keresel, használj kötést (TIE) és hosszú lépéshosszat (NOTE: `1/1`, `2/1`), kis valószínűséggel (25–50 %) megszórt lépésekkel.

Tipp: a piano rollban gyorsabb a hangok pontos beírása és hosszuk húzása; a STEPS fül a P-lockok és a lépésenkénti beállítások kényelmes kezelőfelülete. Mindkettő ugyanazt a sávot szerkeszti.

---

[← Előző](09-hangolas.md) · [Tartalom](README.md) · [Következő →](11-piano-roll.md)

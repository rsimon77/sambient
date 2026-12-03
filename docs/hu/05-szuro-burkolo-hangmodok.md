# 5. Szűrő, burkoló és hangmódok

Minden réteg hangja az oszcillátor után egy **szűrőn**, majd egy **AR burkolón** (envelope) halad át, végül a keverő-csíkon (LEVEL, PAN, send-ek) keresztül jut a kimenetre. Ez a fejezet a szűrőt, a burkolót és a velocity-t, valamint a **hangmódokat** (POLY, MONO, LEGATO, UNISON, ARP) és a HOLD funkciót írja le.

## Szűrő (FILTER)

A szűrő minden rétegen azonos felépítésű, **12 dB/oktáv** meredekségű állapotváltozós szűrő, amely modulálva sem ad kattanást. A szűrő típusát a `FILTER` mellett álló szegmens-gombok választják ki.

| Típus | Hatás |
|---|---|
| `Off` | Nincs szűrés: a jel közvetlenül a burkolóra megy. |
| `LPF` | Aluláteresztő: a vágási frekvencia fölötti részeket csökkenti, a hang lágyabb, sötétebb lesz. |
| `HPF` | Felüláteresztő: a vágási frekvencia alatti részeket csökkenti, a hang vékonyabb, levegősebb lesz. |
| `BPF` | Sáváteresztő: csak a vágási frekvencia körüli sávot engedi át; a `RESO` ilyenkor a sáv szélességét állítja. |

A típus váltásakor a program ~15 ms alatt úsztatja át a két szűrő-kimenetet, így játék közben is kattanásmentesen váltogathatsz.

### CUTOFF és RESO

| Paraméter | Tartomány | Leírás |
|---|---|---|
| `CUTOFF` | 70 Hz – 14,4 kHz | A szűrő vágási frekvenciája, exponenciális skálán (a gomb közepén kb. 1 kHz). LPF-nél e fölötti, HPF-nél e alatti tartományt vágja; BPF-nél a sáv közepe. Alapérték: 80 (kb. 2 kHz). |
| `RESO` | LPF / HPF: Q 0,3 – 10; BPF: 3,3 – 0,5 oktáv | A rezonancia a vágási frekvencia körül. LPF / HPF esetén a Q-t állítja (a kijelzés `Q 2.5` formájú). BPF-nél a **sávszélességet**: minél nagyobb az érték, annál keskenyebb a sáv (a kijelzés oktávban: `1.2 oct`). Alapérték: 30. |

A Q = 10 körüli rezonancia már élesen kicsengő, „sípoló" hangot ad a vágási frekvencián; ambient hangzásban általában mérsékelt értékek használhatók jól.

**Tipp:** a `CUTOFF`-ot mozgasd LFO-val (`FL.CO` cél, lásd [6. fejezet](06-modulacio.md)), így lassan „lélegző" hangszínt kapsz. A `RESO`-t szintén lehet modulálni (`FL.RS`).

## AR burkoló

A burkoló szerkezete **Attack – Release**: nincs külön decay és sustain szakasz. A billentyű lenyomásakor a hangerő az `ATTACK` idő alatt éri el a teljes szintet, és ott marad, amíg a billentyűt nyomva tartod; elengedéskor a `RELEASE` idő alatt cseng le. A szakaszok analóg jellegű, exponenciális görbéket követnek.

| Paraméter | Tartomány | Leírás |
|---|---|---|
| `ATTACK` | 0 ms – 10 s | A felfutási idő: ennyi idő alatt éri el a hang a teljes hangerőt. Exponenciális skála, finom felbontással a rövid időknél (a gomb közepe kb. 0,8 s). Alapérték: 50. |
| `RELEASE` | 0 ms – 10 s (DRONE struktúráknál 20 s) | A lecsengési idő a billentyű elengedése után (a −60 dB-ig tartó idő). Alapérték: 70. |

**Tipp:** ambient pad-hez használj hosszú attack-ot (2–5 s) és hosszú release-t. A drone-ok a 20 másodperces release-szel akkor is szólnak tovább, amikor már rég elengedted a billentyűt.

### VELO és a velocity

A hangerő a **velocity**-től (lenyomás erőssége) is függ. A hatás enyhe: a legkisebb velocity kb. −30 dB-lel halkabb, a legnagyobb 0 dB.

- A **MIDI-billentyűzet**, a szekvenszer és a piano roll saját velocity-t használ (a lépés vagy hang velocity-je).
- Azoknak a forrásoknak, amelyeknek nincs velocity-je (elsősorban a **számítógép-billentyűzet**), a `VELO` gomb ad **rögzített velocity**-t, 1–127 között (alapérték 100).
- A képernyő-zongorán a billentyű alsó részére kattintva erősebb a hang (velocity 40–127).

## Oktáv

A szűrő-sorban a `−` és `+` gombok a réteg oktáv-eltolását állítják (−3 … +3). Részletek a [3. fejezetben](03-retegek-es-hangforras.md#octave).

## Hangmódok (VOICE)

A `VOICE` szakasz az alsó sor jobb oldalán a rétegen szólaló hangok kezelését választja ki. Öt mód van:

| Mód | Felirat | Mit csinál | Beállítás |
|---|---|---|---|
| Polifonikus | `POLY` | Minden lenyomott billentyű külön hangot szólaltat meg. | nincs |
| Monofonikus | `MONO` | Egyszerre egy hang szól (a legutóbb lenyomott billentyű); minden új hang újraindítja a burkolót. | `GLIDE` |
| Legato | `LGT` | Egy hang szól; átfedő hangoknál a burkoló nem indul újra, csak a hangmagasság csúszik át. | `GLIDE` |
| Unison | `UNI` | Hangonként négy hang szól egyszerre, kissé elhangolva és sztereóban szétosztva. | `UNISON DETUNE` |
| Arpeggiátor | `ARP` | A lenyomott hangokból arpeggiót játszik. | `TYPE`, `NOTE`, `DICE` |

A kiválasztott mód alatti terület mindig az adott módhoz tartozó vezérlőket mutatja; POLY-nál a `POLY: no voice adjustment` felirat áll.

Az egyszerre megszólaló akkordokról (egy billentyű = egy akkord) a [19. fejezet](19-akkordmod.md) szól; az akkordmód a hangmódokkal együtt működik.

A hangmód **rétegenként** állítható. Módváltáskor a réteg minden megszólaló hangját elengedi, majd a még lenyomva tartott (vagy HOLD-dal rögzített) billentyűket az új módba újra betáplálja.

### POLY

A legegyszerűbb mód: annyi hang szólhat egyszerre, amennyit lenyomsz (synth rétegen 16, a NOISE rétegen 8). Nincs további beállítás. Ez az alapértelmezett.

### MONO

Egy hang szól egyszerre. Ha több billentyűt tartasz lenyomva, mindig a **legutóbb lenyomott** szól (utolsó-hang prioritás); ha ezt elengeded, visszatér az előzőre, és újraindítja a burkolót. Minden új hang újraindítja a burkolót.

- `GLIDE` (0 ms – 10 s): a hangok közti csúszás ideje. Az új hang ennyi idő alatt csúszik át az előzőtől. 0 = azonnali váltás. Alapérték: 20.

### LEGATO (LGT)

Mint a MONO, de ha a hangok átfedik egymást (még nyomva tartod az előzőt, mikor a következőt lenyomod), a burkoló **nem indul újra**, csak a hangmagasság csúszik át a `GLIDE` szerint. Folyamatos, énekelhető vonalakhoz ideális.

**Tipp:** LEGATO + hosszabb `GLIDE` (kb. 300–800 ms) + `LPF` = klasszikus szóló-hangzás, portamentóval.

### UNISON (UNI)

Minden hanghoz **négy** hang szól egyszerre. A négy hang egymástól el van hangolva (a szélső kettő ±`UNISON DETUNE`, a belsők a harmada), és sztereóban szét van osztva, így vastag, „szuper-fűrészes" hangzást kapsz. Az összhangerő automatikusan visszaesik, hogy ne legyen hangosabb.

- `UNISON DETUNE` (0 – 20 cent): a négy hang egymástól való elhangolása; kis értéknél selymes kórus, nagyobbnál szélesen szétnyílt hang. Alapérték: 40 (kb. 6 cent).
- Mivel a réteg 16 hangját négyes csoportokban használja, UNISON módban egyszerre legfeljebb **4 különböző hang** szólhat a rétegen.
- A **NOISE rétegen nem elérhető**: ott a lista UNI eleme szürke, és ha átváltasz arra a rétegre egy UNISON-módban hagyott beállítással, a program POLY-ra állítja.
- Klasszikus polifónia-keretnél a költség négyszeres (lásd [3. fejezet](03-retegek-es-hangforras.md#polifónia-és-oszcillátor-keret)).

### ARP

Az arpeggiátor a lenyomott hangokat egyenként, ismétlődően szólaltatja meg. Az `ARP` mód három vezérlőt ad: `TYPE`, `NOTE`, `DICE`.

**TYPE – járási irány.** Példa a C–E–G hangokkal:

| Típus | Leírás | Példa |
|---|---|---|
| `UP` | felfelé, növekvő sorrendben | C E G |
| `DOWN` | lefelé, csökkenő sorrendben | G E C |
| `U.D` | fel-le, a szélső hangokat nem ismételve | C E G E |
| `D.U` | le-fel, a szélső hangokat nem ismételve | G E C E |
| `U.A.D` | fel-és-le, a szélső hangokat megismételve | C E G G E C |
| `D.A.U` | le-és-fel, a szélső hangokat megismételve | G E C C E G |
| `RNDM` | véletlen: minden lépésben egy véletlenszerűen választott lenyomott hang | |
| `UP+1` | felfelé, majd ugyanaz egy oktávval magasabban | C E G C' E' G' |
| `UP+2` | felfelé, majd ugyanaz egy, majd két oktávval magasabban | |
| `DN−1` | lefelé, majd ugyanaz egy oktávval mélyebben | |
| `DN−2` | lefelé, majd ugyanaz egy, majd két oktávval mélyebben | |
| `P.O` | lejátszási sorrend (Play Order): a hangok olyan sorrendben, ahogy lenyomtad őket | |

**NOTE – sebesség.** Az arpeggiátor lépéshossza a tempóhoz (BPM) képest. Ugyanez a paraméter a szekvenszer lépéshossza is (lásd [10. fejezet](10-szekvencer.md)). Az értékek hossz szerint csökkenő sorrendben:

`8/1` · `4/1` · `3/1` · `2/1` · `1/1` · `1/2` · `1/.4` · `1/4` · `1/.8` · `1/2T` · `1/8` · `1/.16` · `1/4T` · `1/16` · `1/32`

A pont (`.`) pontozott hosszt, a `T` triolát jelent; `1/.4` tehát pontozott negyed, `1/.16` pontozott tizenhatod. Az alapérték `1/16`. Minden hang a lépés kb. 60 %-áig szól. Az arpeggiátor órája szabadon fut (nem indul újra, ha menet közben új hangot adsz hozzá).

**DICE – valószínűség.** Az arpeggiátor kockája: annak az esélye, hogy egy arpeggio-hang megszólal. 100 % = minden lépés szól; alacsonyabb értéknél a lépések egy része véletlenszerűen kimarad (25 % = átlagosan minden negyedik hang szól). Tartomány: 25 – 100 %, alapérték 100 %. Ez csak ARP módban látszik és hallható.

**Tipp:** az ARP-ot HOLD-dal (lásd lent) kombinálva a lenyomott akkord a billentyűk nyomva tartása nélkül is arpeggiál; a `DICE`-szal pedig organikusan hézagos, generatív mintát kapsz.

## HOLD

A **HOLD** funkció „rögzíti" a hangokat: a hang tovább szól, amikor már elengedted a billentyűt. Ambient játékban ez azt jelenti, hogy kényelmesen egymásra rétegezhetsz hangokat, vagy meghagyhatsz egy akkordot, amit az ARP vagy a hosszú release dolgoztat meg.

A HOLD a **KEYBOARD** fülön található (a fiók fülsorában, lásd [2. fejezet](02-felulet.md)), a képernyő-zongora mellett:

- Kapcsold be a `HOLD` gombot. Ezután a zongora-billentyű (vagy számítógép-billentyű) **kattintása rögzíti / feloldja** a hangot a kiválasztott rétegen: egyszer kattintva a hang szól tovább, még egyszer kattintva elengedi.
- A rögzített hangok a zongorán külön jelöléssel látszanak.
- `Release holds`: elengedi a kiválasztott réteg rögzített hangjait. **Shift + kattintás**: az összes réteg hangjait elengedi.

A HOLD **rétegenként** működik, és minden hangmóddal együtt használható: MONO / LEGATO módban a rögzített hangok közül az utoljára rögzített szól; ARP módban a rögzített hangok adják az arpeggio hangkészletét.

> A **szusztain-pedál** (MIDI) szintén működik: POLY / UNISON módban a hangok release-e a pedál felengedéséig késik; a többi módban a pedállal tartott hangok az utolsó-hang logika szerint maradnak életben. A MIDI-ről a [14. fejezet](14-midi-es-launchkey.md) szól.

---

[← Előző](04-strukturak.md) · [Tartalom](README.md) · [Következő →](06-modulacio.md)

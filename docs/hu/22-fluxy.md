# 22. FLUXY (szeletelt mintás struktúra)

A **FLUXY** a hetedik struktúra (STRUCTURE): az oszcillátora nem egy wavetable, hanem egy **rövid hangszerfelvétel, felszeletelve**. A felvétel (a **forrás**) 256 időszeletre van vágva; a **POSITION** (a `HARMONIC` gomb) kiválasztja, hol jársz a felvételben, a **SCAN** (a MOD) pedig lassan végigsöpri a szeleteket, így a hang folyamatosan alakul. Minden szelet körbeismétlődik (loop), tehát a megnyomott hang **a végtelenségig kitartható**, és közben csendesen változik: a vonós hang felfut, a harang elhal, a kórus magánhangzója átalakul.

A FLUXY a szintetizátor-rétegeken (L1–L3) érhető el; a NOISE rétegen nincs.

> A 12 gyári forrást a Sambient **maga állítja elő kódból** (fizikai modellezéssel: húrok, fúvós csövek, harang- és üvegmodellek, énekhang-szűrők), nem tartalmaz sem külső felvételt, sem sampler-anyagot. A saját WAV-jaid betöltésével viszont bármilyen hangból FLUXY-forrást csinálhatsz.

## Bekapcsolás

1. Válassz egy synth réteget (L1–L3).
2. Az OSC szakaszban a `STRUCTURE` sorban kattints a **FLXY** szegmensre.
3. A WAVE-lépegető alatti sávban megjelennek a FLUXY vezérlők (a hullámforma-előnézet helyén). Válassz forrást a **SRC** listából, nyomj le egy billentyűt, és mozgasd a **POSITION** gombot.

Mivel a FLUXY-vezérlők a WAVE előnézetének helyét veszik át, **a spektrumanalizátor FLUXY rétegen nem látszik** (a helyét a vezérlők foglalják el); más struktúrára váltva újra megjelenik. A felület mérete nem változik, az ablak legkisebb mérete (1240 × 840) mellett is elfér minden.

## A vezérlők

A FLUXY-ban több gomb jelentése megváltozik, ezért a feliratuk is átíródik (a tooltip is követi):

| Vezérlő | FLUXY-ban | Mit csinál |
|---|---|---|
| `SUB WAVE` (WAVE) | al-oszcillátor hullámformája | A 32 wave valamelyike a **sub** (al-) oszcillátornak. A sub a wave középső (32.) keretét játssza. |
| `SRC` | forrás | 12 gyári forrás, majd a saját helyek **U1 … U8** (a betöltött fájl nevével, üres helyen `—`-vel). Új hangok az újonnan választott forrással szólnak, a már szóló hangok a régivel fejezik be. |
| `LOAD…` | WAV betöltése | Saját WAV betöltése a kiválasztott U helyre (lásd alább). |
| `CLR` | törlés | A kiválasztott saját hely kiürítése. Gyári forrásnál inaktív. |
| `LOOP` | `SHORT` / `MED` / `LONG` | Mekkora darabot ismétel a szelet, és mennyi ideig úszik át a vége az elejébe: kb. **20 / 150 / 420 ms** hosszú ismétlés, 5 / 20 / 60 ms átúsztatással. `SHORT` = hullámtábla-szerű, állandó hangszín (a hang mozgása elvész); `MED` (alapérték) = a vibrátó, a lebegés és a levegőzaj nagy része megmarad; `LONG` = a hangszer lassú mozgása (vibrátó, kórus-lebegés, légzés) teljesen megmarad, de az ismétlés néha hallható lüktetés. Hangmagasságot tartó forrásnál az ismétlés egész számú periódus (a legjobb illesztésre legfeljebb fél periódussal igazítva), hangmagasság nélkülinél a legjobban korreláló vég. Váltáskor a hang 5 ms alatt úszik át, nem kattan. |
| `ONSET` | `OFF` / `ON` | **Természetes hangindítás.** `ON` (alapérték): minden új hang a forrás valódi kezdetével indul (pengetés, harangütés, lélegzet-indítás, vonókezdés), a hangmagassághoz transzponálva; kb. 80 ms után 120 ms alatt átúszik a `POSITION` szerinti szeletbe. `OFF`: a hang rögtön az ismétlődő szeletben indul (tiszta, folyamatos hangszín: pad, drón). Csak az új hangokra hat. |
| `SUB` (SUB OCT) | −2 … +2 | Az al-oszcillátor oktáv-eltolása. Az átállás 5 ms alatt csúszik át, nem kattan. |
| `POSITION` (HARMONIC) | 0 – 127 | A szelet helye a felvételben: 0 az első, 127 az utolsó. Folyamatos, a szomszédos szeletek között átúszik, így kézzel és LFO-val is simán söpörhető. |
| `PITCH` | ±12 félhang | A **minta** hangmagasságának eltolása (5 centes lépésekben). A sub nem követi, az a hangot követi. |
| `SUB DET` (DETUNE) | ±50 cent | Az al-oszcillátor finomhangolása a mintához képest (négyzetes görbe, a közepe körül finom). |
| `SMP<>SUB` (BALANCE) | 0 – 127, közép `CNTR` | A minta és az al-oszcillátor egyenlő teljesítményű keveréke. Balra csak a minta, jobbra csak a sub szól. A sub 6 dB-lel a minta alatt van, így középállásban is a forrás vezet; a gyári presetek 18–30 körül állnak. |
| `SCAN RATE` (MOD RATE) | 0,02 – 30 Hz | A söprés sebessége a szeleteken át (a tempóhoz is köthető). |
| `SCAN WIDTH` (MOD DEPTH) | 0 – 127 | A söprés szélessége a POSITION körül: 0 = egyetlen szeleten áll (fagyasztott), 127 = a teljes forrást bejárja. |
| `MOD SHAPE` | 24 forma | A söprés útvonala: a fűrész felfelé, a fordított fűrész lefelé, a háromszög oda-vissza, a `SmoothRandom` véletlen sétával halad. A **RampDown a „backtide"**: visszafelé söpör, miközben a közép ciklusonként a szélesség nyolcadával előre csúszik. A söprés a felvétel két végén visszapattan. |
| `ROOT` | C-1 … G9 | Csak saját forrásnál: az alaphang, amelynél a fájl változatlan hangmagassággal szól (lásd alább). |

A `CUTOFF`, `RESO`, `ATTACK`, `RELEASE`, az LFO-k, a hangmódok (POLY / MONO / LGT / UNI / ARP), a CHORD és a send-ek **változatlanul** működnek: a szűrő és a burkoló a FLUXY oszcillátor után következik. A hang a megnyomott billentyű hangján szól (a forrás a saját **root** hangjához képest transzponálva), az arpeggiátor, az akkordmód és az UNISON is együttműködik vele.

A kijelzőn és a réteg-csíkon a réteg `FLXY · BOW1` formában látszik (a struktúra és a forrás neve).

### Polifónia-keret

A FLUXY hangja a klasszikus polifónia-keretben (lásd [3. fejezet](03-retegek-es-hangforras.md)) **3 oszcillátornak** számít (minta, átúsztatás, sub), független a BALANCE állásától; UNISON módban hangonként 12.

## A 12 gyári forrás

Mindegyik mono, 32 kHz, 4–5 másodperces, és úgy van elkészítve, hogy a tartott részük gazdag és a többitől jól megkülönböztethető legyen, és hogy a hangszín a forrás hossza mentén változzon (így a `POSITION` és a SCAN tényleg más hangot ad). A hangszín-különbséget teszt őrzi: a 12 forrás páronként legalább 6 dB-lel eltér, és egyik sem közelít a tiszta szinuszhoz.

| # | Név | Hang | Alaphang | Karakter |
|---|---|---|---|---|
| 1 | `BOW1` | hegedű: vonós húr (waveguide-modell, vonó-súrlódás), a vonó a bridge mellől (fényes, karcos) a lágy helyzet felé csúszik; vibrato, vonózizegés, hegedűtest-rezonanciák | A3 | fényes hegedű, karcosból lágyba |
| 2 | `BOW2` | cselló: hosszú húr, erős vonónyomás, zajjal moduláló vonósebesség, a vonó a bridge felé csúszik; mély testrezonanciák | E2 | mély cselló, lágyból fényes, csikorgó |
| 3 | `PLUCK` | gitár: pengetett húr (kiterjesztett Karplus–Strong), háromszor újrapengetve, más-más pengetési ponton; fás hangtest | G3 | pengetett gitár, hosszú lecsengés |
| 4 | `HARP` | hárfa: nagyon fényes, ujjal pengetett húr, újrapengetve, öt együtt rezgő (szimpatikus) húr, csillogó hangtest | G4 | fényes hárfa, együttrezgéssel |
| 5 | `BREATH` | fuvola: additív harmonikus hang, amelynek felső harmonikusai a fúvónyomással nőnek (leheletes suttogásból fényes hang), vibrato, erős fúvókazaj, a cső rezonanciáin csengő zaj, „chiff" | A4 | leheletes fuvola, suttogásból hangba |
| 6 | `REED` | klarinét: egynyelves nád (páratlan harmonikusok), a nyomás lágyból búgóvá nő, a furat visszaverése közben kivilágosodik, tremolo | A3 | klarinét: lágyból búgó |
| 7 | `BELL` | modális szintézis: 12 inharmonikus rezgésmód, elhangolt párok, ütés-zaj | C4 (hangmagasság nélküli) | fémes harang: fényes ütés, mély zengés |
| 8 | `GLASS` | dörzsölt üveg: hat enyhén nyújtott üvegtál-módus lebegő párokban, mindegyik lassan hullámzó amplitúdóval, módusonként csengő súrlódászaj | C5 | üveg-harmonika, lebegő, csillámló |
| 9 | `CHOIR` | hat elhangolt „énekes" (vibrato, jitter, shimmer, váltakozó belépések) egy sötét magánhangzó-szűrőn, amely „úú" és „óó" között lélegzik | A3 (hangmagasság nélküli) | sötét „úú" kórus, széles kórus-lebegés |
| 10 | `VOWEL` | két „énekes" erős vibrátóval, világos színezettel: a formánsok i → e → a → o → u irányba csúsznak a forrás mentén | E3 | magánhangzó-morf (i-től u-ig) |
| 11 | `TINE` | elektromos zongora hangvilla: alaphang-pár, kitartó harangszerű felső rezgések, kalapács-koppanás, tremolo | A3 | e-piano harang-felhangokkal és tremolóval |
| 12 | `DUST` | három elhangolt vonós hang (C–G–C) lassú duzzadással, ropogó impulzus-réteggel | C4 | elhangolt pad-akkord, szemcsés |

A forrásokat a fejlesztői eszköz (`tools/FluxPack`) generálja determinisztikusan; a részletes technikai leírás a `src/Sambient.Dsp/Flux/SOURCES.md` fájlban van (angolul).

## Saját WAV: U1 … U8

Nyolc saját helyre töltheted be a saját hangfájljaidat.

1. Válassz egy FLUXY réteget, és a `SRC` listában egy **U** helyet (vagy hagyd gyári forráson: ilyenkor az első üres U hely kapja a fájlt, és a réteg át is vált rá).
2. Kattints a **LOAD…** gombra, és válassz egy `.wav` fájlt.
3. A betöltés a **háttérben** fut (a program közben nem akad; az állapotsorban „elemzés…" látszik). Kész, ha a hely neve megjelenik a listában, és a `SRC` alatt a hossz és a felismert alaphang.

Mi történik a fájllal:

- **Monóra keveredik** (a sztereó csatornák átlaga), és **32 kHz-re** konvertálódik.
- A fájl **legfeljebb első 8 másodpercét** használja a program; a halk elejét és végét levágja (−50 dBFS alatt).
- Legalább **0,25 s** hangos anyag kell, a szeleteléshez pedig kb. fél másodperc.
- A hely neve a **fájlnévből** lesz (legfeljebb 8 nagybetű, pl. `Dream Pad.wav` → `DREAM PA`).
- A program felismeri a hangmagasságot (hangszerhangoknál), és ezt állítja be **root**-nak; ha nem talál stabil hangmagasságot (zaj, harang, ütős), a root **C4**.

### ROOT

A **ROOT** az a hang, amelynél a fájl változatlan hangmagassággal szól. Ha a felismerés mellément (pl. oktávot tévedett), vagy másik hangnemhez szeretnéd igazítani, állítsd át: a változtatás után a program a háttérben újraelemzi a forrást, és az új hangok már az új rootot használják. Gyári forrásnál a ROOT nem látszik.

### Hibák

A hibás fájl semmit nem változtat; az állapotsorban magyar hibaüzenetet kapsz:

| Üzenet | Ok |
|---|---|
| „A fájl nem olvasható WAV-fájlként …” | nem WAV, sérült vagy hiányzik; támogatott: PCM 8/16/24/32 bit, float 32/64 bit |
| „A fájl túl rövid …” | 0,25 másodpercnél rövidebb |
| „A fájl néma …” | nincs benne hallható hang |
| „A fájl túl rövid a szeleteléshez …” / „túl halk vagy túl ritkás …” | nem vágható fel értelmesen 256 szeletre |

### Mentés a projektben

A saját források a **projektfájlba** kerülnek (a NOISE-minták mellé), így a projekt önálló. Egy 8 másodperces forrás kb. 680 KB a fájlban (base64), nyolc megtelt hellyel kb. 5,5 MB. A FLUXY réteg a forrását **állandó azonosítóval** tárolja (`F:BOW1` gyári, `U:3` saját), a hely számával együtt.

- Ha egy projekt olyan U helyre mutat, amelynek a hangja nincs a fájlban, betöltéskor **figyelmeztetést** kapsz, és a réteg csak az al-oszcillátort szólaltatja meg.
- Ha egy réteg olyan gyári azonosítót tartalmaz, amelyet az aktuális verzió nem ismer (újabb Sambientben készült projekt), figyelmeztetést kapsz, és az alapforrás (`BOW1`) szól.
- A régi projektek (FLUXY nélkül) változtatás nélkül, azonos hangzással töltődnek be, és a FLUXY nélküli projektfájlban nem jelenik meg a `fluxSources` szakasz.
- **Régebbi Sambient-verzióval** megnyitva egy FLUXY-s projekt rétege ATMOS2-ként szól (az ismeretlen struktúrát ATMOS2-re szorítja), és a FLUXY-beállítások elvesznek.

## Gyári FLUXY presetek

A réteg-preset listában (lásd [8. fejezet](08-presetek.md)) a `FACTORY` után egy külön **FLUXY** csoport áll, szintetizátor-rétegekre (L1–L3). Nyolc preset, mind a gyári forrásokat használja, és a többi gyári presethez hasonló hangerőre van állítva:

| Preset | Forrás | Jelleg |
|---|---|---|
| `FLUXY · BOW DRIFT` | `BOW1` | lassú háromszög-söprés, sub −1 oktáv |
| `FLUXY · LOW BOW TIDE` | `BOW2` | mély vonós, „backtide" söprés, oktáv −1 |
| `FLUXY · PLUCK BLOOM` | `PLUCK` | rövid átúsztatás, véletlen söprés, kissé elhangolt sub |
| `FLUXY · BREATH PAD` | `BREATH` | hosszú átúsztatás, lassú lefelé söprés, hosszú burkoló |
| `FLUXY · BELL GARDEN` | `BELL` | széles véletlen söprés, sub −2 oktáv, sok reverb és shimmer |
| `FLUXY · GLASS SHIMMER` | `GLASS` | magas pozíció, shimmer-send, lassú felfutás |
| `FLUXY · CHOIR HALL` | `CHOIR` | lassú háromszög-söprés, sok reverb |
| `FLUXY · DUST DRONE` | `DUST` | teljes szélességű backtide, sub −2 oktáv, oktáv −1, hosszú release |

A `HARP`, `REED`, `VOWEL` és `TINE` forrás a `SRC` listából bármelyik FLUXY rétegen kipróbálható.

## Tippek

- **Mozgás a hangban:** állítsd a `SCAN WIDTH`-ot 30–60 körülire, a `SCAN RATE`-et lassúra (20–35), és a `MOD SHAPE`-et háromszögre vagy `SmoothRandom`-ra. Ha egy helyen áll meg a hang, a `SCAN WIDTH` 0.
- **Melegség és mélység:** a `SMP<>SUB` gombbal keverd alá az al-oszcillátort, `SUB OCT` −1 vagy −2, és válassz tompább hullámformát (`SIN.S`) a `SUB WAVE`-en.
- **Tisztább vagy élőbb ismétlés:** `LOOP` = `SHORT` a hullámtábla-szerű, állandó hangszínhez; `MED` (alapérték) és `LONG` megtartja a vibrátót, a lebegést, a levegőzajt, kórusnál és fúvósnál ezek adják az élő hangot.
- **Pad vagy drón:** kapcsold `OFF`-ra az `ONSET`-et, ha nem akarod, hogy minden hang a forrás kezdetével (pengetés, lélegzet) induljon.
- **Saját felvétel:** a legjobb forrás egy 2–8 másodperces, egyenletes, hangmagasságot tartó hang (pl. egy hangszer hosszan kitartott hangja) vagy egy lassan változó textúra. Zajos vagy ütős fájlnál a root `C4`; állítsd a kívánt hangra.
- **Sok réteg, kevés processzor:** a FLUXY egy hang 3 oszcillátornyi terhelés, UNISON módban 12; a polifónia-keretet vagy a hangszámot ennek megfelelően tervezd.

## Hibaelhárítás

- **Csak az al-oszcillátor szól, a minta nem:** a kiválasztott U hely üres, vagy a gyári források még töltődnek az indítás után (néhány tized másodperc). A `BALANCE` teljesen jobbra állítva (`SMP<>SUB`) is elnémítja a mintát.
- **A betöltött fájl hangmagassága nem stimmel:** állítsd át a `ROOT`-ot a fájl tényleges alaphangjára.
- **Kattogás vagy lüktetés a loopban:** `SHORT` állásban tiszta, de mozdulatlan; ha lüktetést hallasz `LONG`-on, próbáld `MED`-et, és válassz egyenletesebb szakaszt a `POSITION`-nel.
- **Minden hang ugyanúgy indul:** ez az `ONSET` (a forrás valódi kezdete); `OFF`-fal a hang rögtön a `POSITION` szerinti szeletben indul.
- **Régi projekt másképp szól:** a régi FLUXY rétegek az új, hosszabb `LOOP`-hosszakkal és a természetes hangindítással szólnak (a beállítások megmaradtak, a hang élőbb).

[← Előző: Preset-csomagok](21-preset-csomagok.md) · [Tartalom](README.md)

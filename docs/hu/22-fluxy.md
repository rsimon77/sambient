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
| `LOOP` | `SHORT` / `MED` / `LONG` | A szeletek ismétlésének átúsztatása: kb. 5 / 20 / 60 ms. Rövid = pontos, tiszta ismétlés; hosszú = puha, elmosódott. Zajos és harang-jellegű forrásnál a `LONG` a legsimább. |
| `SUB OCT` | −2 … +2 | Az al-oszcillátor oktáv-eltolása. Az átállás 5 ms alatt csúszik át, nem kattan. |
| `POSITION` (HARMONIC) | 0 – 127 | A szelet helye a felvételben: 0 az első, 127 az utolsó. Folyamatos, a szomszédos szeletek között átúszik, így kézzel és LFO-val is simán söpörhető. |
| `PITCH` | ±12 félhang | A **minta** hangmagasságának eltolása (5 centes lépésekben). A sub nem követi, az a hangot követi. |
| `SUB DET` (DETUNE) | ±50 cent | Az al-oszcillátor finomhangolása a mintához képest (négyzetes görbe, a közepe körül finom). |
| `SMP<>SUB` (BALANCE) | 0 – 127, közép `CNTR` | A minta és az al-oszcillátor egyenlő teljesítményű keveréke. Balra csak a minta, jobbra csak a sub szól. |
| `SCAN RATE` (MOD RATE) | 0,02 – 30 Hz | A söprés sebessége a szeleteken át (a tempóhoz is köthető). |
| `SCAN WIDTH` (MOD DEPTH) | 0 – 127 | A söprés szélessége a POSITION körül: 0 = egyetlen szeleten áll (fagyasztott), 127 = a teljes forrást bejárja. |
| `MOD SHAPE` | 24 forma | A söprés útvonala: a fűrész felfelé, a fordított fűrész lefelé, a háromszög oda-vissza, a `SmoothRandom` véletlen sétával halad. A **RampDown a „backtide"**: visszafelé söpör, miközben a közép ciklusonként a szélesség nyolcadával előre csúszik. A söprés a felvétel két végén visszapattan. |
| `ROOT` | C-1 … G9 | Csak saját forrásnál: az alaphang, amelynél a fájl változatlan hangmagassággal szól (lásd alább). |

A `CUTOFF`, `RESO`, `ATTACK`, `RELEASE`, az LFO-k, a hangmódok (POLY / MONO / LGT / UNI / ARP), a CHORD és a send-ek **változatlanul** működnek: a szűrő és a burkoló a FLUXY oszcillátor után következik. A hang a megnyomott billentyű hangján szól (a forrás a saját **root** hangjához képest transzponálva), az arpeggiátor, az akkordmód és az UNISON is együttműködik vele.

A kijelzőn és a réteg-csíkon a réteg `FLXY · BOW1` formában látszik (a struktúra és a forrás neve).

### Polifónia-keret

A FLUXY hangja a klasszikus polifónia-keretben (lásd [3. fejezet](03-retegek-es-hangforras.md)) **3 oszcillátornak** számít (minta, átúsztatás, sub), független a BALANCE állásától; UNISON módban hangonként 12.

## A 12 gyári forrás

Mindegyik mono, 32 kHz, 3,5–4 másodperces, és úgy van elkészítve, hogy legyen mit söpörni benne (hangerő-hullámzás, felfutás-lecsengés, formáns-átmenet, váltakozó belépések).

| # | Név | Hang | Alaphang | Karakter |
|---|---|---|---|---|
| 1 | `BOW1` | vonóval megszólaltatott húr (waveguide-modell, vonó-súrlódás, gyanta-zaj, vibrato) | A3 | lassú, meleg vonós hullámzás |
| 2 | `BOW2` | hosszú húr, erős vonónyomás, zajjal moduláló vonósebesség | E2 | mély vonós, érdes, csikorgó |
| 3 | `PLUCK` | pengetett húr (kiterjesztett Karplus–Strong, két elhangolt polarizáció, hangtest-rezonanciák) | G3 | hosszan csengő pengetés |
| 4 | `HARP` | lágy, rövid helyen megpengetett húr, hat hangtest-rezonátorral | G4 | hárfaszerű, világos |
| 5 | `BREATH` | fuvola-modell (furat- és fúvókahossz, köbös nemlinearitás, leheletzaj) | A4 | leheletes, fuvolaszerű |
| 6 | `REED` | egynyelves nád (klarinétszerű, lassú nyomásfelfutás, tremolo) | A3 | lágy nádnyelv, harmónium-hullámzás |
| 7 | `BELL` | modális szintézis: 12 inharmonikus rezgésmód, elhangolt párok, ütés-zaj | C4 (hangmagasság nélküli) | fémes harang: fényes ütés, mély zengés |
| 8 | `GLASS` | nagy jósági tényezőjű módus-párok (üvegtál-arányok), súrlódászaj | C5 | üveg-harmonika, csillámló |
| 9 | `CHOIR` | négy elhangolt „énekes" egy „áá" formáns-szűrőn, váltakozó belépések | A3 | énekhangszerű kórus (nincs valódi énekfelvétel) |
| 10 | `VOWEL` | három „énekes", a formánsok a-ból o-n át u-ba csúsznak | E3 | a söprés a magánhangzót morfolja |
| 11 | `TINE` | elektromos zongora / acélnyelv: kalapács-koppanás, gyorsan halkuló rúdmód | A3 | e-piano jellegű |
| 12 | `DUST` | három elhangolt vonós hang (C–G–C) lassú duzzadással, ritkás szemcsés zajréteggel | C4 | elhangolt pad-akkord, szemcsés |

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
- **Tisztább ismétlés:** hangmagasságot tartó forrásnál (vonós, fuvola, nád) `LOOP` = `SHORT`; zajos, harang- vagy kórus-jellegű anyagnál `MED` vagy `LONG`.
- **Saját felvétel:** a legjobb forrás egy 2–8 másodperces, egyenletes, hangmagasságot tartó hang (pl. egy hangszer hosszan kitartott hangja) vagy egy lassan változó textúra. Zajos vagy ütős fájlnál a root `C4`; állítsd a kívánt hangra.
- **Sok réteg, kevés processzor:** a FLUXY egy hang 3 oszcillátornyi terhelés, UNISON módban 12; a polifónia-keretet vagy a hangszámot ennek megfelelően tervezd.

## Hibaelhárítás

- **Csak az al-oszcillátor szól, a minta nem:** a kiválasztott U hely üres, vagy a gyári források még töltődnek az indítás után (néhány tized másodperc). A `BALANCE` teljesen jobbra állítva (`SMP<>SUB`) is elnémítja a mintát.
- **A betöltött fájl hangmagassága nem stimmel:** állítsd át a `ROOT`-ot a fájl tényleges alaphangjára.
- **Kattogás a loopban:** próbáld a `LOOP`-ot `MED` vagy `LONG` állásra, és válassz egyenletesebb szakaszt a `POSITION`-nel.

[← Előző: Preset-csomagok](21-preset-csomagok.md) · [Tartalom](README.md)

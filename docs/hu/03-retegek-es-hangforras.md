# 3. Rétegek és hangforrás

A Sambient négy rétegből (layer) áll. Mindegyik réteg önálló hangszer a saját oszcillátorával, szűrőjével, burkolójával, modulációival és keverő-csíkjával; a négy együtt adja a teljes hangzást. Ez a fejezet a rétegek felépítését, a keverő-csíkot és az oszcillátor (OSC) szakaszt mutatja be. A struktúrákról a [4. fejezet](04-strukturak.md), a szűrőről és a burkolóról az [5. fejezet](05-szuro-burkolo-hangmodok.md) szól.

## A négy réteg

| Réteg | Név | Típus | Hangforrás |
|---|---|---|---|
| **L1** | DRONE | szintetizátor-réteg | BlendWave wavetable-motor (32 WAVE) |
| **L2** | PAD | szintetizátor-réteg | BlendWave wavetable-motor (32 WAVE) |
| **L3** | ATMOS | szintetizátor-réteg | BlendWave wavetable-motor (32 WAVE) |
| **L4** | NOISE | zaj- / mintalejátszó réteg | 8 zaj-textúra, a saját mintáid, vagy a vonalbemenet (LN.IN) |

A nevek (DRONE, PAD, ATMOS, NOISE) csak az induló hangzás szerepét jelzik: **L1–L3 teljesen egyforma felépítésű**, bármelyikben beállíthatsz bármilyen struktúrát és wave-et. Az indulási hangolás L1-en DRONE1, L2-n PAD1, L3-on ATMOS2 struktúrát használ, az L4 pedig az 1. zaj-textúrát (RAIN) szólaltatja meg.

Az L4 nem BlendWave motor, ezért nincs struktúrája, és néhány vezérlője másként viselkedik (lásd [A NOISE réteg](#a-noise-réteg) alább).

### Réteg kiválasztása

A felület közepén álló szerkesztő panel (OSC, FILTER, ENV, LFO-k, VOICE) mindig **a kiválasztott rétegre** vonatkozik. A kiválasztás ugyanezt a réteget célozza a billentyűzetekkel (képernyő- és számítógép-billentyűzet), a MIDI-vel és a szekvenszer-szerkesztéssel is.

Kiválasztani így tudsz:

- kattints a réteg csíkjának bal oldali gombjára (`L1 DRONE`, `L2 PAD`, `L3 ATMOS`, `L4 NOISE`), vagy
- nyomd meg az **1 – 4** számbillentyűt.

A kiválasztott csík kiemelt keretet kap, a szerkesztő panel fejléce pedig kiírja: `LAYER 2 · PAD`.

## A réteg-csík (mixer strip)

A felső sorban négy csík látszik egymás mellett, rétegenként egy. Minden csík bal oldalán a kiválasztó gomb, a **MUTE** kapcsoló, a rétegen beállított struktúra és wave rövid neve (pl. `PAD1 · EV.OD`), valamint az utoljára betöltött réteg-preset neve áll (lásd [8. fejezet](08-presetek.md)). Jobb oldalán négy gomb van:

| Gomb | Tartomány | Leírás |
|---|---|---|
| `LEVEL` | −végtelen … +6 dB | A réteg hangereje a keverőben. 0 = néma, a középállás (63,5) pontosan 0 dB, a maximum +6 dB. A pan és a send-ek *előtt* hat. |
| `PAN` | L 63 … C … R 63 | A sztereó helyzet (egyenlő teljesítményű pan): középen `C`, a szélén teljesen balra / jobbra. |
| `REVERB` | 0 – 127 | Mennyit küld a réteg a reverb buszra (a LEVEL és a PAN *után*). 0 = semmit. |
| `SHIMMER` | 0 – 127 | Mennyit küld a réteg a shimmer buszra: a jel egy oktávval feljebb tolva kerül a reverbbe. |

A két send-ről és a reverbről a [7. fejezet](07-effektek.md) részletesen szól. Röviden: a send-ek csak azt szabják meg, *mennyi* jel megy a közös reverbbe; hogy a visszhangot mennyire hallod, azt a REVERB szakasz `MIX` gombja adja, és a reverb típusától (vagy az `OFF` állástól) is függ.

> A gombok használata: függőleges húzás (200 pixel a teljes tartomány), `Shift` + húzás finomhangolás, görgő léptetés, **dupla kattintás** az alapértékre állít, jobb kattintás a MIDI Learn menüt nyitja (lásd [14. fejezet](14-midi-es-launchkey.md)).

### MUTE

A `MUTE` kapcsoló lenémítja a réteget. Hogy pontosan mit jelent a némítás, azt a szekvenszer sávjában lévő `MUTE: SEQ / SND` kapcsoló dönti el (lásd [10. fejezet](10-szekvencer.md)):

- **SND** (alap): a lenémított réteg teljesen néma, bárki játssza (szekvenszer, billentyűzet, MIDI), a send-jei is.
- **SEQ**: csak a szekvenszer hangjai maradnak el a lenémított rétegen; a billentyűzettel vagy MIDI-vel továbbra is játszhatsz rajta.

## Az OSC szakasz

A szerkesztő panel bal felső része az oszcillátor-szakasz. Itt találod a WAVE-választót, a hullámforma előnézetét, a STRUCTURE kapcsolót, és a HARMONIC / PITCH / DETUNE / BALANCE gombokat, mellettük a MOD vezérlőkkel. A jobb szélén a spektrum-analizátor látszik (lásd [6. fejezet](06-modulacio.md)).

### WAVE: 32 hullámforma

A synth rétegek (L1–L3) hangja egy **wavetable**: 32 előre generált hullámforma (WAVE) közül választasz, és mindegyik **128 morfolható állapotot** (keretet) tartalmaz. Az aktuális állapotot a `HARMONIC` gomb jelöli ki, ezért a WAVE a hang „családját", a HARMONIC pedig annak „színét" adja meg.

A hullámformákat a program indításkor, a háttérben állítja elő (lustán, wave-enként), ezért az első kiválasztáskor egy pillanatig a régi wave szólhat tovább. Ha új wave-re váltasz játék közben, a hangok ~20 ms alatt úsznak át az újra, kattanás nélkül.

A WAVE-választó egy `◀ név ▾ ▶` léptető: a nyilak az előző / következő wave-re lépnek, a névre kattintva az egész lista kinyílik. A lista a sorszámot is kiírja (pl. `3 SIN.S`). A wave-ek:

| # | Név | # | Név | # | Név | # | Név |
|---|---|---|---|---|---|---|---|
| 1 | `SAW.S` | 9 | `OCTV` | 17 | `HRM.1` | 25 | `FM.PF` |
| 2 | `SQR.D` | 10 | `SIN.M` | 18 | `HRM.2` | 26 | `AD.MP` |
| 3 | `SIN.S` | 11 | `SIN.F` | 19 | `CL.FM` | 27 | `BCHL` |
| 4 | `SIN.D` | 12 | `TRI.F` | 20 | `FRML` | 28 | `SQR.R` |
| 5 | `SQR.S` | 13 | `SIN.C` | 21 | `FRM.1` | 29 | `RNDM` |
| 6 | `TRI.S` | 14 | `FM.CR` | 22 | `FRM.2` | 30 | `S.RND` |
| 7 | `SQ.SN` | 15 | `FM.OD` | 23 | `27.PS` | 31 | `TRI.N` |
| 8 | `EV.OD` | 16 | `SYNC` | 24 | `FM.WF` | 32 | `WH.NS` |

Mit csinál egy-egy wave, miközben a HARMONIC-ot 0-tól 127-ig mozgatod:

| Wave | Jellemző |
|---|---|
| `SAW.S` | Hullámformált fűrész: a lágy, lekerekített fűrésztől a fényes, zümmögő formált fűrészig. |
| `SQR.D` | PWM négyszög: a kitöltési tényező 50 %-tól 3 %-ig szűkül, a hang egyre vékonyabb, orrhangúbb. |
| `SIN.S` | Hullámformált szinusz: a tiszta szinuszból egyre gazdagabb, meghajtott hang. |
| `SIN.D` | Szinusz modulált kitöltéssel: összecsípett, impulzusszerű szinusz. |
| `SQR.S` | Hullámformált négyszög: a szinusz fokozatosan négyszöggé élesedik. |
| `TRI.S` | Hullámformált háromszög: lágy háromszögből lekerekített trapéz. |
| `SQ.SN` | Szinusszal formált négyszög: az élek ringanak, és további impulzusokra hasadnak. |
| `EV.OD` | A csak páros felharmonikusokat tartalmazó spektrumból a csak páratlanokat tartalmazóba morfol. |
| `OCTV` | Oktávra zárt alaphullám-halom: egyetlen szinuszból öt rétegű négyszög / fűrész / háromszög kombinációig. |
| `SIN.M` | Morfoló felharmonikusok: a szinusz minden részhangja a saját ütemében erősödik és halkul. |
| `SIN.F` | Hullámhajtogatott szinusz: a hajtogatás 1-től 6-ig nő, egyre csengőbb, gazdagabb hang. |
| `TRI.F` | Hullámhajtogatott háromszög: lágy cikcakk-hajtások. |
| `SIN.C` | Bit-crusholt szinusz: finom kvantálástól az 1 bites négyszögig. |
| `FM.CR` | Bit-crusholt FM szinusz: rücskös, digitális hang. |
| `FM.OD` | FM szinusz, ami túlvezérlésbe morfol: a tiszta FM-től a telített, sűrű hullámig. |
| `SYNC` | Hard-sync fűrészek: egy fűrésztől három söprő szolga-fűrészig, a klasszikus „sync-sweep". |
| `HRM.1` | Fűrész + additív felharmonikus-dudor + hard-sync szinusz felharmonikus. |
| `HRM.2` | A `HRM.1` + egy FM-modulált felharmonikus hang. |
| `CL.FM` | FM egy digitálisan vágott szinuszon: a tiszta szinusztól a vágott, négyszög-szerű FM hangig. |
| `FRML` | Hullámhajtogatott, majd vágott szinusz lapított, vágott csúcsokkal. |
| `FRM.1` | FM szinusz mozgó formánscsúccsal: emberi, szájszerű hangszín. |
| `FRM.2` | Magánhangzó-formánsok (a-e-i-o-u) a HARMONIC mentén: „éneklő" wavetable. |
| `27.PS` | Szinusz plusz egy kiemelkedő felharmonikus, ami 27 felharmonikus-pozíción lép végig. |
| `FM.WF` | FM-modulált háromszög hullámhajtogatón át: gazdag, fémes-üveges hang. |
| `FM.PF` | Kétoperátoros FM (fázismoduláció), 1:1 arány, index 0-tól 8-ig. |
| `AD.MP` | Additív felharmonikus-morf (háromszög, fűrész, harang-részhangok) hullámhajtogatással. |
| `BCHL` | Nyugat-parti (Buchla-stílusú) komplex oszcillátor: FM plusz kaszkádolt hullámhajtogatás. |
| `SQR.R` | Négyszög, amelyet véletlen zaj amplitúdó-modulál: érdes, recsegős hang. |
| `RNDM` | 127 különálló véletlen hullámforma (a 0. keret szinusz): minden HARMONIC-állás más. |
| `S.RND` | Simán morfoló véletlen hullámformák: a HARMONIC mozgatásakor lágyan változó hangszín. |
| `TRI.N` | Háromszög, amelybe rózsaszín → fehér zaj-spektrum úszik be: a tiszta hangtól a susogásig. |
| `WH.NS` | Fehérzaj-spektrum keretek: a HARMONIC gyors modulálásával zajt kapsz. |

**Tipp:** ha egy wave „halottnak" tűnik, mozgasd a HARMONIC-ot, vagy rendelj hozzá egy LFO-t (`HARM` cél, lásd [6. fejezet](06-modulacio.md)). A legtöbb wave az igazi életét a morfolásban mutatja meg. A `WH.NS` például gyors HARMONIC-modulációval fehérzajt ad.

### WAVE átnevezése

A wave-ekhez saját nevet adhatsz, hogy a lista és a réteg-csík a te szóhasználatodat mutassa:

1. Jobb kattintás a WAVE-választóra (a `◀ név ▶` sávra).
2. **Rename WAVE…**, majd írd be az új nevet, és nyomj Entert (Esc: elvetés).
3. A **Reset name** menüpont (vagy a párbeszédablak *Reset name* gombja) visszaállítja az eredeti rövid nevet.

A név **4–8 karakter** lehet: nagybetű (A–Z), szám (0–9), pont és kötőjel. A kisbetűket a program automatikusan nagybetűre alakítja. A nevek a **projekttel együtt** mentődnek (lásd [13. fejezet](13-projektek.md)), nem a gépen globálisan. A zaj-réteg minta-helyei nem nevezhetők át ezzel a funkcióval.

### Az előnézet

A WAVE-választó alatt kis oszcilloszkóp-nézet mutatja az aktuális wave **adott HARMONIC-állásnál** vett hullámformáját. Ahogy a HARMONIC-ot tekered, az alak is változik. A NOISE rétegen ugyanitt a kiválasztott minta (sztereó) hullámformája látszik.

### HARMONIC

A `HARMONIC` (0 – 127) a wavetable pozíciója: a WAVE 128 állapota között morfol, vagyis a felharmonikus-tartalmat és a hangszínt állítja. Az LFO-k és a MOD is mozgathatják (`HARM` cél). Az indulási érték 32.

A kijelzés a kiválasztott rétegen a nyers 0–127 érték; a NOISE rétegen a gomb átalakul (lásd lent).

### PITCH, DETUNE, BALANCE

A három gomb jelentése **a kiválasztott struktúrától függ**; a felirat és a kijelzés is követi a struktúrát. Röviden:

| Gomb | Szokásos jelentés | Tartomány |
|---|---|---|
| `PITCH` | a 2. (vagy a Yin) oszcillátor hangmagassága a hanghoz képest | −12 … +12 félhang, 5 centes (1/20 félhang) lépésekben |
| `DETUNE` | finomhangolás / szétnyitás, kis értéknél lassú lebegés, nagyobbnál kórushatás | ±50 cent (a gomb közepe 0; négyzetes görbe, a közepe körül finom) |
| `BALANCE` | az oszcillátorok keverési aránya (egyenlő teljesítményű) | `OSC1 63` … `CNTR` … `OSC2 63` |

- A **PITCH-csel** intervallumos, akkordszerű hangzást kapsz: pl. +7 félhang egy kvintet ad az alaphang fölé.
- A **DETUNE** a lassú „lélegző" lebegéshez ideális: DRONE-nál néhány centnyi eltérés hallhatóan lüktet, különösen, ha a MOD is mozgatja.
- Az **ATMOS1** struktúrán egyetlen oszcillátor van, így a BALANCE gomb szürke (inaktív). A NOISE rétegen ugyanez a helyzet, mert ott a HARMONIC adja a zaj–minta arányt.
- Az **ATMOS2**-n a három gomb átnevezi magát: `RATIO`, `FEEDBK`, `FM AMT` (lásd [4. fejezet](04-strukturak.md)).

A gombok pontos viselkedését struktúránként a 4. fejezet táblázata írja le.

### OCTAVE

A szűrő-sor jobb oldalán a `−` és `+` gombok az **oktáv-eltolást** állítják (−3 … +3 oktáv); a kijelzés `Octave 0`, `Octave +1`, `Octave -2` stb. A DRONE1 / DRONE2 struktúra kiválasztásakor az oktáv automatikusan −2 lesz. Ezután szabadon átállíthatod.

Ha a hangolási rendszer **SLFG / CHKR / PLNT** (lásd [9. fejezet](09-hangolas.md)), az oktáv-eltolás nem hat: a gombok szürkék, mert ilyenkor a kiválasztott koncert-hangmagasság érvényes.

## A NOISE réteg

Az L4 zaj- és mintalejátszó réteg. Hangforrása a `WAVE` listában választható:

| WAVE | Név | Leírás |
|---|---|---|
| 1 | `RAIN` | Eső: sűrű, sztereó esőcseppek és zúgás, puha, folyamatos zajszőnyeg. |
| 2 | `FIRE` | Tűz: mély hörgő lángzúgás szikrázó, pattogó recsegéssel. |
| 3 | `RMBL` | Dörmögés: nagyon mély, lassan hullámzó morajlás (kb. 100–140 Hz). |
| 4 | `FRST` | Fagy: jeges, magas, levegős csillogás üveges csilingeléssel. |
| 5 | `SEA` | Tenger: négy másodpercenként érkező hullámok habzó taréjjal és mély alapzúgással. |
| 6 | `WIND` | Szél: kavargó, hullámzó fuvallatok fütyülő felhangokkal. |
| 7 | `WODS` | Erdő: levélzizegés és távoli madárcsiripelés. |
| 8 | `FLUT` | Fuvola: fuvolaszerű, leheletes hang öt részhanggal, C4-re hangolva. |
| 9 | `LN.IN` | Vonalbemenet (LINE IN): a réteg forrása a hangkártya / mikrofon bemenete. |

Az 1–8. hely 8 másodperces, zökkenőmentesen ismétlődő sztereó minta. Ezek a gyári textúrák, de bármelyik slotot felülírhatod saját felvétellel vagy importált WAV-fájllal: ennek részletei a [15. fejezetben](15-sampling-es-line-in.md) vannak (SAMPLING fül).

### NOISE ↔ SAMPLE

A NOISE rétegen a `HARMONIC` gomb felirata `NOISE↔SAMPLE`, és a generált **fehérzaj** és a **minta** keverési arányát állítja:

| Állás | Hatás |
|---|---|
| 0 | csak a fehérzaj |
| `CNTR` (63,5) | a kettő egyenlő arányban |
| 127 | csak a minta |

A kijelzés a százalékos arányt mutatja, pl. `N30/S70`. Az indulási hangolásban az L4 értéke 112 (főleg minta).

### PITCH, DETUNE, MOD a mintán

- `PITCH`: a minta lejátszási sebessége, ±12 félhang (a sebességgel és a hangszínnel együtt).
- `DETUNE`: a minta finomhangolása ±50 centtel, több hang vagy réteg együttszólásakor lassú lebegést ad.
- `MOD`: a minta hangmagasságát mozgatja (vibrato). A `MOD → PITCH` felirat mutatja ezt.
- `BALANCE`: nincs, a gomb szürke.

A MIDI 60-as hang (C4) a mintát az eredeti magasságán játssza, a többi billentyű ehhez képest transzponál. A fehérzaj nem hangmagasság-függő.

### LOOP és SHOT

A `PLAY` kapcsoló a NOISE réteg lejátszási módját adja meg:

- **LOOP**: a minta zökkenőmentesen ismétlődik, amíg a hang szól.
- **SHOT**: a minta egyszer lejátszódik az elejétől a végéig, majd megáll.

### LN.IN mint hangforrás

Ha a `WAVE` listában az `LN.IN`-t választod, az L4 réteg nem mintákat, hanem a **vonalbemenet** jelét szólaltatja meg: az a réteg szűrőjén, burkolóján (ATTACK / RELEASE), szintjén és panján megy át, mint bármelyik hang. Az LN.IN-nel a billentyűzet, a HARMONIC és a hangmagasság-moduláció hatástalan: a réteg olyan, mint egy mindig nyitott kapujú drone. Amíg a réteg átveszi a bemenetet, a program a közvetlen vonal-keverést elnémítja, hogy ne halld kétszer.

A vonalbemenet beállítása (eszköz, GAIN, MONO, send-ek, FX), valamint a felvétel és az import részletei a [15. fejezetben](15-sampling-es-line-in.md) találhatók.

## Polifónia és oszcillátor-keret

Minden synth réteg **16 hanggal**, a NOISE réteg **8 hanggal** rendelkezik. Ha több hang szólna, a program a legrégebben lecsengő (release-ben lévő), majd a legrégebbi hangot veszi el, rövid (~5 ms) kattanásmentes lehalkítással. Azonos hang újrajátszása ugyanazt a hangot használja újra.

### Klasszikus polifónia-keret (34 oszcillátor)

Az eredeti hangszerhez hűen opcionálisan bekapcsolható egy **közös, 34 oszcillátoros keret**, amelyet mind a négy réteg megoszt. Bekapcsolni az `AUDIO ▾` menüben lehet: **Classic polyphony budget (34 shared oscillators)**. Kikapcsolva (alapállapot) nincs ilyen korlát, a polifóniát csak a rétegenkénti hangszám és a processzor szabja meg.

Egy megszólaló hang költsége a struktúrától függ:

| Struktúra | Költség hangonként (oszcillátor) |
|---|---|
| DRONE1, DRONE2 | 2 |
| PAD1, PAD2 | 3 |
| ATMOS1 | 3 |
| ATMOS2 | 3 |
| FLUXY | 3 |
| NOISE réteg | 1 |

UNISON módban egy hang négy hangot használ, így a költség négyszeres.

Ha az összeg meghaladja a 34-et, a program a **legalacsonyabb prioritású rétegtől** kezd hangokat elvenni: a sorrend L4, L3, L2, L1 (az L1 a legfontosabb). A rétegen belül előbb a lecsengő, aztán a legrégebbi hangot veszi el; a legutóbb megszólaltatott hangot sosem. UNISON módban egy egész négyes csoport tűnik el egyszerre.

A használt oszcillátorok számát az ablak alján, az állapotsorban látod a `Voices` (megszólaló hangok) szám mellett, `OSC 27/34` formában. Ez a kiírás csak bekapcsolt klasszikus keretnél jelenik meg.

**Tipp:** hosszú release-ű DRONE-hangokból gyorsan elfogy a keret. Ha a klasszikus keret mellett eltűnnek a hangok, használj rövidebb release-t, vagy kevesebb szólamot.

## Gombok és MIDI-latch (pickup)

A MIDI-vezérlő (pl. Launchkey) gombjai alapból **ugranak**: a paraméter azonnal a fizikai gomb állására ugrik (Jump mód). Ez zavaró lehet, ha a gomb fizikai állása más, mint a tárolt érték, mert hirtelen hangerő- vagy hangszín-ugrás keletkezik.

A **LATCH** (pickup) mód ezt akadályozza meg. A MIDI panelen kapcsolható be (lásd [14. fejezet](14-midi-es-launchkey.md)). Bekapcsolva:

- a MIDI-gomb **nem** változtatja a paramétert, amíg a fizikai állása el nem éri a tárolt értéket (±1 tűréssel), vagy át nem lépi azt;
- ez a „megfogás" rétegváltáskor és minta (palette) betöltésekor újra szükséges, mert ilyenkor más a tárolt érték;
- a várakozó gombon **szaggatott ív és nyíl** mutatja, merre kell tekerni a fizikai gombot.

A kijelölt réteg csíkjának gombjai (LEVEL, PAN, REVERB, SHIMMER) a **kiválasztott** réteghez tartoznak MIDI-ről: a MIDI-vezérlő mindig azt a réteget vezérli, amelyik éppen ki van jelölve.

---

[← Előző](02-felulet.md) · [Tartalom](README.md) · [Következő →](04-strukturak.md)

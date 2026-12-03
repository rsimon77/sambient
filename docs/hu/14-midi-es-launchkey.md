# 14. MIDI és Launchkey

A Sambient bármilyen MIDI-eszközzel játszható és vezérelhető: billentyűzettel, kontrollerrel, dobgéppel, DAW-val. Ebben a fejezetben a **MIDI** fül (fiók) minden beállítását végigvesszük: a portokat, a csatornákat, a program change-et, az órát (clock), az Active Sensinget, a knobok vezérlését (MIDI learn, latch) és a Novation Launchkey MK3 49 mai állapotát.

> A **MIDI** fül a képernyő alján lévő fiók fülsorában található (STEPS, PIANO ROLL, PATTERNS, SONG, TUNING, **MIDI**, SAMPLING, KEYBOARD). Minden kezelőelem fölé víve az egeret magyar tooltip jelenik meg. A beállítások mentődnek, és a következő indításkor visszajönnek.

## 1. Állapotsor és portok

A fül tetején egy állapotsor és a **RESCAN** gomb áll.

| Állapotszöveg | Jelentése |
|---|---|
| `Launchkey: searching…` | A program még keresi a Launchkey portjait (indulás után röviddel). |
| `Launchkey MK3 49: connected` | A Launchkey megvan, minden portja (MIDI be/ki, DAW be/ki) látszik. A modellszám (25 / 37 / 49 / 61 / 88) a port nevéből jön. |
| `Launchkey MK3 49: connected (partial: some ports missing)` | Csak néhány port látszik (például csak a MIDI-port, a DAW-port nem). |
| `Launchkey: not connected` | Nincs Launchkey. Kihúzáskor a program minden megnyomott hangot elenged, és a pitch bendet, a sustainet alaphelyzetbe állítja. |
| `MIDI error: …` | A MIDI-alrendszer nem indult el; a hibaüzenet a részleteket mondja. |

A **RESCAN** újra felsorolja a rendszer MIDI-portjait, és megnyitja a kijelölteket. Általában nem kell: a program kétmásodpercenként magától ellenőrzi a portokat, és a csatlakoztatást, kihúzást magától észreveszi.

### INPUTS és OUTPUTS

Két jelölőnégyzetes lista mutatja a rendszer MIDI-bemeneteit (**INPUTS**) és kimeneteit (**OUTPUTS**). Minden portnál megjelenik az állapota: `open` (megnyitva), `not connected` (kijelölt, de épp nincs bedugva).

* **Bemenetek:** több bemenet is kijelölhető egyszerre. A kijelölt bemenetekről érkező hang, CC, pitch bend, program change és óra hat a programra.
* **Alapértelmezés:** amíg a bemeneti listához nem nyúlsz, a program magától megnyitja a Launchkey MIDI- és DAW-bemenetét (ha van ilyen). Az első kézi módosítás után a **te listád** érvényes, és a Launchkey nem nyílik meg magától.
* **Kihúzott, de kijelölt port** szürkén, `not connected` jelzéssel marad a listán, és visszadugáskor újra megnyílik.
* **Kimenetek:** alapból egy sincs kijelölve. Amit a program küld (hangok, CC, program change, óra, Active Sensing), csak a kijelölt kimenetekre megy ki.

Tipp: ha a Launchkey mellé másik eszközt (például egy külső szekvenszert) is használsz, jelöld ki mindkettőt a bemenetek között, a Launchkey portjait is.

### Mely port mit küld be?

A Launchkey két USB-MIDI portot ad: a **MIDI** és a **DAW** portot. A program a port nevéből ismeri fel, melyik melyik (a `DAW` szó, illetve a Windows-os `MIDIIN2` név a DAW-port). Amit a program belőlük használ:

| Üzenet | MIDI-port (billentyűk) | DAW-port |
|---|---|---|
| Hang (note on / off) | játszik | **figyelmen kívül marad** |
| Pitch bend | igen | nem |
| Mod kerék (CC 1) és sustain pedál (CC 64) | igen | nem |
| Egyéb CC (knobok, gombok) | igen, a CC-térkép szerint | igen, a CC-térkép szerint |
| Program change, óra | igen | igen |

## 2. Csatornák

A MIDI-csatornák (1–16) kezelése két részre oszlik: vételi és küldési csatornák.

### Vételi csatornák (RECEIVE CHANNELS)

| Elem | Értékek | Mit csinál |
|---|---|---|
| **L1 – L4** | OFF, 1 – 16 | Melyik csatornán érkező hangok szólaltatják meg az adott réteget. OFF = a réteget csatorna nem éri el. Több réteg is használhatja ugyanazt a csatornát: ilyenkor mind megszólal. |
| **AUTO** | OFF, 1 – 16, ANY (alap: ANY) | Az ezen a csatornán érkező hangok a **kiválasztott** réteget szólaltatják meg. ANY = minden csatorna, amelyet nem foglal le egy réteg (L1 – L4). OFF = a le nem foglalt csatornák hangjait a program eldobja. |
| **PT.CH** | OFF, 1 – 16, ANY (alap: ANY) | A pattern-szintű üzenetek (a program change = palette-váltás) vételi csatornája. OFF = nem fogad ilyet. |

Alapesetben minden L csatorna OFF, az AUTO pedig ANY, vagyis **minden bejövő hang a kiválasztott rétegen szól** (rétegválasztás: `1`–`4` billentyű vagy a rétegcsík). Ha például L1 = 1, L2 = 2, L3 = 3, L4 = 4 értéket állítasz be, akkor a Launchkey 1–4. csatornája külön-külön játssza a rétegeket, a többi csatorna a kiválasztott réteget.

Tipp: ha egy külső szekvenszerrel egyszerre akarod szólaltatni mind a négy réteget, állíts be minden rétegnek saját csatornát a külső gépen is, és az AUTO-t kapcsold OFF-ra, hogy a nem használt csatornák ne szóljanak bele.

### Küldési csatornák (TRANSMIT CHANNELS)

| Elem | Értékek | Mit csinál |
|---|---|---|
| **O.CH L1 – L4** | AUTO, 1 – 16 | Ezen a csatornán megy ki a réteg hangja a kimeneti portokra (a képernyő-billentyűzet, a számítógép billentyűzete és a szekvenszer hangjai egyaránt). AUTO: a réteg vételi csatornája (ha van), különben az AUTO csatorna (ha 1–16), különben a réteg száma (1–4). |
| **PC.CH** | AUTO, 1 – 16 | A program change vételi és küldési csatornája. AUTO = a PT.CH csatornát követi; küldéskor, ha a PT.CH OFF vagy ANY, az 1. csatornán megy ki. |

## 3. Üzenetek (MESSAGES)

Hat kapcsoló. Mind azonnal hat, nem kell újraindítani.

| Kapcsoló | Funkció |
|---|---|
| **RX.PC** | Program change **fogadása**: a bejövő program change palette-et vált. A program száma = bank × 16 + hely (0–127 = A1 … H16; a bankok 1–8-nak felelnek meg). A PT.CH / PC.CH csatorna szűri. Lejátszás közben a váltás a szokásos módon a pattern-ciklus végén lép be. |
| **TX.PC** | Program change **küldése**: palette-váltáskor (palette-gomb, lánc, sor) program change megy a kimenetekre a PC.CH csatornán. A fogadott program change-et a program nem küldi vissza (nincs visszhang). |
| **TX.CC** | A képernyőn mozgatott knob a hozzárendelt CC-t elküldi a kimenetekre (ugyanaz a CC-térkép, mint a MIDI learn-nél). A MIDI-ből vezérelt mozgás **nem** megy vissza. Csatorna: a hozzárendelés saját csatornája; ha nincs, rétegparamétereknél a kiválasztott réteg O.CH csatornája, globális paramétereknél a PT.CH (ha 1–16), különben az 1. csatorna. |
| **THRU** | A (nem DAW) bemeneteken érkező hang, CC, pitch bend, aftertouch és program change változtatás nélkül továbbmegy a kimeneti portokra is. |
| **TX.AS** | Active Sensing **küldése**: 0,3 másodpercenként `FE` üzenet megy a kimenetekre, hogy a fogadó eszköz észlelje a kapcsolat megszakadását. |
| **RX.AS** | Active Sensing **figyelése**: ha az Active Sensinget küldő bemenet elnémul (0,4 másodpercig nem jön semmi), a program minden megnyomott hangot elenged, így kihúzott kábelnél sem ragad be hang. Csak akkor lép működésbe, ha már érkezett legalább egy `FE` üzenet. |

Figyelj a visszacsatolásra: ha ugyanazt az eszközt kijelölöd bemenetnek és kimenetnek is, és bekapcsolod a THRU-t, a hangok körbe-körbe mehetnek.

## 4. Óra (CLOCK)

A Sambient mind mesterként, mind követőként tud MIDI-órához (24 ppqn) igazodni.

| Elem | Funkció |
|---|---|
| **INT / MIDI** | **INT**: a program saját tempója vezet. **MIDI**: a külső MIDI-órát követi (óra-impulzusok, Start, Stop, Continue és Song Position), a tempót a beérkező órából becsli. Ilyenkor a **BPM nem állítható kézzel**. |
| Óra bemeneti port (legördülő) | Melyik megnyitott bemenet hordozza a külső órát. **AUTO** = az első megnyitott bemenet (a DAW-portokat a program hátrébb sorolja, mert azok ritkán hordoznak órát). Csak MIDI óra-forrásnál használható. |
| **TX.CK** | A program **mesterként** 24 ppqn órát, valamint Start / Stop üzenetet küld a kimenetekre, így külső gépek (dobgép, szekvenszer) követik a tempót. |
| Külső tempó | A külső órából becsült BPM. „Waiting for clock" = még nem érkezett elég óra-impulzus. |

Tipikus beállítások:

* **A Sambient a mester:** `INT` + `TX.CK`, a külső gépet állítsd órakövetésre, és a Sambient kimenetét jelöld ki a kimenetek között.
* **A Sambient követ:** `MIDI` + a bemenet kijelölése az **INPUTS** listában + a megfelelő óra-port a legördülőben. A külső gép Start üzenetére a Sambient is elindul.

## 5. Gombok vezérlése: latch, pitch bend, MIDI learn

### LATCH (pickup)

A **LATCH** kapcsoló (a „CONTROLLER KNOBS" csoportban) azt állítja, mit tegyen egy MIDI-gomb, amikor a fizikai állása nem egyezik a paraméter értékével:

* **Bekapcsolva (LATCH):** a paraméter nem ugrik. Addig nem változik, amíg a fizikai gomb el nem éri a tárolt értéket (±1 tűréssel), vagy át nem lépi azt. Rétegváltáskor és palette-betöltéskor újra „meg kell fogni" a gombot. A várakozó knobon szaggatott ív és nyíl mutatja, merre kell tekerni.
* **Kikapcsolva (Jump):** a paraméter azonnal a gomb állására ugrik. Gyors, de hangos ugrás lehet.

A beállítás az alkalmazásé (nem a projekté), és mentődik. Érvényes a SAMPLING fül LINE IN knobjaira is.

### PITCH BEND

A pitch bend kerék teljes kitérése félhangban: **0 = ki**, 2 = alap, legfeljebb 24 (két oktáv). Minden rétegre érvényes. Csak a nem DAW (billentyű) portról érkező pitch bend számít.

### Mod kerék és sustain

* **Mod kerék (CC 1):** a synth rétegek HARMONIC értékét emeli (a kerék teljes kitérésénél legfeljebb +48-cal). A NOISE rétegre nincs hatása.
* **Sustain pedál (CC 64):** 64 vagy afölötti érték = lenyomva. A lenyomott hangok a pedál elengedéséig szólnak.

Ennek a két CC-nek **fix szerepe** van: a MIDI learn nem köti hozzá másik paraméterhez, és a CC-térképben sem szabad rájuk számítani.

### MIDI learn

Bármelyik knobot hozzárendelheted egy kontroller gombjához:

1. Jobb klikk a knobon, majd válaszd a **MIDI Learn** menüpontot. A knob kijelzése `learn…` lesz, a MIDI fül alján pedig a `MIDI learn: move a knob on your controller to bind …` üzenet.
2. Mozgasd meg a kontroller gombját. A kijelzőn `Bound CC <szám> (<port>) to <paraméter>` jelenik meg, és a hozzárendelés rögtön elmentődik.
3. Törlés: jobb klikk a knobon, **Clear MIDI mapping**.

Tudnivalók:

* A hozzárendelés a **portra** (Keys / Daw) szól, a csatorna tetszőleges lehet. Egy paraméterhez egy CC tartozik: új hozzárendelés felülírja a régit; ugyanazt a CC-t egy másik paraméterre téve az előző kötés megszűnik.
* A rétegparaméterek (HARMONIC, CUTOFF, RESO, ATTACK, RELEASE, LEVEL, PAN, VELOCITY, a reverb- és shimmer-küldés, PITCH, DETUNE, BALANCE, MOD, LFO-k, GLIDE, UNISON DETUNE) a **kiválasztott** réteget vezérlik. A globális paraméterek (MASTER VOL, REVERB MIX, FX SPEED / AMOUNT, pattern szint, master tune, TUNE ALL) rétegfüggetlenek.
* A **transzport gombok** (PLAY, STOP, REC, PRM REC) szintén tanulhatók: jobb klikk a gombon, **MIDI Learn**. Pillanatnyi (momentary) működésűek: a 64 vagy annál nagyobb CC-érték egy gombnyomás. A jobb klikk menü az aktuális hozzárendelést is kiírja (`Mapping: …`).
* A fül alján a **LAST:** sor az utoljára beérkezett MIDI-üzenetet mutatja (például `Note on 60 vel 100 (ch 1 -> L1)` vagy `CC 21 = 64 (Keys, ch 1)`). Hibakereséshez: látszik, hogy a kontroller üzenete eljut-e a programhoz.

### A CC-térkép fájlja: midimap.json

A hozzárendelések a `midimap.json` fájlban élnek (az alkalmazás adatmappájában, lásd a [17. fejezetet](17-billentyuparancsok-es-beallitasok.md)). Első indításkor a program ideiglenes alapértelmezéseket hoz létre: **CC 21–28 → HARMONIC, CUTOFF, RESO, ATTACK, RELEASE, LEVEL, PAN, VELOCITY**, bármelyik csatornán. Ezek a számok a Launchkey alap (nem DAW) módjára még nincsenek megerősítve, ezért ha a knobok nem a várt paramétert mozgatják, használd a MIDI learn-t. Sérült vagy hibás fájl esetén a program az alapértelmezéseket használja, és a hibás fájlhoz csak a következő mentéskor nyúl.

## 6. Novation Launchkey MK3 49

A Sambient elsődleges kontrollere a Launchkey MK3 (25 / 37 / 49 / 61 / 88). A program csak az **MK3** típust ismeri fel (a Launchkey Mini, MK2 és MK4 nem számít Launchkey MK3-nak, de ugyanúgy használható sima MIDI-eszközként a portlistából).

### Ami ma működik

* **Automatikus felismerés és hot-plug:** a program név alapján megtalálja a Launchkey MIDI- és DAW-portjait, és ki-/bedugáskor magától újracsatlakozik.
* **Billentyűk:** a Launchkey a kiválasztott réteget játssza (vagy a csatornabeállítások szerint a többit is), sebességérzékelővel.
* **Pitch bend, mod kerék, sustain pedál** a fent leírtak szerint.
* **Knobok és gombok:** CC-ként érkeznek, a CC-térkép szerint vezérlik a paramétereket; a MIDI learn és a LATCH használható rajtuk.
* **Transzport gombok:** MIDI learn-nel hozzárendelhetők a PLAY, STOP, REC, PRM REC gombokhoz (alapból nincs hozzárendelés).

### Ami még nincs kész: DAW-mód

A tervezett teljes integráció, amelyben a Launchkey DAW-módba lép, és a 16 pad lépésgombként működik (LED-visszajelzéssel és futófénnyel), a kódban **még nincs megvalósítva**: a program jelenleg nem küld DAW-mód belépő üzenetet, és a padok LED-jeit sem vezérli. A protokollleírás a fejlesztői dokumentációban található (`docs/launchkey-mk3-daw-protocol.md`). Addig a Launchkey „sima" MIDI-billentyűzetként és kontrollerként használható.

## 7. Gyakori beállítások receptként

| Cél | Beállítás |
|---|---|
| Csak játszani a Launchkey-vel | Semmit nem kell állítani: csatlakoztasd, és játssz. |
| Két külső billentyűzet, külön réteg | Mindkettő bemenetét jelöld ki az INPUTS listában; az egyik csatornája L1, a másiké L2. |
| A Sambient kiküldi a hangjait egy külső szintire | Jelöld ki a szintit az OUTPUTS-ban; az O.CH csatornákkal döntsd el, melyik réteg melyik csatornán szól. |
| Palette-váltás a DAW-ból | RX.PC be, PT.CH vagy PC.CH a DAW csatornájára; a program száma = bank × 16 + hely. |
| Közös tempó a DAW-val | A DAW a mester: óra-forrás **MIDI**, a DAW bemenete az INPUTS-ban, a megfelelő óra-port. |
| Knobok ugrálás nélkül | LATCH be. |

---

[← Előző](13-projektek.md) · [Tartalom](README.md) · [Következő →](15-sampling-es-line-in.md)

# 12. Patternek, palette-ek és a SONG

A Sambient egy hangzás-egységet **pattern palette**-nek (röviden palette) hív. Egy palette tartalmazza mind a négy réteg hangját (az összes réteg-paramétert), a négy sequencer-sávot (lépések, P-lockok), és a pattern-szintű beállításokat: tempó (BPM), reverb típusa és mix, master FX típusa / sebessége / mennyisége, FX ROUTING, pattern szint (PTN LVL), hangolás (temperamentum), TRANSPOSE és RND SEQ. A palette neve 4–8 karakter.

Egy projektben **128 palette** van, **8 bankban 16 slotonként** (a bankok neve B1–B8, a slotok azonosítója pl. `B5-03`). Az 1–4. bank a gyári palette-eket tartalmazza (64 darab), az 5–8. bank üres `INIT` palette-ekkel indul. A palette-ek a projekt részei: a mentés a projektbe történik, lemezre csak a projekt mentésekor kerülnek (lásd a [13. fejezetet](13-projektek.md)).

## A PATTERNS fül

A fiók **PATTERNS** füle a palette-böngésző.

### Bankok és slotok

- Felül a **B1 … B8** bankgombok: kattintásra a böngésző az adott bank 16 slotját mutatja. Ez még nem tölt be semmit.
- Mellettük a betöltött palette azonosítója és neve.
- Alatta a 16 slot 2 × 8-as rácsban. Egy slot a számát, a nevét és (ha szerepel a SONG-láncban) a lánc-pozíciót mutatja narancs számmal. Az éppen betöltött slot ki van emelve, a sorba állított (queued) slot jelölt. A **sötétebb** slot saját (módosított) tartalmat hordoz: a gyári alapértéktől eltér.

### Betöltés

- **Kattintás egy slotra**: kiválasztja a palette-et. Leállított lejátszásnál azonnal betöltődik. **Lejátszás közben sorba áll**, és a pattern-ciklus végén vált be (a LCD-n és a slot jelölésén villogva látszik, mi következik). Így a váltás zenei pontosságú.
- **Jobb kattintás egy slotra** (menü):

| Menüpont | Hatás |
|---|---|
| Load now | azonnali betöltés, a lejátszást újraindítja |
| Save here | az éppen szerkesztett palette elmentése ebbe a slotba (az lesz az aktuális) |
| Init slot (overwrite with empty palette) | a slotot üres `INIT` palette-re írja |
| Rename… | átnevezés: írd be a nevet (legfeljebb 8 karakter), Enter = rendben, Esc = mégse |
| Revert to factory | visszaállítja a gyári palette-et; csak az 1–4. bankban és csak módosított slotnál elérhető |

Ha a palette-et átnevezed, miközben az az aktuális, a név a szerkesztett palette-hez kerül, és a **SAVE** menti el véglegesen.

### SAVE és RELOAD

- **SAVE**: az aktuális (szerkesztett) palette elmentése a saját slotjába. Ha a palette nem tartozik slothoz (pl. `INIT`), a jobb gombos „Save here" kell.
- **RELOAD**: eldobja a szerkesztéseidet, és újratölti a palette-et a slotjából.

A palette szerkesztése (gombok, lépések, BPM stb.) a **memóriában** történik. Másik palette kiválasztása a szerkesztéseket eldobja, ha nem mentetted el a slotba (SAVE), ahogy a hardveren is. Ugyanakkor a **projekt mentése** (Cmd+S) és a PLAY SONG előtt a program az aktuális palette-et automatikusan beírja a slotjába („mindent mentünk"), így a futó állapot nem vész el (lásd a [13. fejezetet](13-projektek.md)).

### BARS: a pattern hossza ütemben

A **BARS** mező a palette hosszát adja 4/4 ütemekben (1–512). A SONG-lánc és a sorba állított váltás a következő palette-et ennek az ütemszámnak a végén lépteti be. **AUTO (0)**: a leghosszabb sáv ciklusa dönt (a sáv hossza × lépéshossza). A beállítás a palette-tel együtt mentődik.

Tipp: poliritmikus mintáknál, ahol a sávok ciklusa hosszú és kiszámíthatatlanul csúszik egymáshoz, a BARS kiszámítható váltási pontot ad.

## Tempó: pattern BPM és globális BPM

A BPM a palette része: minden palette tárolja a saját tempóját. A **BPM** mező alatt a **PTN / GLBL** kapcsoló dönti el, mi történik palette-váltáskor:

| Mód | Viselkedés |
|---|---|
| **PTN** (alapérték) | a betöltött palette átveszi a saját tempóját, a BPM a palette értékére áll |
| **GLBL** | a jelenlegi BPM megmarad palette-váltáskor is, a palette tárolt tempóját a program nem tölti be |

A mód a projekttel mentődik. Ha a MIDI fülön külső óra az óra-forrás, a külső óra határozza meg a tempót, és a palette tempója nem érvényesül (lásd a [14. fejezetet](14-midi-es-launchkey.md)).

## Pattern szint (PTN LVL)

A **PTN LVL** gomb (az FX-sor **PATTERN** szekciójában) a palette szintjét állítja dB-ben, a rétegek keverése után. Ez a palette része, ezért palette-enként más lehet, és így a palette-ek hangereje összehangolható anélkül, hogy a rétegeket kellene újrakeverned. A **FX ROUTING** (PRE / POST) kapcsoló azt dönti el, hogy a PTN LVL az effekt előtt vagy után áll (a jelút csíkon a két blokk helyet cserél; részletek a [7. fejezetben](07-effektek.md)). A master VOL ezzel szemben nem palette-hez tartozó rendszerszintű hangerő.

## A SONG fül

A **SONG** egy lánc (chain), amelybe palette-eket fűzöl sorba, és a program ezeket játssza le egymás után. A lánc a projekt része.

### A lánc építése

1. Kapcsold be a **CHAIN EDIT** gombot.
2. A PATTERNS fülön kattints a palette-slotokra: ilyenkor a kattintás nem betölti, hanem **hozzáfűzi** a palette-et a lánchoz. A SONG fülön a lánc elemei sorszámmal és azonosítóval jelennek meg (pl. `1. B1-03 GLASSARP`).
3. Kapcsold ki a CHAIN EDIT-et.

Egy lánc-elemen négy gomb van:

| Gomb | Hatás |
|---|---|
| a név | kijelöli a bejegyzést: a PLAY SONG innen indul (újabb kattintás megszünteti a kijelölést, és az első bejegyzéstől indul) |
| ◀ | egy hellyel előrébb |
| ▶ | egy hellyel hátrébb |
| ✕ | eltávolítás |

A **CLEAR** a teljes láncot törli. Ugyanaz a palette többször is szerepelhet.

### Lejátszási beállítások

| Beállítás | Jelentés |
|---|---|
| **LOOP** | az utolsó palette után a dal elölről kezdődik |
| **REPEATS** | hány pattern-ciklust játszik le minden palette, mielőtt a lánc továbblép: 1–99 (RELAXATION módban 2–10) |
| **RELAXATION** | az ismétlések után a hang kiúszik (fade out), majd a következő palette beúszik (fade in) |
| **FADE** | a RELAXATION átúszás hossza másodpercben: 5, 10, 15, 20, 25 vagy 30 (csak RELAXATION bekapcsolva látszik) |
| **R.RST** | reverb reset: minden palette-váltáskor kiüríti a reverb farkát. Kikapcsolva a reverb tovább cseng, és a lecsengés átúszik az új palette alá |

A lánc és a beállításai a projekttel mentődnek.

### Lejátszás

A **▶ PLAY SONG** gomb (a transzportban és a SONG fülön is) az első bejegyzéstől (vagy a kijelölt bejegyzéstől) játssza a láncot; játszás közben **■ STOP SONG** a felirata, és megnyomva leállítja a dalt. A transzport mellett a dal-pozíció látszik: `3/8 · DEEPDRFT · cycle 2/4`, RELAXATION közben a fade állapotával (`fading out 62%`). A SONG fül alján zöld állapotsor mutatja ugyanezt (`No song`, `Song ready: n palettes`, `Song finished · ...`).

Fontos különbség: a sima **PLAY** mindig csak az aktuális patternt játssza (ha dal futott, azt le is állítja), a **PLAY SONG** a láncot. Üres lánc esetén a program jelzi: `Song is empty: turn CHAIN EDIT on and click slots`.

A dal indításakor a program az aktuális palette élő szerkesztéseit előbb beírja a slotjába, így azt játssza, amit éppen hallasz.

### Hogyan lép tovább a lánc?

- A palette addig ismétlődik, amíg le nem telt a **REPEATS** számú pattern-ciklus.
- Relaxation nélkül a következő palette a ciklus határán azonnal beáll (a hangok az új palette beállításaival folytatódnak).
- **RELAXATION** módban az utolsó ciklus után a kimenet a megadott FADE idő alatt elhalkul, a hangok elhallgatnak, betöltődik a következő palette, és ugyanennyi idő alatt feljön. Ez lassú, ambient átmenetekhez való.
- A lánc végén **LOOP** nélkül a dal leáll (RELAXATION esetén a kimenet még egy rövid, kétmásodperces lágy visszatérést kap), LOOP esetén újra az első bejegyzés jön.
- Ha lejátszás közben kézzel választasz palette-et, az a ciklus végén lép be, és a lánc innen folytatja a számlálást.

Tipp: ambient dalhoz használd a RELAXATION módot hosszú REPEATS értékekkel (4–10) és 15–30 másodperces FADE-del; a reverb reset (R.RST) kikapcsolva marad, hogy a csengés összeolvadjon.

Tipp: ha egy palette-et máshol is szeretnél használni a lánc elején, tedd be kétszer: a lánc nem tilt ismétlést.

---

[← Előző](11-piano-roll.md) · [Tartalom](README.md) · [Következő →](13-projektek.md)

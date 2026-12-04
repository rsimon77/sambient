# 13. Projektek

A **projekt** minden, amit a Sambientben összeállítasz, egyetlen fájlban: mind a 128 palette, a SONG-lánc, a saját minták és a projekt-beállítások. A fájl kiterjesztése `.sambient`, és ember által olvasható, behúzott (indented) JSON dokumentum, ezért biztonsággal másolhatod, archiválhatod vagy verziókezelheted.

## Mi van egy projektben?

| Tartalom | Megjegyzés |
|---|---|
| **128 palette** (8 bank × 16 slot) | rétegek hangja, sequencer-sávok, effektek, tempó (lásd a [12. fejezetet](12-patternek-es-song.md)). A gyári alapértékkel megegyező slotok is bekerülnek a fájlba |
| **SONG-lánc** | a palette-ek sorrendje, LOOP, REPEATS, RELAXATION, FADE |
| **Saját FLUXY-források** | a FLUXY struktúra U1–U8 helyeire betöltött WAV-ok (monó, 32 kHz, legfeljebb 8 s, 16 bites) az alaphanggal együtt; csak a betöltött helyek szerepelnek a fájlban (lásd a [22. fejezetet](22-fluxy.md)) |
| **Saját minták** | a NOISE-réteg 1–8. slotjába vett felvételek és importált WAV-ok (lásd a [15. fejezetet](15-sampling-es-line-in.md)); csak a felülírt slotok kerülnek a fájlba, a többi a gyári textúrát használja |
| **WAVE-nevek** | a saját, átnevezett WAVE-nevek (4–8 karakter) |
| **Projekt-beállítások** | BPM-mód (PTN / GLBL), R.RST, MUTE: SEQ / SND, metronóm hangereje, előszámlálás, MASTER TUNE |
| **A projekt neve** | legfeljebb 64 karakter |

Nem része a projektnek, hanem a gép közös beállítása: a felület-beállítások, a MIDI-beállítások és a MIDI-térkép, az audio-puffer, a LINE IN beállításai és a saját layer presetek (`~/Library/Application Support/Sambient/`, lásd az [1. fejezetet](01-telepites.md)).

Tipp: mivel a saját minták a projektfájlba kerülnek, a projekt önálló. Egy 8 másodperces sztereó minta slotonként kb. 1,4 MB, így egy mind a nyolc slotban saját mintát tartalmazó projekt akár ~11 MB is lehet.

## A Default projekt

Első indításkor a program létrehozza a `~/Documents/Sambient/Default.sambient` fájlt (gyári palette-ekkel az 1–4. bankban, üres `INIT`-ekkel az 5–8. bankban). A későbbi indításoknál az utoljára használt projektet nyitja meg; ha az eltűnt, a Default projektet. A mappa a `SAMBIENT_PROJECTS_DIR` környezeti változóval írható felül (lásd az [1. fejezetet](01-telepites.md)).

## A projekt menü

A fejléc **FILE ▾** gombja és a macOS menüsor **File** menüje ugyanazokat a parancsokat tartalmazza:

| Parancs | Billentyű | Funkció |
|---|---|---|
| **New** | `Cmd+N` | új, üres projekt (gyári palette-ek az 1–4., INIT az 5–8. bankban), `Untitled` néven |
| **Open…** | `Cmd+O` | `.sambient` fájl megnyitása a fájlválasztóval |
| **Recent** / **Open Recent** | | a 10 legutóbb megnyitott projekt, egy kattintás a megnyitás. A már nem létező fájlokat a program kihagyja |
| **Save** | `Cmd+S` | mentés a jelenlegi fájlba; ha a projekt még sosem volt mentve, Save As-ként viselkedik |
| **Save As…** | `Cmd+Shift+S` | mentés új néven / helyre; az lesz az aktuális projekt |
| **Revert to Saved** | | eldobja az összes nem mentett változást, és újratölti a mentett fájlt (megerősítést kér). Mentetlen projektnél nem elérhető |
| **Import Ambient Ø preset…** | | hangszer-formátumú export importálása (lásd a [16. fejezetet](16-hardver-import.md)) |
| **Import Preset Pack…** | | natív `.sambientpack` preset-csomag importálása (lásd a [21. fejezetet](21-preset-csomagok.md)) |

A mentési ablak a `.sambient` kiterjesztést adja. Ha a projekt neve még `Untitled`, vagy a korábbi fájl nevével egyezett, mentéskor a projekt a fájl nevét veszi fel. A projekt neve a fejléc **PROJECT** mezőjében is átírható (Enter vagy a fókusz elvesztése).

A mentés biztonságos: a program előbb egy ideiglenes fájlba ír, a korábbi változatot `.bak` kiterjesztéssel megtartja, és csak azután cseréli le a fájlt.

## Módosítás-jelző (dirty)

Ha a projektnek vannak nem mentett változásai, a fejléc projektnév melletti narancs **●** pont, és az ablak címsora (`Sambient — Név •`) jelzi. Mentés után eltűnik.

Módosításnak számít:

- palette mentése slotba (SAVE, Save here), slot init / revert / átnevezés,
- a SONG-lánc szerkesztése,
- a projekt-beállítások (BPM-mód, R.RST, MUTE: SEQ, metronóm, előszámlálás, MASTER TUNE) és a projekt nevének változása,
- minta felvétele / importálása, WAVE átnevezése,
- bármilyen piano roll szerkesztés,
- az **aktuális palette élő szerkesztései** (gombok, lépések, BPM ...), akkor is, ha nem SAVE-eltad slotba. A program félmásodpercenként összeveti a palette tartalmát a betöltéskori állapottal.

**Mentéskor (Cmd+S, Save As) és a PLAY SONG előtt** a program az aktuális palette élő állapotát előbb beírja a slotjába, tehát „mindent ment". Ez alól kivétel egy olyan `INIT` palette, amely nem tartozik slothoz: ennek nincs hová kerülnie.

Fontos: ha másik palette-et választasz, az előző palette nem mentett szerkesztései elvesznek (használd előtte a SAVE-et). A kivétel a projekt mentése, ami az aktuálisat menti.

### Nem mentett változások és kilépés

A **New**, **Open**, **Open Recent** és az ablak bezárása előtt, ha vannak nem mentett változások, megjelenik a kérdés: *Save changes to "Név" before …?* három gombbal:

- **Save**: mentés, majd a művelet folytatódik (ha a mentés nem sikerül vagy megszakítod, a művelet is leáll),
- **Don't Save**: a változások elvesznek,
- **Cancel**: semmi sem történik.

## Automatikus mentés és összeomlás utáni helyreállítás

Amíg a projekt módosított, a program kb. **két percenként** háttérben elment egy automatikus mentést (autosave) az alkalmazás-adatmappába: `autosave.sambient` és `autosave.json`. Ez nem írja felül a saját projektfájlodat. Szabályos mentés, megnyitás, új projekt, visszaállítás vagy tiszta kilépés után az autosave törlődik.

Ha a program nem szabályosan zárult le (összeomlás, kényszerített kilépés), a következő indításkor megjelenik a *Restore unsaved changes?* kérdés: *Sambient found an automatic backup of "Név" from …, newer than the saved file.* A **Restore** visszatölti az autosave-et mint aktuális projektet (módosítottként, az eredeti fájlhoz kötve, vagyis a Save arra ír), a **Discard** eldobja.

Az autosave akkor ajánlott fel, ha a projekt sosem volt mentve, a projektfájl eltűnt, vagy az autosave újabb a fájlnál.

Tipp: a helyreállítás után nézd át a projektet, és mentsd el (Cmd+S), hogy a biztonsági mentés ne maradjon függőben.

## Projekt megnyitása és hibakezelés

- Ha a fájl nem olvasható, vagy nem Sambient projekt, a program hibaüzenetet mutat (*Cannot open project*), és az aktuális projekt nyitva marad. A hibás fájl kikerül a Recent listából.
- A betöltés toleráns: ismeretlen mezőket figyelmen kívül hagy, a hiányzókat alapértékkel pótolja, az értékeket a megengedett tartományba szorítja, az olvashatatlan palette-et `INIT`-re cseréli figyelmeztetéssel.
- Új projekt megnyitásakor (New, Open, Revert, Restore) a lejátszás leáll, a dal-lánc és a projekt-beállítások betöltődnek, és az utoljára használt bank / slot palette-e töltődik be.

## A régi (pre-projekt) palette-fájlok migrációja

Ha az alkalmazás-adatmappa `patterns` almappájában régi, slotonkénti palette-fájlok (`B5-03.json` formátum) vannak, és még nincs Default projekt, az első indításkor a program ezeket beolvassa a Default projektbe a gyári palette-ek fölé. A régi mappát csak olvassa, nem módosítja. A PATTERNS fül állapotsorában megjelenik: `Migrated n saved palette(s) into Default.sambient`.

---

[← Előző](12-patternek-es-song.md) · [Tartalom](README.md) · [Következő →](14-midi-es-launchkey.md)

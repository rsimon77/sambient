# 9. Hangolás

A Sambient nem csak a megszokott zongorahangolást ismeri: választhatsz tiszta (just) és pythagoraszi hangolást, vagy olyan rendszereket, ahol egy kiválasztott frekvencia (Solfeggio, csakra, bolygó) lesz a C4 hang. A hangolás a **TUNING** fülön található, a fiók fülsorában (lásd [2. fejezet](02-felulet.md)); beállításai minden rétegre hatnak.

A TUNING fülön négy vezérlő áll: `TEMPERAMENT`, `KEY`, `MASTER TUNE` (mellette a `Hz` kapcsoló) és `TUNE ALL`.

## TEMPERAMENT

A temperamentum a hangközök kiszámításának módja. Egy `◀ név ▶` léptetőből választod ki; az egész pattern-re (és minden rétegre) érvényes, és a pattern palette-tel együtt mentődik. Nyolc közül választhatsz:

| Név | Rendszer | Leírás |
|---|---|---|
| `EQUA` | egyenletes temperálás (12-TET) | A hagyományos zongorahangolás: minden félhang egyforma. `KEY` nincs. Alapérték. |
| `PR.MJ` | tiszta dúr (just intonation, 5-limit) | A hangközök egyszerű arányokból épülnek (pl. 5/4 nagyterc), a tonika fölött tisztán rezegnek. A tonika megtartja a 12-TET magasságát. |
| `PR.MN` | tiszta moll (just intonation) | A moll skála tiszta, egyszerű arányú hangközökkel (pl. 6/5 kisterc). |
| `PY.SH` | pythagoraszi hangolás, kereszes írásmód | A hangok tiszta kvintek (3/2) láncából épülnek: tiszta kvintek, de tágabb (81/64) nagyterc. |
| `PY.FL` | pythagoraszi hangolás, bés írásmód | Ugyanaz a kvintlánc, de a tritónusz a Gb (1024/729): a kvintlánc másik irányú elnevezése. |
| `SLFG` | Solfeggio frekvenciák | A kiválasztott koncert-frekvencia a C4-hez rendelődik, a többi hang 12-TET-ben követi. |
| `CHKR` | csakra-hangolás | A C4 a kiválasztott csakra-frekvencia, a többi 12-TET-ben követi. |
| `PLNT` | bolygó-hangolás | A C4 a kiválasztott „bolygó" frekvenciája, a többi 12-TET-ben követi. |

### Tiszta és pythagoraszi hangolás

A `PR.MJ`, `PR.MN`, `PY.SH`, `PY.FL` rendszerekben a hangokat egy **tonikához** (alaphanghoz) viszonyítva számolja a program. A tonika a `KEY` gombbal választható; megtartja a hagyományos magasságát, a többi hang hozzá képest tisztán hangolódik. Ennek hatására a tonikával alkotott hangközök (terc, kvint) lebegésmentesen, „simán" szólnak, ami drone-oknál és lassú akkordoknál nagyon szép. Az ára: más hangnemben (más tonikával) a hangközök kevésbé tiszták lennének, ezért a rendszer a kiválasztott tonikához kötődik.

**Tipp:** ha egy hosszú drone-nal és egy pad-del dolgozol, állítsd a `KEY`-t a drone hangjára, és válaszd a `PR.MJ`-t (vagy `PR.MN`-t): az akkordhangok megszűnnek „csikorogni".

### Solfeggio, csakra, bolygó

Az `SLFG`, `CHKR`, `PLNT` rendszerekben nincs tonika: a kiválasztott frekvencia a **C4**-hez (a 60-as MIDI hanghoz) rendelődik, és a többi hang 12-TET-ben követi, tehát a teljes skála eltolódik. Ezekben az üzemmódokban:

- a `MASTER TUNE` hatástalan (a gomb szürke),
- a réteg **oktáv**-eltolása (`OCTAVE −/+`) hatástalan (lásd [3. fejezet](03-retegek-es-hangforras.md#octave)),
- a `TRANSPOSE` (lásd [10. fejezet](10-szekvencer.md)) a skála kulcsát tolja el.

## KEY

A `KEY` felirata a kiválasztott réteg nevét is tartalmazza (`KEY · LAYER 2 · PAD`): a kulcs **rétegenként** állítható. Jelentése a temperamentumtól függ:

| Temperamentum | A `KEY` választék |
|---|---|
| `EQUA` | nincs (a léptető szürke) |
| `PR.MJ`, `PR.MN`, `PY.SH` | a tonika: C, C#, D, D#, E, F, F#, G, G#, A, A#, B |
| `PY.FL` | a tonika bés írásmóddal: C, Db, D, Eb, E, F, Gb, G, Ab, A, Bb, B |
| `SLFG` | a koncert-frekvencia Hz-ben: 174, 285, 396, 417, 528, 639, 741, 852, 963 |
| `CHKR` | a csakra sorszáma: 1st … 7th (256, 288, 320, 341, 384, 426, 480 Hz a C4-re) |
| `PLNT` | a bolygó sorszáma: 1st … 7th (kb. 194, 210, 234, 270, 282, 315, 352 Hz a C4-re) |

A zaj-réteg (L4) mintáinál a tiszta és pythagoraszi hangolás nem alkalmaz arányokat: ott a minta a szokásos 12-TET félhang-lépésekben transzponálódik (a gyökér a C4). Az `SLFG` / `CHKR` / `PLNT` ellenben a mintát is a kiválasztott frekvenciához igazítja.

## MASTER TUNE és a Hz kijelzés

| Vezérlő | Tartomány | Leírás |
|---|---|---|
| `MASTER TUNE` | −75 … +75 cent | A teljes rendszer finomhangolása a 440 Hz-es A4 körül: lefelé / felfelé tolja az összes réteget. Alapérték 0. |
| `Hz` kapcsoló | – | A `MASTER TUNE` kijelzését centről az **A4 frekvenciájára** (Hz) váltja és vissza (pl. `+14 ct` ↔ `443.5 Hz`). Csak a kijelzést változtatja. |

A master tune a **projekt** beállítása (a projekttel mentődik, lásd [13. fejezet](13-projektek.md)), nem a pattern palette-é. A zaj-réteg mintáira a master tune nem hat. `SLFG` / `CHKR` / `PLNT` esetén a gomb inaktív.

**Tipp:** ha akusztikus hangszerrel vagy egy 432 Hz-es / 442 Hz-es rendszerhez akarsz igazodni, kapcsold át a kijelzést Hz-re, és állítsd az A4-et a kívánt értékre (432 Hz kb. −31,8 cent, 442 Hz kb. +7,9 cent).

## TUNE ALL

| Vezérlő | Tartomány | Leírás |
|---|---|---|
| `TUNE ALL` | −1200 … +1200 cent (±12 félhang) | Valós idejű hangmagasság-eltolás az összes rétegre együtt, cent-pontossággal. Dupla kattintás: nullázás. |

A `TUNE ALL` játék közbeni, simított (kattanásmentes) hangmagasság-csúsztatáshoz jó: lassan húzva a teljes hangzás „lecsúszik" vagy felemelkedik, mint egy szalagos gép. Ellentétben a `MASTER TUNE`-nal, ez egy élő előadás-gomb, ezért nem része a pattern palette-nek.

## SCALE (CHORD)

A `TUNING` fülön a `KEY` mellett két léptető, a `SCALE (CHORD)` választja ki az akkordmód skáláját (alaphang és típus). Tiszta dúr / moll temperamentumnál (`PR.MJ`, `PR.MN`) a réteg `KEY` értéke és a dúr / moll skála lép a helyébe, és a két léptető szürke. A részleteket a [19. fejezet](19-akkordmod.md) írja le.

## Mi hol mentődik?

| Beállítás | Hol |
|---|---|
| `TEMPERAMENT` | a pattern palette-ben |
| `KEY` | a réteg paramétereként a palette-ben (és a réteg-presetben) |
| `SCALE (CHORD)` | a pattern palette-ben |
| `MASTER TUNE` | a projektben |
| `TUNE ALL` | nem része a palette-nek (élő vezérlő) |

---

[← Előző](08-presetek.md) · [Tartalom](README.md) · [Következő →](10-szekvencer.md)

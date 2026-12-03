# 11. A piano roll

A **PIANO ROLL** a kiválasztott réteg sávjának grafikus szerkesztője, a DAW-okból ismert zongorahenger-szerkesztők (pl. az FL Studio) mintájára. A vízszintes tengely az idő (a sáv lépései), a függőleges a hangmagasság. Ugyanazt a sávot látod és szerkeszted itt, mint a **STEPS** fülön és a lépésgombokon: a két nézet egyszerre frissül, és a **PIANO ROLL** fülre váltva a fiók automatikusan átveszi a hangszerkesztő szakasz helyét (a **MAX** / **MIN** gombbal ez átállítható).

Az editor a sáv (a kiválasztott réteg) lépéseit mutatja, ezért rétegváltáskor a másik réteg sávja jelenik meg. A szerkesztések a projekt módosításának számítanak (a ● pont megjelenik a fejlécben).

## A nézet részei

```
 ┌──────────┬──────────────────────────────────────────┐
 │          │ ruler: lépésszámok · END · lejátszófej-csík  │
 │ billentyűk├──────────────────────────────────────────┤
 │ (hangok) │ hangrács (hangok)                         │
 │          ├──────────────────────────────────────────┤
 │          │ VELOCITY sáv                              │
 └──────────┴──────────────────────────────────────────┘
```

- **Billentyűsáv** (bal): a hangmagasságok. A C hangoknál oktávszám (pl. `C4`) látszik. Rákattintva (vagy végighúzva) meghallgathatod a hangot.
- **Ruler** (felül): lépésszámok, a P-lock és valószínűség jelzések, az **END** jelölő és a lejátszófej-csík (lásd lent).
- **Hangrács**: a hangok téglalapok, amelyeknek a hossza a kötés (tie) hossza lépésekben. A hang színe a velocity-től függ (erősebb = világosabb), a kijelölt hangok borostyán színűek. A rács vonalai a lépéseket, az ütéseket és az ütemeket jelölik (a NOTE érték szerint). A sáv hosszán túli rész sötétített, az ott lévő hangok halványak, és nem szerkeszthetők.
- **VELOCITY sáv** (alul): minden hanghoz egy oszlop; egy lépés több hangja egymás mellett, alacsonytól magasig.
- **Infósor** (a roll alatt): a kijelölt hang adatai (`C4 · step 3 · vel 100 · tie 2 · 50%`), több hangnál a darabszám. Mellette a rövid állapotüzenetek (pl. `Copied 3 note(s)`, `Step 5 already holds 8 notes`).

Egy lépésen legfeljebb 8 hang lehet, és egy lépésen belül nem lehet két azonos magasságú hang. Ha egy mozgatás ezt sértené, a hang a helyén marad, és az állapotsor jelzi az okot.

## Eszköztár

| Elem | Funkció |
|---|---|
| **DRAW** | rajzolás: kattintás egy üres cellára hangot ad hozzá, húzással a hossza állítható |
| **SELECT** | téglalapos kijelölés az üres helyen |
| **ERASE** | törlés: kattintás vagy átsöprés a hangokon |
| **FOLD** | csak azokat a hangmagasságokat mutatja, amelyeken van hang |
| **SCALE** | kiemeli a réteg tonikájához (KEY) tartozó skála sorait; csak PR.MJ / PR.MN hangolásnál elérhető (dúr / moll) |
| **UNDO / REDO** | visszavonás / újra |
| **PROB** (25 / 50 / 75 / 90 / 100) | a kijelölt hangokhoz tartozó lépések valószínűsége |

A **PROB** gombok a kijelölt hangok lépéseire hatnak; ha nincs kijelölt hang, a kijelölt lépésre. Beállított valószínűséget a ruler mutatja (`50%` felirat, szűk lépésnél pont).

## Hangok szerkesztése

### Rajzolás (DRAW eszköz)

- **Kattintás egy üres cellára**: új hang. A hossza az utoljára használt hossz (kezdetben 1 lépés), a velocity az utoljára beállított (kezdetben 100).
- **Húzás vízszintesen** a kattintás után: a hang hossza (a legközelebbi rácsvonalig). A hossz megjegyződik a következő hanghoz. A hang nem nyúlhat a sáv végén túlra.
- Egy hang rajzolása közben a hang meg is szólal a kiválasztott rétegen (lásd a meghallgatást lent).
- A sáv hosszán túli cellára kattintva nem keletkezik hang (az állapotsor jelzi).

### Mozgatás

Fogd meg a hangot a testén, és húzd: a hang lépésben és hangmagasságban is mozog. Több kijelölt hang együtt mozog. A mozgatás a sáv határai (0 … LENGTH−1 lépés, 0–127 hang) között marad.

### Átméretezés

A hang **jobb szélén** (a hang szélességének kb. harmada, legfeljebb 8 képpont) a kurzor átméretezőre vált: húzd a szélt a hossz állításához. Több kijelölt hangnál mind ugyanannyival hosszabbodik vagy rövidül.

### Kijelölés

| Művelet | Hatás |
|---|---|
| Kattintás egy hangra | kijelöli (a többit nem) |
| `Shift` + kattintás | hozzáad / elvesz a kijelölésből |
| `Cmd` / `Ctrl` + húzás üres helyen | téglalapos kijelölés (a SELECT eszköz ezt egyszerű húzással is teszi) |
| `Shift` + téglalap | bővíti a meglévő kijelölést |
| `Cmd`/`Ctrl`+`A` | mindent kijelöl |
| `Esc` | megszünteti a kijelölést (vagy megszakít egy folyamatban lévő mozdulatot) |
| Dupla kattintás egy hangra | kijelöli a lépését a STEPS fül számára |

### Törlés

- ERASE eszköz: kattintás vagy söprés a hangokon (a törölni készülő hangok pirosra váltanak, az egérgomb felengedésekor törlődnek).
- **Jobb gomb** bármelyik eszközzel (kattintás vagy söprés) törlést jelent. `Alt` + bal gomb ugyanezt teszi.
- `Delete` / `Backspace`: a kijelölt hangok törlése.

### Velocity

Az alsó VELOCITY sávban egy hang oszlopára kattintva (vagy rajta húzva) a hang erőssége a kurzor magasságához igazodik: felül 127, alul 1. Vízszintes húzással több hangon is egy mozdulattal festheted a velocity-t (a köztes lépések a húzás vonala mentén kapnak értéket). Az utoljára festett érték lesz az újonnan rajzolt hangok velocity-je.

## Billentyűparancsok

A billentyűket a piano roll akkor fogadja, ha kattintottál rá (van fókusza). A többi gyorsbillentyű (szóköz, `R`, `M` stb.) a piano roll fókuszában is működik.

| Billentyű | Funkció |
|---|---|
| `Cmd`/`Ctrl`+`Z` | visszavonás |
| `Shift`+`Cmd`/`Ctrl`+`Z` vagy `Cmd`/`Ctrl`+`Y` | újra |
| `Cmd`/`Ctrl`+`A` | mind kijelölése |
| `Cmd`/`Ctrl`+`C` | másolás |
| `Cmd`/`Ctrl`+`X` | kivágás |
| `Cmd`/`Ctrl`+`V` | beillesztés az egér alatti lépésnél (ha az egér nem a rácson van, a kijelölt lépésnél) |
| `Delete` / `Backspace` | a kijelölt hangok törlése |
| `←` `→` | a kijelölt hangok mozgatása egy lépéssel |
| `↑` `↓` | egy félhang fel / le |
| `Shift`+`↑` / `↓` | egy oktáv fel / le |
| `Esc` | kijelölés megszüntetése |

Tipp: ha nincs kijelölt hang, a `←` / `→` és a `Delete` a lépéskurzorra és a lépés törlésére vonatkozó globális parancs marad (lásd a [10. fejezetet](10-szekvencer.md)).

A visszavonás sávonként külön halmozódik (legfeljebb 50 lépés), és egy mozdulat (pl. egy többhangos mozgatás) egyetlen lépés. A sávhossz átállítása (END húzása) is visszavonható. Másik palette betöltésekor a visszavonási előzmények törlődnek.

## Nagyítás és görgetés

| Művelet | Hatás |
|---|---|
| `Cmd`/`Ctrl` + görgő | az idő nagyítása (az egér alatti lépés a helyén marad) |
| `Alt` + görgő | a hangmagasság nagyítása |
| `Shift` + görgő | oldalra görgetés |
| Görgő (trackpad két ujjal) | fel / le és oldalra görgetés |
| Középső gomb húzása | a nézet mozgatása (pan) |

A lépés szélessége 4 és 120 képpont, a sor magassága 6 és 40 képpont között nagyítható. Új sáv megjelenítésekor a nézet a sáv teljes hosszát az ablak szélességére illeszti, és a hangok hangmagasságára függőlegesen középre áll (üres sávnál C4 körül). A **FOLD** bekapcsolásakor a nézet ugyanarra a hangmagasságra marad.

Ha a **FOLLOW** kapcsoló (STEPS fül) be van kapcsolva, lejátszás közben a nézet követi a lejátszófejet: ha a lejátszófej kifut a látható tartományból, a nézet lapoz.

## A ruler

A ruler két sávra oszlik. A **felső rész** (a ruler felső ~15 képpontja) a lépéssor:

- **Kattintás egy lépésszámra**: kijelöli a lépést (a lépéskurzort és a STEPS fül kijelölt lépését). Húzással is végigjárhatod a lépéseket. A kijelölt lépés számát borostyánnal kiemeli.
- **Az END jelölő húzása**: a sáv hosszának (LENGTH) állítása 1–64 lépés között. A jelölő a hosszvonalnál ülő zászló, az `END` felirattal. Húzás közben a hosszvonal elő-nézete mozog, és elengedéskor lép érvénybe (visszavonható).
- A lépések jelzései: narancs pont, ha a lépésen P-lock van; a valószínűség százalékban, ha 100 alatti.

Az **alsó csík** (a ruler alsó ~9 képpontja) a lejátszófej csíkja, lásd a következő részt.

### A húzható lejátszófej

A ruler alsó csíkjában egy lefelé mutató háromszög, a **lejátszófej** (playhead) áll. Fogd meg és húzd, vagy kattints a csík bármelyik pontjára, hogy a lejátszást a megadott lépéshez állítsd. A kurzor ilyenkor kéz alakú, és húzás közben egy halvány háromszög mutatja az új pozíciót, mellette a lépésszámmal.

| Állapot | Mit tesz a lejátszófej |
|---|---|
| **Lejátszás közben** | azonnal odaugrik, ahová kattintottál; a húzást kb. 10 Hz-cel követi, és elengedéskor a végső pozícióra ugrik. A lejátszás onnan folytatódik. A megszólaló sequencer-hangok a normál release-szel elhalnak. Azok a hangok, amelyek kötése átível az új pozíción, tovább szólnak a hátralévő hosszukban. A többi sáv ugyanarra a zenei időpontra áll (minden sáv a saját lépéshossza és hossza szerint), így a poliritmus összhangban marad |
| **Leállítva** | kezdőpontot (START POSITION) állít be: a háromszög üresen (körvonalasan) marad a leejtett helyen, egy szaggatott zöld vonal jelzi a rácson, és a következő **PLAY** innen indul. REC előszámlálás esetén a kezdőpont az előszámlálás után lép érvénybe |

A pozíció alapesetben a legközelebbi egész lépésre rögzül. **Alt** nyomva tartásával lépésen belüli (tört) pozíciót is megadhatsz, ilyenkor a lépésszám két tizedesjeggyel látszik.

A kezdőpont a **STOP** után is megmarad, mint egy jelölő (locate marker). Visszaállítani úgy lehet, hogy leállított állapotban még egyszer megnyomod a **STOP** gombot (vagy a szóközt, ami ilyenkor ugyanezt a hatást váltja ki); ekkor a következő PLAY újra az elejéről indul. Ha a kezdőpont az eleje (0), az üres háromszög halványabb.

A lejátszófej a kiválasztott réteg sávjához igazodik (a pozíció az ő lépéseiben értendő). Külső MIDI-óra követésekor a transzportot az óra vezérli, ezért a lejátszófej húzása nem hat.

Lejátszás közben egy zöld függőleges vonal és egy kitöltött zöld háromszög mutatja az aktuális pozíciót.

## Meghallgatás (audition)

Amikor a billentyűsávra kattintasz, hangot rajzolsz vagy mozgatsz, a hang meg is szólal a kiválasztott rétegen. Ez a hang közvetlenül a hangmotorba megy, ezért **soha nem kerül felvételre**, és nem keveredik a lépésenkénti felvétellel. A meghallgatás figyelembe veszi a TRANSPOSE értékét, és legalább az attack idejének megfelelő ideig szól (300–1500 ms között), mivel az ambient hangoknak gyakran lassú az attackjuk, és egy rövid kattintás nem lenne hallható.

## Tippek

Tipp: ha pontos ritmust rajzolsz, állítsd be a **NOTE** értéket előbb a szekvencer-csíkon: a rács vonalai (lépés, ütés, ütem) ehhez igazodnak.

Tipp: a **FOLD** nézet nagyon hasznos akkor, ha egy hosszú, ritkás sávban csak a használt hangmagasságokat szeretnéd látni.

Tipp: a **MAX** gombbal (vagy automatikusan a PIANO ROLL fülre váltva) kiszélesíthetsz: a hangszerkesztő eltűnik, a roll pedig a teljes magasságot megkapja.

---

[← Előző](10-szekvencer.md) · [Tartalom](README.md) · [Következő →](12-patternek-es-song.md)

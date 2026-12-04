# 7. Effektek

A Sambient jelútja a rétegektől a kimenetig három effekt-szakaszon halad át: egy közös **shimmer-reverben** (a rétegek send-jeivel), egy **master FX** insert effekten, és a **pattern szinten** (PTN LVL). A szerkesztő panel alatti sorban mindhárom vezérlőit megtalálod, fölöttük pedig egy élő jelút-sáv (FX chain) mutatja, merre és mekkora jel folyik.

## A jelút röviden

```
L1..L4 réteg → LEVEL → PAN ─┬─ dry ────────────────┐
                            ├─ REVERB send ─┐      │
                            └─ SHIMMER send ┴ REVERB (shimmer-reverb) → wet
                                                   │
                       dry + wet → [PTN LVL → MASTER FX]  (POST)
                                   vagy [MASTER FX → PTN LVL]  (PRE)
                                                   → VOL → lágy limiter → OUT
```

A rétegek **GRAIN send**-je a reverb előtt egy szemcsés effektbe is vezethet, amelynek kimenete a dry buszhoz adódik (és a →REV szerint a reverbbe is megy); lásd [20. fejezet](20-grain.md).

A reverb tehát mindig a master FX *előtt* van; a reverb kimenete (wet) is átmegy a master FX-en és a pattern szinten.

## Shimmer-reverb

A reverb egyetlen közös busz. A rétegek **REVERB** és **SHIMMER** send-jei küldenek bele jelet (lásd [3. fejezet](03-retegek-es-hangforras.md#a-réteg-csík-mixer-strip)); a REVERB szakaszban két dolgot állítasz:

| Vezérlő | Tartomány | Leírás |
|---|---|---|
| típus-választó | `OFF` + 9 típus + `MIRAGE` | A reverb algoritmusa. `◀ név ▶` léptető; alapérték `LARGE M`. |
| `MIX` | 0 – 127 | A reverb visszatérő (wet) jelének szintje a mixben. Alapérték 64. |

**A send-ek és a MIX viszonya:** a send-ek azt szabják meg, *mennyi* jel megy a reverbbe, a `MIX` pedig azt, hogy a reverb kimenetéből mennyit hallasz. Ha a típus `OFF`, a send-ek hatástalanok.

### A 9 reverb típus és a MIRAGE

Három méret és három hangszín kombinációja:

| Méret | Lecsengés (RT60) | Jellemző |
|---|---|---|
| **SMALL** | kb. 1,5 – 2,3 s | kis szoba |
| **LARGE** | kb. 6,6 – 8,6 s | nagy terem |
| **INFINITY** | több mint két perc | szinte végtelen, hatalmas tér |

| Hangszín | Jelentés |
|---|---|
| **L** (low) | sötét: lágy, tompított, a magasak gyorsan csillapodnak |
| **M** (mid) | semleges, kiegyensúlyozott |
| **H** (high) | világos: fényes, levegős |

A típusok: `SMALL L`, `SMALL M`, `SMALL H`, `LARGE L`, `LARGE M`, `LARGE H`, `INFINITY L`, `INFINITY M`, `INFINITY H`.

**`MIRAGE`** a lista végén álló, tizedik típus (a régi típusok sorrendje és a régi projektek nem változnak). Modulált, diffúz, hosszú (kb. 12 – 16 s-os) lecsengés, amelynek farka **lassan, véletlenszerűen ingadozik a hangmagasságban**, mintha délibábként remegne. Belül a delay-vonalak hossza lassú véletlen bolyongással mozog, a kimeneten pedig egy rövid kórus (chorus) szélesíti a teret. Sötét, lebegő pad-ekhez és a GRAIN →REV küldéséhez különösen jó; ha stabil, tiszta hangmagasságú farkat szeretnél, válassz `LARGE`-ot.

### Shimmer

A **SHIMMER** send a jelet **+12 félhanggal (egy oktávval feljebb) tolva** vezeti a reverbbe, a reverb kimenetének egy részét is visszacsatolva (kaszkád). Az eredmény csillogó, „égi", felfelé kiáradó hangzás. A shimmer ugyanazt a reverb-típust használja, mint a sima send, csak a bemenetén van egy oktávos hangmagasság-eltoló.

**Tipp:** a shimmer send-ből kevés is sokat ad, különösen `LARGE` és `INFINITY` típusnál. Kezdd 20–40 körüli értékkel, és csak a pad / drone rétegen használd. Az `INFINITY` típus hosszú lecsengése miatt a farok percekig szólhat; ha ez nem kell, használj `LARGE`-t.

A send-eket LFO-val is mozgathatod (`→RV`, `→SM` célok, lásd [6. fejezet](06-modulacio.md)).

## Master FX

A **MASTER FX** egy insert effekt a teljes keverésen. Hat effekt közül választasz, a típust szegmens-gombok adják; két makró-gomb van hozzá, a `SPEED` és az `AMOUNT`, amelyek **felirata és jelentése az effekt típusától függ** (a gombok neve átíródik). Alapállapotban az effekt `OFF` (tiszta átvezetés). Típusváltáskor a program ~20 ms-os átúsztatással vált, így nincs kattanás.

| Effekt | `SPEED` gomb | `AMOUNT` gomb | Leírás |
|---|---|---|---|
| `OFF` | – | – | Nincs effekt, a jel változatlanul halad át. |
| `TAPE DLY` | `TIME`: a késleltetés ideje, exponenciálisan 30 ms – 2 s | `AMOUNT`: a visszacsatolás és a keverés együtt nő | Szalagos késleltetés: ping-pong visszhangok enyhe hullámzással (wow/flutter); a visszacsatolás telítődik és sötétedik. A `TIME` mozgatásakor a hangmagasság szalagszerűen elcsúszik. |
| `REV DLY` | `TIME`: a visszafelé játszott ablak hossza, 80 ms – 1,5 s | `AMOUNT`: a keverés és a visszacsatolás együtt nő | Fordított késleltetés: a bejövő hang visszafelé szól vissza, átfedő ablakokkal, hátra felé duzzadó, ambient hatás. |
| `DRIVE` | `GAIN`: a meghajtás, 1× – 45× | `MIX`: a torzított jel aránya a tiszta jelhez képest | Torzítás (overdrive): aszimmetrikus lágy vágás 2× túlmintavételezéssel; erős meghajtásnál sötétebb, hogy a sistergés ne zavarjon. |
| `CRUSH` | `BIT/RATE`: a bitmélység (16 → 2 bit) és a mintavételi sebesség (a teljes → 4 %-a) együtt csökken | `MIX`: a crushed jel aránya a tiszta jelhez képest | Bitcrusher + mintavétel-csökkentő: digitális, szemcsés hang. |
| `TILT` | `FREQ`: a pivot-frekvencia, exponenciálisan 150 Hz – 6 kHz | `BALANCE`: a tilt iránya és mértéke | Tilt EQ: egy pivot körül a mély és a magas sávot ellentétesen emeli / csökkenti. Középen lapos; az egyik irányban a mélyek emelkednek és a magasak csökkennek, a másikban fordítva (±4,5 dB oldalanként). Egyetlen gombbal sötétít vagy világosít. |
| `CHORUS` | `RATE`: a kórusz LFO-sebessége, 0,05 – 5 Hz | `DEPTH/MIX`: a moduláció mélysége és a keverés együtt nő | Sztereó kórusz: csatornánként három modulált hang, a bal és jobb LFO ellenfázisban, tágas, selymes sokszorozás. |

Az effekt két gombja mindig 0 – 127 tartományú. Indulási érték: `SPEED` 64, `AMOUNT` 0.


**Tipp:** hosszú, ambient visszhanghoz `TAPE DLY` közepes `TIME`-mal és mérsékelt `AMOUNT`-tal; a `TIME` játék közbeni mozgatása látványos szalag-elcsúszást ad. A `TILT` gyors, „utómunka-szerű" tónus-korrekció az egész keverésre.

A reverb típusa és `MIX`-e, a master FX típusa és két gombja, a `PTN LVL` és az FX ROUTING a **pattern palette-tel együtt** mentődik és töltődik be (lásd [12. fejezet](12-patternek-es-song.md)); a master hangerő (`VOL`) nem része a palette-nek.

## A pattern szint és az FX ROUTING

A **PATTERN** szakaszban két vezérlő van:

| Vezérlő | Tartomány | Leírás |
|---|---|---|
| `PTN LVL` | −végtelen … +6 dB | A pattern palette hangereje: a rétegek keveréke ezen megy át. 0 = néma, a középállás 0 dB, a maximum +6 dB. |
| `FX ROUTING` | `POST` / `PRE` | Hol áll a master FX a pattern szinthez képest. |

- **POST** (alap): a master FX a pattern szint **után** van. Ha lehúzod a `PTN LVL`-t, az effekt farka (visszhang, lecsengés) tovább szól. Ez jó kifadeléshez.
- **PRE**: a master FX a pattern szint **előtt** van: a `PTN LVL` lehúzásakor az effekt is elhallgat.

A kapcsolóra kattintva vált a két állás között. A váltás pillanatára a program rövid lehalkítással elnémítja a kimenetet, majd a csendben átrendezi a jelutat, így nincs kattanás.

**Tipp:** a `PTN LVL` a pattern-ek közti fade-ekhez jó (pl. lefelé húzva a dal végén); POST routinggal a tape-delay farka szépen kicseng.

## A vizuális FX chain sáv

A REVERB / MASTER FX / PATTERN sor fölött egy keskeny sáv mutatja a jelutat blokkokban. Minden blokk élő szintjelzőt (csúcsszint-sávot) és a legfontosabb beállítását mutatja; a blokkok közötti nyilak zöldek, ha jel folyik rajtuk.

| Blokk | Mit mutat | Kattintásra |
|---|---|---|
| `LINE IN` | a vonalbemenet, csak ha fut | megnyitja a SAMPLING fület |
| `LAYERS` | a négy réteg szintje a némítás után, a send-ek előtt (halványabb oszlop = némított réteg, piros keret = kijelölt) | kijelöli a leghangosabb réteget |
| `SENDS` | a reverb (R) és a shimmer (S) busz bemeneti szintje | a REVERB szakasz felvillan |
| `GRAIN` | a patch neve (`*` = saját, `FRZ` = befagyasztva) és a visszatérő jel szintje. Send nélkül halvány | a GRAIN szakasz felvillan |
| `REVERB` | a típus és a `MIX`; a sáv a wet jel szintje. `OFF` esetén halvány | a REVERB szakasz felvillan |
| `PTN LVL` / `MASTER FX` | a pattern szint dB-ben; az effekt típusa és két értéke (`SPEED / AMOUNT`) | a PATTERN, ill. MASTER FX szakasz felvillan |
| `VOL` | a master hangerő dB-ben; a sáv a hangerő utáni, a limiter előtti szintet mutatja | nincs |
| `OUT` | a kimenet bal (felső) és jobb (alsó) csatornájának csúcsszintje a lágy limiter után | nincs |

A `PTN LVL` és a `MASTER FX` blokk **helyet cserél**, ha átkapcsolod az FX ROUTING-ot (POST: PTN LVL, majd FX; PRE: fordítva). A felvillanás kb. 0,8 másodpercig tart, és a hozzá tartozó vezérlők keretét emeli ki, hogy gyorsan megtaláld őket.

A `LINE IN` blokk akkor jelenik meg, ha a vonalbemenet fut. A beállításai (→ FX vagy BYPASS FX, send-ek, GAIN) a SAMPLING fülön vannak, lásd [15. fejezet](15-sampling-es-line-in.md).

**Tipp:** ha nem hallasz semmit, nézd végig a sávot balról jobbra: ahol a szintjelző „elfogy", ott akad el a jel (némított réteg, `PTN LVL` lent, `VOL` lent).

---

[← Előző](06-modulacio.md) · [Tartalom](README.md) · [Következő →](08-presetek.md)

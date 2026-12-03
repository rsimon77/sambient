# 20. GRAIN (szemcsés effekt)

A GRAIN a reverb mellett működő **második send-effekt**. A rétegek jelét egy tempóhoz szinkronizált, sztereó felvételi pufferbe veszi, és ebből apró, ablakozott darabok, **szemcsék (grainek)** felhőjét játssza vissza: véletlen helyről, más sebességgel, más hangmagassággal, sztereó szórással. Az eredmény a lágy, felhőszerű textúrától az oktávos csillogáson és a fordított duzzadáson át a ritmikus ismétlésekig terjed.

A GRAIN vezérlői az **FX sor alatti GRAIN szakaszban** vannak, a rétegenkénti **GRAIN send** gomb pedig a réteg-csíkban (a REVERB és SHIMMER send mellett).

## Jelút

```
rétegek ─ level/pan ─┬─ dry busz ──────────────────────────────┐
                     ├─ REVERB / SHIMMER send ─► reverb ───────┤
                     └─ GRAIN send ─► felvételi puffer ─► szemcsék ─┬─ + dry busz (MIX)
                                                                    └─ →REV ─► reverb bemenet
```

- A grain a **reverb előtt és a master FX előtt** dolgozik. A visszatérő (wet) jel a dry buszhoz adódik, ezért a master FX, a pattern szint (PTN LVL) és a VOL is hat rá.
- A **→REV** gomb a grain kimenetét a reverbbe is beküldi: ilyenkor a szemcsefelhő a reverb farkába olvad (shimmer-szerű, kiterjedt textúrák).
- A felvételi puffer hossza a tempóhoz kötött (**SYNC**: 1/8, 1/4, 1/2 vagy 1 ütem), és rövidebb puffer a legutóbbi pillanatot, hosszabb régebbi hangokat is előhoz.
- Send nélkül (minden réteg GRAIN send-je és a LINE IN → GRAIN 0) az effekt némán tétlen; a FX chain sávon a `GRAIN` blokk halvány.

## A vezérlők

| Vezérlő | Értékek | Mit csinál |
|---|---|---|
| `GRAIN` send (réteg-csík) | 0 – 127 | Mennyit küld a réteg a grainbe (level és pan után). 0 = semennyit. **P-lockolható** lépésenként, és MIDI-vel tanítható. |
| `LINE IN → GRAIN` (SAMPLING fül) | `OFF`, 1 – 127 | A vonalbemenet közvetlen keverékének grain-send-je (lásd [15. fejezet](15-sampling-es-line-in.md)). |
| `TYPE` | 16 patch | A szemcsék hangolása (alább). `◀ név ▶` léptető; a névre kattintva az egész lista megnyílik. |
| `GRAIN A` | 0 – 127 (63,5 = a patch) | Első makrógomb: patchenként két paramétert mozgat. |
| `GRAIN B` | 0 – 127 (63,5 = a patch) | Második makrógomb: patchenként két másik paramétert mozgat. |
| `MIX` | 0 – 127 | A grain visszatérő jelének szintje. |
| `→REV` | 0 – 127 | Mennyit küld a grain kimenete a reverbbe is. |
| `FREEZE` | ki / be | Megállítja a puffer írását: a szemcsék a pillanatnyilag benne lévő hangot játsszák tovább. |
| `SYNC` | `1/8`, `1/4`, `1/2`, `1BAR` | A felvételi puffer hossza a BPM-hez kötve. Alapérték `1/2`. |
| `STORE` / `FACT` | gombok | Saját patch mentése / a gyári visszaállítása (lásd alább). |

A `GRAIN A` és `GRAIN B` **középállása a patch eredeti hangja**; balra és jobbra a két-két paramétert a patchre szabott irányban és mértékben tolja el. Mivel a középpont a „patch, ahogy tárolva van", a makrók nem írják felül az alapbeállítást.

## A 16 patch

A makrók hozzárendelése patchenként más; az **A** minden patchnél a szemcsék **sűrűségét és méretét** mozgatja együtt, a **B** alább látható.

| # | TYPE | Hangzás | B makró |
|---|---|---|---|
| 1 | `CLOUD` | lágy, hangmagasság nélküli felhő: sűrű, hosszú szemcsék, szétszórva | sztereó szórás + kezdőpont-szórás |
| 2 | `SHIMMER` | oktávval feljebb szóló csillogás visszacsatolással | véletlen oktávváltás valószínűsége + sebesség |
| 3 | `OCT DWN` | oktávval lejjebb szóló, nagy, lassú szemcsék | hangmagasság + sztereó szélesség |
| 4 | `RVSWELL` | fordított duzzadás: lassan felfutó, hirtelen végű szemcsék | előre / hátra arány + sebesség |
| 5 | `STUTTER` | ritmikus ismétlések közvetlenül a puffer vége mögül | fordított arány + kezdőpont-szórás |
| 6 | `FROZEN` | befagyasztott pad kvint- és oktávszínekkel | kvint / oktáv színek aránya + sebesség |
| 7 | `SCATTER` | rövid, szórt, részben fordított szemcsék a teljes pufferből | fordított arány + kezdőpont-szórás |
| 8 | `SLOWMO` | félsebességű szalag, egy oktávval lejjebb | sebesség + fordított arány |
| 9 | `FIFTHS` | harmonikus glória: véletlen kvint és oktáv | hangköz-váltások aránya + sztereó szórás |
| 10 | `OCT RND` | véletlenül egy oktávval feljebb vagy lejjebb | váltás valószínűsége + sebesség |
| 11 | `SCALE` | a hangsor (`SCALE`) hangköveivel játszó „önjátszó hárfa" | váltás valószínűsége + kezdőpont-szórás |
| 12 | `GLITCH` | mikro-glitchek: parányi, gyors, félig fordított szemcsék | sebesség + fordított arány |
| 13 | `SMEAR` | óriási, sűrű szemcsék visszacsatolással: lebegő massza | sebesség + visszacsatolás |
| 14 | `RAIN` | apró, felfelé hangolt, ritka cseppek | hangmagasság-váltás valószínűsége + sztereó szórás |
| 15 | `TIDE` | lassú, félig fordított, kicsit lelassított szemcsék | fordított arány + sebesség |
| 16 | `CHOIR` | kvinttel feljebb szóló, puha kórus-pad visszacsatolással | hangköz-váltás valószínűsége + hangmagasság |

**A FROZEN patch** megállítja a felvételt: előbb játssz a rétegen, utána válts erre a patchre, hogy a hang a pufferben maradjon. A `FREEZE` gomb ugyanezt teszi tetszőleges patchnél.

**A SCALE patch** a `TUNING` fül `SCALE (CHORD)` választóival megadott hangnemhez igazodik (lásd [9. fejezet](09-hangolas.md) és [19. fejezet](19-akkordmod.md)): csak olyan hangközöket (második, kvart, kvint, oktáv) kínál, amelyek a hangsorban maradnak.

## Mit állítanak a háttérben a paraméterek

A patch egy szemcsefelhő néhány paraméterét rögzíti, amelyek a makrók célpontjai is:

| Paraméter | Tartomány | Hatás |
|---|---|---|
| szemcseméret | 10 – 500 ms | rövid: recés, glitches; hosszú: lágy, elmosódó |
| sűrűség (átfedés) | 0,5 – 40 egyidejű szemcse | legfeljebb 32 szemcse szól egyszerre |
| kezdőpont-szórás | 0 – 100 % | 0: mindig a puffer vége mögül (ismétlés); nagy: a teljes pufferből |
| sebesség (time warp) | 0,25 – 2 | a lejátszás sebessége, vele a hangmagasság |
| fordított arány | 0 – 100 % | a szemcsék mekkora része szól visszafelé |
| sztereó szórás | 0 – 100 % | a szemcsék pozíciója a sztereó képben |
| hangmagasság | ±12 félhang | rögzített eltolás (harmonizálás) |
| hangmagasság-véletlen | 0 – 100 % | a szemcsék mekkora része vált véletlen hangközt (oktáv, kvint, vagy a hangsorban maradó hangköz) |
| ablak | Hann / Tukey / exponenciális | a szemcse burkolója: lágy, laposabb tetejű, ill. ütős |
| visszacsatolás | 0 – 100 % | a kimenet egy része visszakerül a pufferbe |

## Saját patchek: STORE és FACT

- **STORE**: a kiválasztott patch alapértékeibe beleégeti a `GRAIN A` / `GRAIN B` gombok pillanatnyi állását (a gombok középre állnak vissza), és a patchet **a projektben**, a neve alatt tárolja. Egy `USER PATCH` jelölés mutatja, hogy a kiválasztott patch saját változat.
- **FACT**: törli a kiválasztott patch projektbeli változatát; újra a gyári szól.
- A saját patch a **projektfájllal** mentődik és töltődik be, és a gyári patch helyére lép (név szerint). Régebbi projektek GRAIN nélkül, **kikapcsolt send-ekkel** töltődnek be.

## Mentés, P-lock, MIDI

- A `TYPE`, `GRAIN A`, `GRAIN B`, `MIX`, `→REV`, `FREEZE` és `SYNC` **a pattern palette-tel együtt** mentődik és töltődik be (lásd [12. fejezet](12-patternek-es-song.md)), a reverb beállításaihoz hasonlóan.
- A rétegenkénti **GRAIN send** **P-lockolható** a szekvenszerben, így lépésenként dönthetsz, melyik hang kerül a szemcsefelhőbe.
- MIDI-vel tanítható célpontok: `GrainSend` (rétegenként), `GrainA`, `GrainB`, `GrainMix`, `GrainToReverb` (globális); lásd [14. fejezet](14-midi-es-launchkey.md).
- Patchváltás közben **nem kattog**: a már szóló szemcsék a régi beállítással szólnak le, az újak az újjal indulnak.

## Tippek

- Kezdd a `CLOUD` vagy `SHIMMER` patchnel, a pad / drone rétegen 30–60 körüli GRAIN send-del, és a `→REV` gombbal olvaszd a reverb farkába.
- Ritmikus anyagnál a `STUTTER` és a `GLITCH`, hosszú, lassú anyagnál a `SMEAR`, `TIDE`, `FROZEN` működik jól.
- Ha a `FREEZE` bekapcsolása után a puffer „üres" hangot tart, előbb játssz, és csak utána fagyaszd be.
- Ha nem hallasz semmit: nézd meg, hogy van-e a rétegen GRAIN send, és hogy a `MIX` nem 0-n áll-e.

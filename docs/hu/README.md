# Sambient felhasználói kézikönyv

A Sambient egy önálló, négyrétegű ambient szintetizátor és step szekvenszer macOS-re. A kézikönyv végigvezet a telepítésen, a
felületen, a hangtervezésen, a szekvenszeren és a külső eszközök (MIDI, line in) használatán.

> Tipp: a programban minden kezelőelem fölött megjelenik egy rövid magyar súgó, ha fölé viszed az egeret. A kézikönyv ezeket
> egészíti ki összefüggésekkel, példákkal és tippekkel.

## Tartalom

### Első lépések
1. [Telepítés és első indítás](01-telepites.md)
2. [A felület áttekintése](02-felulet.md)

### Hangtervezés
3. [Rétegek és hangforrás](03-retegek-es-hangforras.md)
4. [Struktúrák](04-strukturak.md)
5. [Szűrő, burkoló és hangmódok](05-szuro-burkolo-hangmodok.md)
6. [Moduláció és spektrumanalizátor](06-modulacio.md)
7. [Effektek és effektlánc](07-effektek.md)
8. [Réteg-presetek](08-presetek.md)
9. [Hangolás](09-hangolas.md)
19. [Akkordmód (CHORD)](19-akkordmod.md)
20. [GRAIN (szemcsés effekt)](20-grain.md)
22. [FLUXY (szeletelt mintás struktúra)](22-fluxy.md)

### Szekvenszer és projektek
10. [Step szekvenszer](10-szekvencer.md)
11. [Piano roll](11-piano-roll.md)
12. [Pattern-paletták és song mód](12-patternek-es-song.md)
13. [Projektek](13-projektek.md)

### Külső eszközök és import
14. [MIDI és Launchkey MK3](14-midi-es-launchkey.md)
15. [Sampling és line in](15-sampling-es-line-in.md)
16. [LIVEN Ambient Ø pattern import](16-hardver-import.md)
21. [Preset-csomagok (`.sambientpack`)](21-preset-csomagok.md)

### Referencia
17. [Billentyűparancsok és beállítások](17-billentyuparancsok-es-beallitasok.md)
18. [Hibaelhárítás és GYIK](18-hibaelharitas.md)

### Fejlesztőknek
- [Fejlesztői dokumentáció](fejleszto/README.md): architektúra, valós idejű audio, tesztek, eszközök, hozzájárulás

---

## Gyors út: az első hang 5 perc alatt

1. Indítsd el az appot ([1. fejezet](01-telepites.md)), és a fejléc **AUDIO** menüjében ellenőrizd a kimeneti eszközt.
2. Nyisd ki az alsó fiókban a **KEYBOARD** fület, vagy dugd be a MIDI billentyűzetedet.
3. Válassz egy réteget (L1), és a **PRESET** léptetővel (◀ ▶) próbálj ki néhány hangot ([8. fejezet](08-presetek.md)).
4. Nyomd meg a **PLAY** gombot: a betöltött pattern elindul ([10. fejezet](10-szekvencer.md)).
5. Tekerd a **CUTOFF**, **REVERB** és **SHIMMER** gombokat, és figyeld a spektrumanalizátort.

[Következő: Telepítés →](01-telepites.md)

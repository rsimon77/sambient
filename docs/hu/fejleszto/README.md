# Sambient – fejlesztői dokumentáció

A Sambient egy önálló macOS ambient szintetizátor (C# / .NET 11, Avalonia 11.3, PortAudioSharp2, DryWetMIDI, xUnit).
Ez a rész a kódot módosítani, bővíteni vagy hibát keresni szándékozóknak szól. A felhasználói oldalt a
[Felhasználói kézikönyv](../README.md) tárgyalja.

## Tartalom

| Fájl | Miről szól |
|---|---|
| [architektura.md](architektura.md) | projektek, függőségi irány, adatfolyam (UI → motor → hang), szekvenszer, projektkezelés, MIDI, App MVVM |
| [valos-ideju-audio.md](valos-ideju-audio.md) | az audio callback szabályai, kattogásmentesség, wavetable-ök, paraméter-görbék, polifónia |
| [tesztek-es-eszkozok.md](tesztek-es-eszkozok.md) | tesztprojektek, headless UI-tesztek, konvenciók, `tools/*` parancssori eszközök |
| [hozzajarulas.md](hozzajarulas.md) | munkafolyamat, új paraméter felvétele lépésről lépésre, a publikus repó szabályai |

Meglévő angol / vegyes nyelvű dokumentumok a repóban:

- [PLAN.md](../../../PLAN.md) – a teljes terv magyarul (célok, DSP-részletek, mérföldkövek; egyes részei már túlhaladottak, lásd [architektura.md](architektura.md)).
- [README.md](../../../README.md) – angol rövid áttekintés és állapotsor.
- [docs/launchkey-mk3-daw-protocol.md](../../launchkey-mk3-daw-protocol.md) – a Launchkey MK3 DAW-mód protokolljának jegyzetei.
- [docs/ambient-pattern-format.md](../../ambient-pattern-format.md) – a Ambient Ø Ø pattern-export (`.syx`) visszafejtett formátuma (az importer alapja, `src/Sambient.Seq/Import`).
- [docs/ui-redesign.md](../../ui-redesign.md) – a hardver-stílusú felület terve.

## Gyors start

Követelmény: .NET 11 SDK, macOS (Apple Silicon; a PortAudio CoreAudio-n keresztül szól, a MIDI CoreMIDI-n). A solution fájl a
repó gyökerében van: `Sambient.slnx`.

```bash
dotnet build Sambient.slnx          # a teljes solution: src/*, tests/*, tools/*
dotnet test Sambient.slnx           # mind a három tesztprojekt
dotnet run --project src/Sambient.App
```

Hasznos kapcsolók és eszközök:

```bash
# kimeneti audioeszközök listája (az App Program.cs-e kezeli, ablak nélkül)
dotnet run --project src/Sambient.App -- --list-audio-devices

# MIDI portok + Launchkey-felismerés, 10 másodpercig figyeli a bejövő üzeneteket
dotnet run --project tools/Sambient.MidiProbe -- --listen 10
```

A további eszközök (WaveDump, NoiseDump, PresetPack: a preset-csomag generátora és minőségi kapui, lásd a [21. fejezetet](../21-preset-csomagok.md)) leírása a [tesztek-es-eszkozok.md](tesztek-es-eszkozok.md) fájlban van.

Megjegyzések indításhoz:

- Az alkalmazás a felhasználói adatait a `~/Library/Application Support/Sambient` mappába (beállítások, MIDI-map, autosave) és a
  `~/Documents/Sambient` mappába (`.sambient` projektfájlok) írja (`src/Sambient.Control/AppDataPaths.cs`). Fejlesztés közben
  a `SAMBIENT_DATA_DIR` és `SAMBIENT_PROJECTS_DIR` környezeti változóval átirányítható, hogy a saját adataidat ne érintse.
- Ha a Mac kijelzője alszik, az Avalonia nem tud elindulni: az app hibaüzenettel, 2-es kilépési kóddal áll le
  (`src/Sambient.App/Program.cs`). Ébreszd fel a képernyőt, és indítsd újra.
- Az audio a hangmotor JIT-bemelegítése (`EngineWarmUp`) után indul, ezért a hang az ablak megjelenése után egy kis késéssel áll fel.
- A DSP-t tartalmazó projektek Debug módban is optimalizáltan fordulnak (`Directory.Build.props`), különben a callback költsége
  többszörös lenne, és kattogás jelentkezne; lásd [valos-ideju-audio.md](valos-ideju-audio.md).

## Hol kezdjem?

- Új paraméter vagy vezérlő felvétele: [hozzajarulas.md](hozzajarulas.md), „Új paraméter lépésről lépésre”.
- Hangmotor módosítása: előbb a [valos-ideju-audio.md](valos-ideju-audio.md) szabályait olvasd el (nincs allokáció, zár, I/O a callbackben).
- Hibakeresés kattogásra: a `tools/Sambient.WaveDump` `--click-audit` kapcsolója és a `tests/Sambient.Tests/ClickAuditTests.cs`.

---
[Fejlesztői tartalom](README.md) · [Felhasználói kézikönyv](../README.md)

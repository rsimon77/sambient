# 21. Preset-csomagok (`.sambientpack`)

A preset-csomag egyetlen fájl, amely **kész pattern-palette-eket** hordoz: minden réteg hangját, a hozzájuk tartozó lépéssorokat és a pattern-szintű beállításokat (tempó, reverb, effekt, GRAIN, hangolás, skála). A [16. fejezetben](16-hardver-import.md) leírt hardver-import a Sambient saját funkcióit (akkordmód, GRAIN, MIRAGE reverb, P-lockok) nem tudja szállítani; a `.sambientpack` igen, mert a Sambient saját palette-formátumát használja.

## 1. Csomag betöltése

1. **File → Import Preset Pack…** (a macOS menüsorban és a fejléc **FILE ▾** gombjában is ott van; nincs gyorsbillentyű).
2. Válaszd ki a `.sambientpack` fájl(oka)t (több is kijelölhető). A hardver-import menüpontja (**Import Ambient Ø preset…**) is elfogadja a `.sambientpack` fájlokat, a fájlt a kiterjesztése alapján ismeri fel.
3. Megnyílik az **Import preset pack** ablak. Minden sor egy palette: név, kategória és leírás látszik, a tooltip a címkéket is mutatja. A pipa nélküli sorok kimaradnak.
4. Válaszd ki a célt:
   * **Next free user slots (banks 5–8)** (alapértelmezett): a palette-ek a felhasználói bankok első szabad (`INIT` nevű) helyeire kerülnek, sorban. Semmi sem íródik felül.
   * **Starting at bank / slot**: megadott helytől kezdve. A már használt helyek felülíródnak, ezt a program külön megerősítteti (**Overwrite palettes?**).
5. **Import**: a palette-ek bekerülnek a projektbe, a projekt módosítottnak jelölődik (mentésig nem íródik fájlba). Utána úgy jelennek meg a pattern-bankban, mint az importált hardver-patternek: bank / slot választóval vagy a Pattern Browserrel hívhatod elő őket, a **PLAY** pedig elindítja.

Ha a csomag nagyobb, mint a szabad hely (a négy felhasználói bank 64 helyet ad), a fennmaradó palette-ek „did not fit" jelzéssel kimaradnak; ilyenkor a pipákkal válogass, vagy a megadott kezdőhellyel írj felül.

Hibás fájl (nem JSON, ismeretlen formátum, túl új verzió) esetén a program hibasort ír ki az ablakban, és a projekt nem változik. Egy-egy sérült palette kimarad (figyelmeztetéssel), a többi betöltődik.

## 2. A formátum

A `.sambientpack` UTF-8 kódolású JSON:

```json
{
  "format": "sambient-preset-pack",
  "version": 1,
  "name": "Sambient Presets Vol. 1",
  "author": "Sambient",
  "description": "…",
  "presets": [
    { "name": "ABYSSAL", "category": "AMBIENT", "tags": ["drone", "dark"], "description": "…",
      "palette": { "format": "sambient-pattern", "version": 1, "...": "..." } }
  ]
}
```

* A fejléc: `format` (mindig `sambient-preset-pack`), `version` (jelenleg 1), `name`, `author`, `description`.
* Egy preset: `name` (a palette LCD-neve, 4–8 karakter), `category`, `tags`, `description` és a `palette`, amely **ugyanaz a JSON**, amit a Sambient egy palette-ről ment (`sambient-pattern`). A paramétereket név szerint tárolja, ezért új paraméter hozzáadása nem töri el a régi csomagokat.
* Betöltéskor a tartományon kívüli értékek a megengedett tartományra vágódnak, az ismeretlen mezők kimaradnak.
* Egy csomagban legfeljebb 128 preset és 16 MB fájlméret lehet.

## 3. Sambient Presets Vol. 1

A `presets/Sambient-Presets-Vol1.sambientpack` 30 eredeti palette-et tartalmaz (ambient, filmzenei, relaxációs, természeti, downtempo és álmodozó hangulatban). Mindegyik mind a négy réteget használja (3 szintetizátor + NOISE), és a **PLAY** után azonnal szól valami szép.

A csomag kihasználja a szintetizátor képességeit: mind a hat struktúrát, a legtöbb hullámformát, mindkét LFO-t és a MOD-ot, mind az öt hangmódot (POLY, MONO, LEGATO, UNISON, ARP), az akkordmódot (diatonikus és akkordpad-stílusok, voicingok, fordítás, skála), a hangolási rendszereket, a GRAIN send-et (többféle patch, A/B makró, szinkron, →REV), mind a 10 reverb-típust (köztük MIRAGE) és a SHIMMER send-et, a mester-effekteket, valamint a szekvenszer P-lockjait, valószínűségeit, RND STEP-jét és eltérő hosszú sávjait (poliritmikus, folyamatosan változó hurkok). A tempók 55 és 96 BPM között vannak, és a palette-ek hangereje egységes (kb. −20,5 dBFS RMS).

| Név | Stílus | BPM | Hangnem |
|---|---|---|---|
| ABYSSAL | ambient | 55 | D moll |
| STRATUS | ambient | 56 | F lűd |
| HALCYON | ambient | 60 | A dúr pentaton |
| LONGWAVE | ambient | 56 | E dór |
| INFRARED | ambient | 55 | G moll |
| SOLSTICE | ambient | 60 | Esz dúr |
| HORIZON | filmzenei | 60 | C moll |
| UNREST | filmzenei | 66 | A moll |
| ELEGY | filmzenei | 62 | D moll |
| ASCEND | filmzenei | 72 | F lűd |
| NEBULA | filmzenei | 58 | D lűd |
| VELVET | relax | 60 | F dúr |
| SUNDAY | relax | 70 | G mixolíd |
| AMBERGLO | relax | 66 | B dúr |
| LULLABY | relax | 62 | C dúr pentaton |
| SERENITY | relax | 58 | A dór |
| RAINFALL | természet | 64 | E moll pentaton |
| FJORD | természet | 56 | D dór |
| MEADOW | természet | 72 | G dúr pentaton |
| EMBERS | természet | 60 | A moll |
| DEEPWOOD | természet | 58 | C dúr (Solfeggio) |
| LOWTIDE | downtempo | 84 | A moll |
| NIGHTBUS | downtempo | 90 | Cisz moll |
| DUSKWALK | downtempo | 80 | E dór |
| HAZYDAYS | downtempo | 96 | F dúr |
| SLOWBURN | downtempo | 88 | G moll |
| LUCID | álmodozó | 74 | A lűd |
| CLOUDNIN | álmodozó | 66 | E dúr pentaton |
| MOONPOOL | álmodozó | 62 | D moll pentaton |
| DAYDREAM | álmodozó | 70 | C lűd |

Tippek:
* A HORIZON lassan nő be (a hang 5 másodpercen belül kinyílik): ez szándékos.
* A természeti palette-ekben a NOISE-réteg a főszereplő (eső, tenger, szél, tűz, erdő); a hangfájlok nélkül is a Sambient beépített textúráit használják.
* A downtempo palette-ek ütemét a NOISE-réteg zajlökései adják (a lépésenkénti WAVE / szűrő P-lockok választják ki, melyik „dob" szól). A ritmust a NOISE-réteg lépéssorában szerkesztheted.
* A palette-ek közös hangerőszintre vannak állítva; a saját rétegeket a pattern **LEVEL** gombjával és a rétegszintekkel igazíthatod.

## 4. A csomag újragenerálása és saját csomag készítése

A csomagot a `tools/Sambient.PresetPack` konzolprogram állítja elő (a 30 palette kódból épül, presetenként egy metódus és egy megjegyzés az ötletről):

```bash
dotnet run -c Release --project tools/Sambient.PresetPack                      # a .sambientpack fájl újraírása
dotnet run -c Release --project tools/Sambient.PresetPack -- --report          # minőségi kapuk + táblázat
dotnet run -c Release --project tools/Sambient.PresetPack -- --render-demos /tmp/sambient-demos
```

A `--report` presetenként offline renderel (hangeszköz nélkül), és ellenőrzi: nincs NaN / Inf, a csúcs −1 dBFS alatt van, az RMS −24 és −16 dBFS között, az első hang 2 másodpercen belül megszólal (lassú felfutású presetnél 5 másodpercen belül), a polifónia a 34 oszcillátoros kereten belül marad, minden hang a deklarált skálában van, és minden réteg önmagában is hallható. Ugyanezeket a kapukat egy xUnit-teszt is ellenőrzi a becommitolt csomagon. Saját csomagot a `PresetPackFile` osztállyal (`Sambient.Seq`) írhatsz: egy `PresetPack` példányba tedd a `PackPreset` elemeket, és hívd a `PresetPackFile.Write`-ot.

[← Előző](20-grain.md) · [Tartalom](README.md)

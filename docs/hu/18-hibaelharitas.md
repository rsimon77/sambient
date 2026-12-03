# 18. Hibaelhárítás

Ha valami nem úgy működik, ahogy várod, itt a gyakori problémák tünetek szerint, lépésről lépésre. A fejezet végén rövid GYIK is van.

## 1. Nincs hang

Menj végig a jelút mentén, kintről befelé:

1. **Kimeneti eszköz.** Nyisd meg a fejléc **AUDIO ▾** panelét: az **OUTPUT DEVICE** a megfelelő hangkártya / fejhallgató-e? Az állapotsor (`48000 Hz, 512 frames, latency … ms`) azt mutatja, hogy a stream fut. Ha `No output device` vagy `Audio error: …` áll ott, a program nem tudta megnyitni az eszközt: válassz másikat a listából. A választott eszközt a program megjegyzi. Ha indításkor nincs csatlakoztatva, az alapértelmezett kimenet szól, és az állapotsor végén megjelenik: `saved output "…" not found, using …`. Csatlakoztasd az eszközt, és válaszd ki újra, vagy indítsd újra a programot.
2. **A rendszer hangereje és az eszköz.** A macOS hangereje nincs lenémítva, és a megfelelő kimenetre megy-e a hang?
3. **MASTER VOL.** A fejléc nagy gombja: 0 = néma, középállás = 0 dB. Ha lenn van, húzd fel.
4. **Pattern szint (PTN LVL)** és a **reverb / FX**: ha a pattern szintje 0, semmi nem szól.
5. **A réteg.** A rétegcsíkon: a **LEVEL** nincs-e lenn, és nincs-e a réteg elnémítva (ha van ilyen kapcsolója)? Nézd meg a **PAN**-t is. A hangszínszerkesztőben a szűrő (CUTOFF) ne legyen teljesen zárva, az ATTACK ne legyen túl hosszú.
6. **Hang érkezik-e?** A zongora lenyomásakor a **Hangok** (voices) számláló a státuszsorban nő-e? A szintjelző mozog-e? Ha igen, a hang megvan, a gond az 1–5. pontban van. Ha nem: a hang nem ér a réteghez (lásd MIDI-nél: csatornák).
7. **Classic polyphony budget.** Ha az AUDIO ▾ panelen be van kapcsolva, és betelt a 34 oszcillátoros keret, a legalacsonyabb prioritású réteg hangjait elnémítja a program. Kapcsold ki.
8. **NOISE réteg.** Ha az L4 WAVE-je **LN.IN**, a réteg csak akkor szól, ha a hangbemenet fut (SAMPLING fül), és a billentyűzet nem játszik rajta.
9. **Lejátszás.** Ha a szekvenszert vártad, ellenőrizd, hogy a lejátszás fut-e (`Szóköz`).

## 2. Pattogás, kattogás, kihagyás

A leggyakoribb ok: a hangkártya puffere túl kicsi a géped aktuális terhelésére.

* Nyisd meg az **AUDIO ▾** panelt, és növeld a **BUFFER SIZE**-t (128 → 256 → 512 → 1024). A kompromisszum: kisebb puffer kisebb késleltetés, de pattogásra hajlamosabb; nagyobb puffer megbízható, de lomhább. Az alap 512 frame (≈ 10,7 ms).
* Zárj be más, processzort terhelő programokat. A böngésző, videóhívás, nagy DAW-projektek mind hatnak.
* Csökkentsd a terhelést: kevesebb szólamú (UNISON, hosszú ARP) réteg, kisebb polifónia; a **Classic polyphony budget** bekapcsolása korlátozza az egyszerre szóló oszcillátorokat.
* Fejhallgatós vagy USB-s hangkártyánál próbálj másik USB-portot, kerüld a hubokat.

### A kiesésszámláló

A program számolja a hangkimenet akadásait:

* Ha legalább egy előfordult, az állapotsorban piros **⚠ n DROPOUTS** jelzés jelenik meg.
* Az **AUDIO ▾** panel **DROPOUTS** részén látod a részleteket:
  * `late`: a hangkártya a vártnál később kérte a következő puffert;
  * `underflow`: a meghajtó kifogyott a hangadatból;
  * **Peak render**: a hangmotor leghosszabb számítási ideje egy pufferre, a puffer hosszához mérve.
* A **RESET** gomb nullázza a számlálókat. Eszköz- vagy pufferváltáskor maguktól is nullázódnak.

Így könnyen kipróbálhatod, segít-e egy nagyobb puffer.

* Ha a **Peak render** 100 % közelében vagy fölötte van, a motor nem bír a terheléssel: csökkentsd a szólamszámot, vagy növeld a puffert.
* Ha a Peak render alacsony, de mégis sok a `late`, a rendszer más része (másik program, energiatakarékosság, USB) akasztja meg a hangot.

## 3. A MIDI-eszköz nem található

1. A **MIDI** fülön nézd meg az állapotsort és az **INPUTS** listát. Megjelenik az eszköz? Ha nem, nyomd meg a **RESCAN** gombot, vagy húzd ki és dugd vissza (a program kétmásodpercenként magától is ellenőriz).
2. Ha az eszköz a listán van, de nincs **kipipálva**: jelöld ki. (Ha a Launchkey-t egyszer kézzel módosítottad a bemeneti listán, a program többé nem nyitja meg magától.)
3. A port neve `not connected`: az eszköz ki van húzva, de a beállításod emlékszik rá; visszadugáskor újra megnyílik.
4. **Foglalt port.** Egy másik program (DAW, MIDI-monitor) kizárólagosan használhatja az eszközt. Zárd be, majd RESCAN.
5. **Nem szól a billentyű, de a MIDI-eszköz látszik.** A fül alján a **LAST:** sor mutatja az utolsó beérkezett üzenetet. Ha ott megjelenik a hang (pl. `Note on 60 vel 100 (ch 1 -> L1)`), az üzenet megérkezett; ha `ignored` áll mellette, a csatornabeállítások szűrik ki (**L1 – L4**, **AUTO** csatorna). Állítsd az AUTO-t `ANY`-re.
6. **Launchkey DAW-portja.** A DAW-port hangjait a program figyelmen kívül hagyja: a billentyűk a MIDI-porton jönnek.
7. **Egy gomb nem hat.** A knobok a CC-térkép szerint működnek: használd a **MIDI Learn**-t (jobb klikk a knobon), vagy nézd meg a LAST sorban, melyik CC jön.
8. **A knob nem mozdítja a paramétert.** Ha a **LATCH** be van kapcsolva, a fizikai gombnak előbb el kell érnie a tárolt értéket (a knobon nyíl mutatja, merre kell tekerni). Kapcsold ki a LATCH-et, ha ugrást akarsz.
9. **Hang ragad.** Kapcsold be az **RX.AS**-t, ha az eszköz Active Sensinget küld, vagy válaszd le és csatlakoztasd újra az eszközt (ilyenkor a program minden hangot elenged).

## 4. A line in nem ad hangot

* Nyomd meg a **START INPUT** gombot (a bemenet mindig kikapcsolva indul).
* Nézd az állapotsort. Ha a bemenet csak csendet ad, macOS-en valószínűleg megtagadtad a **Mikrofon** hozzáférést: engedélyezd a **Rendszerbeállítások › Adatvédelem és biztonság › Mikrofon** alatt (arra az alkalmazásra, amelyből a Sambient-et indítod), és válaszd ki újra a bemenetet.
* A GAIN ne legyen MUTE-on. A szintmérőnek mozognia kell.
* Visszacsatolás (sípolás)? Használj fejhallgatót, vagy vedd vissza a GAIN-t. Részletek: [15. fejezet](15-sampling-es-line-in.md).

## 5. A program nem indul el

### „Display is asleep or unavailable"

Ha a képernyő alszik (vagy nincs elérhető kijelző), az Avalonia grafikus keretrendszer nem tudja elindítani a megjelenítést. A program ezt előre észleli, a következő üzenetet írja a konzolra, és **2-es kilépési kóddal** kilép:

```
Display is asleep or unavailable – wake the screen and start Sambient again
```

Ébreszd fel a képernyőt, és indítsd újra a programot. Ez jellemzően akkor történik, ha távolról (SSH, ütemezett feladat) vagy lezárt kijelzővel indítod.

### A projekt nem töltődik be

Ha az utoljára használt projektfájl sérült vagy hiányzik, a program a `Default.sambient` projektre esik vissza, vagy újat kezd, és egy üzenetablakban (**Project**) megmondja az okot. A projektek mentésekor az előző változat `.bak` fájlként megmarad a `.sambient` fájl mellett: másold vissza a `.bak`-ot `.sambient` néven, ha a legutóbbi mentés hibás.

## 6. Összeomlás után: helyreállítás

Amíg a projekten van nem mentett változás, a program kb. **2 percenként** automatikus biztonsági mentést készít az adatmappába (`autosave.sambient`, `autosave.json`). A normális kilépés, mentés vagy a változások szándékos eldobása törli.

Ha a program nem szabályosan állt le (összeomlás, áramkimaradás), a következő indításkor megjelenik a **Restore unsaved changes?** ablak: _„Sambient found an automatic backup of …, newer than the saved file. This usually means the app did not quit cleanly."_

* **Restore:** visszaállítja a nem mentett változásokat (az állapotsorban: `Restored unsaved changes`). Mentsd el rögtön.
* **Discard:** eldobja a biztonsági mentést; a projekt a legutóbb mentett állapotban marad.

## 7. Hol vannak a fájljaim és a naplók?

| Mi | Hely |
|---|---|
| Beállítások (`settings.json`), CC-térkép (`midimap.json`), automatikus mentés | `~/Library/Application Support/Sambient/` |
| Projektek | `~/Documents/Sambient/` (alap: `Default.sambient`) |
| Napló | A program **nem ír naplófájlt**. A hibaüzenetek a felületen jelennek meg (állapotsor, `Audio error: …`, `MIDI error: …`, üzenetablakok); a konzolos üzenetek (pl. a kijelző-hiba) a terminálba kerülnek, ha onnan indítod. |

A teljes leírást a [17. fejezet](17-billentyuparancsok-es-beallitasok.md) tartalmazza (köztük a `SAMBIENT_DATA_DIR` és `SAMBIENT_PROJECTS_DIR` környezeti változókat).

Az elérhető audioeszközöket a program kilistázza a terminálban:

```
dotnet run --project src/Sambient.App -- --list-audio-devices
```

## 8. Beállítások visszaállítása

Ha furcsa viselkedést tapasztalsz, a beállítások alaphelyzetbe állításához:

1. **Lépj ki** a Sambient-ből.
2. Nyisd meg a `~/Library/Application Support/Sambient/` mappát.
3. Nevezd át (vagy mozgasd máshová) a `settings.json` fájlt: indításkor új, alapértékekkel jön létre. Ez nem érinti a projektjeidet.
4. Ha csak a MIDI-hozzárendeléseket akarod visszaállítani, a `midimap.json`-nel tedd ugyanezt: új indításkor az ideiglenes alapértelmezett CC-térkép (CC 21–28) jön létre.

A projektfájlokhoz (`~/Documents/Sambient/`) ne nyúlj, ha nem akarsz zenét elveszíteni: azok a palette-eket, a láncot, a saját mintákat és a projektbeállításokat tartalmazzák.

Tipp: a `settings.json` mentése előtt készíts másolatot, ha később vissza akarod hozni a régi beállításokat.

## 9. Az importált LIVEN Ambient Ø pattern máshogy szól

Ez várható. Az import közelítés: a Sambient saját hullámformái és zajmintái eltérnek a készülékétől, a hangolás mindig egyenletes (EQUA), a valószínűség 100 %, a legtöbb paraméterzár (P-lock) és néhány bizonytalan paraméter nem vagy csak hozzávetőlegesen kerül át. Részletek és a teendők: [16. fejezet](16-hardver-import.md).

## 10. GYIK

**A program mindig kikapcsolt hangbemenettel indul. Miért?**
Biztonsági okból: így nem keletkezhet váratlan visszacsatolás vagy mikrofon-hozzáférés. Indítsd el kézzel a SAMPLING fülön.

**Hova mentsem a projektemet?**
Bárhová; az alap mappa a `~/Documents/Sambient/`. A saját mintákat is tartalmazza a `.sambient` fájl.

**Elveszik a munkám, ha összeomlik a program?**
Nem feltétlenül: a program 2 percenként automatikusan menti a nem mentett változásokat, és indításkor felajánlja a visszaállítást. Mentsd magad is gyakran (`Cmd+S`).

**Miért nem tudom állítani a BPM-et?**
Ha a MIDI fülön az óra-forrás **MIDI**, a tempót a külső óra adja. Állítsd vissza **INT**-re.

**A knobom nem mozdul a MIDI-kontrollerről.**
Lásd a 3. részt (LATCH, MIDI learn, CC-térkép).

**Mit jelent a „Waiting for clock"?**
A program külső MIDI-órát követ, de még nem érkezett elég óra-impulzus. Indítsd el a külső eszköz lejátszását, és ellenőrizd az óra bemeneti portját.

**Működik a Launchkey pad-módja (padok = lépések)?**
Még nem: a DAW-mód tervezett, de nincs megvalósítva. A Launchkey ma sima MIDI-billentyűzetként és kontrollerként használható (14. fejezet).

**Hova jelentsem a hibát?**
A projekt fejlesztői dokumentációjában (lásd alább) megtalálod a hozzájárulás módját.

---

[← Előző](17-billentyuparancsok-es-beallitasok.md) · [Tartalom](README.md) · [Következő →](fejleszto/README.md)

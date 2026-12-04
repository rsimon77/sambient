namespace Sambient.App.Tips;

public static partial class HelpTexts
{
    private static void AddFluxy()
    {
        Hu("structure.flux", "FLUXY",
            "Szeletelt mintás oszcillátor: a rétegben egy rövid hangszerfelvétel (forrás) szól 256 időszeletre vágva. A POSITION (HARMONIC gomb) választja ki, hol jársz a felvételben, a SCAN RATE / SCAN WIDTH (MOD) pedig lassan végigsöpri a szeleteket, így a hang folyamatosan változik, közben minden szelet végtelenül ismétlődik (loop), tehát a hang a végtelenségig kitartható. A WAVE itt az al-oszcillátor (sub) hullámformája, a BALANCE a minta és az al-oszcillátor aránya. A forrás a SRC listából választható: 12 gyári hang és 8 saját WAV (U1–U8). Polifónia-keretben 3 oszcillátornak számít.");

        Hu("flux.src", "SRC (FLUXY forrás)",
            "A FLUXY réteg hangforrása: 12 gyári, kódból szintetizált hangszerhang (BOW1 … DUST), majd a saját WAV-helyek U1–U8 (a fájl nevével, üres helyen kötőjellel). Új hang szólaláskor az új forrást használja, a már szóló hangok a régivel fejezik be. Üres U hely esetén csak az al-oszcillátor szól.");
        string[] src =
        [
            "BOW1 – hegedű (A3): fényes, karcos vonóhang vibrátóval, a vonó a bridge mellől a lágy helyzet felé csúszik. A szeletek a karcos–lágy átmenetet járják be.",
            "BOW2 – cselló (E2): mély, mellkasi rezonanciájú vonós hang erős vonónyomással, lágyból fényes, csikorgó hangszínbe csúszva.",
            "PLUCK – pengetett gitár (G3), háromszor újrapengetve más-más ponton, fás hangtesttel. A szeletek a pengetések és a lecsengések között járnak.",
            "HARP – hárfa (G4): nagyon fényes, ujjal pengetett hang újrapengetésekkel, együtt rezgő (szimpatikus) húrokkal és csillogó hangtesttel.",
            "BREATH – leheletes fuvola (A4): erős levegőzaj és chiff, a hang suttogásból fényes, gazdag hangba nő. A REED (klarinét) páratlan harmonikusaitól a levegőzaj és a páros harmonikusok különböztetik meg.",
            "REED – klarinét (A3): páratlan harmonikusok, lágy hangból búgó, nádnyelves hangba nő, közben kivilágosodik.",
            "BELL – kolomp- vagy harangszerű fémes hang. Hangmagasság nélküli (C4 alapra hangolva): az ütés fényes zöngéje a mély zengésbe csendesül.",
            "GLASS – dörzsölt üveg (C5): enyhén nyújtott felső rezgések lebegő párokban, mindegyik lassan hullámzik, a hang folyamatosan csillámlik.",
            "CHOIR – sötét „úú” kórus (A3): hat elhangolt hang széles kórus-lebegéssel, a magánhangzó „úú” és „óó” között lélegzik. Valódi énekfelvételt nem tartalmaz.",
            "VOWEL – énekelt magánhangzó (E3), amely i-ből e-n, a-n, o-n át u-ba alakul át, erős vibrátóval. A szeletek söprése a magánhangzót morfolja.",
            "TINE – elektromos zongora / acélnyelves hangszer (A3): ütés-koppanás, kitartó harangszerű felhangok és tremolo.",
            "DUST – elhangolt pad-akkord (C–G–C) vonós hangokból, ropogó, szemcsés zajréteggel.",
        ];
        for (int i = 0; i < src.Length; i++)
            Hu("flux.src." + (i + 1), "FLUXY forrás · " + src[i].Split(' ')[0],
                src[i] + " A forrás kódból szintetizált, nem tartalmaz külső felvételt.");
        Hu("flux.src.user", "FLUXY forrás · saját WAV (U1–U8)",
            "Saját WAV-fájl helye. A kiválasztott hely neve a betöltött fájl neve (legfeljebb 8 karakter), üres helyen kötőjel áll. A LOAD gombbal tölthetsz be fájlt: monóra keveri, 32 kHz-re konvertálja, legfeljebb az első 8 másodpercet használja, majd szeletekre vágja. A hang a projekttel együtt mentődik. A ROOT az az alaphang, amelynél a fájl változatlanul szól.");

        Hu("flux.load", "LOAD (WAV betöltése)",
            "WAV-fájl betöltése a kiválasztott saját helyre (U1–U8); ha gyári forrás van kiválasztva, az első üres helyre kerül. A betöltés a háttérben fut, közben a program nem akad. Hibás, túl rövid (0,25 s alatti) vagy néma fájlnál hibaüzenetet kapsz a státuszsorban, és semmi sem változik.");
        Hu("flux.clear", "CLEAR (hely törlése)", "A kiválasztott saját hely (U1–U8) kiürítése a projektből. A gyári források nem törölhetők.");
        Hu("flux.root", "ROOT (alaphang)",
            "Az a hang, amelynél a betöltött fájl változatlan hangmagassággal szól; a billentyűk ehhez képest transzponálják. Betöltéskor az elemzés megpróbálja felismerni, hangmagasság nélküli hangnál C4. Ha a felismerés mellément, itt javíthatod: a módosítás az új hangok számára azonnal érvényes.");
        Hu("flux.info", "FLUXY forrás adatai", "A kiválasztott forrás hossza (másodperc), alaphangja, és hogy van-e felismerhető hangmagassága. Üres helynél a teendőt írja ki.");

        Hu("flux.loop.label", "LOOP (ismétlés hossza és átúsztatása)",
            "Mekkora darabot ismétel a szelet, és mennyi ideig úszik át az ismétlés vége az elejébe. Rövidnél a szelet egyetlen, hullámtábla-szerű periódus-csoport (állandó, tiszta hangszín), hosszabbnál a hangszer természetes mozgása (vibrátó, lebegés, levegőzaj, kórus-lebegés) is megmarad. Váltáskor a hang 5 ms alatt úszik át, nem kattan.");
        Hu("flux.loop.0", "LOOP · SHORT", "Kb. 20 ms-os ismétlés, 5 ms átúsztatással: feszes, hullámtábla-szerű, állandó hangszín. Hangmagasságot őrző forrásoknál a legtisztább, de a hang mozgása elvész.");
        Hu("flux.loop.1", "LOOP · MED", "Kb. 150 ms-os ismétlés, 20 ms átúsztatással: a vibrátó, a lebegés és a zaj nagy része megmarad. Alapérték, a legtöbb forráshoz ez illik.");
        Hu("flux.loop.2", "LOOP · LONG", "Kb. 420 ms-os ismétlés, 60 ms átúsztatással: a hangszer lassú mozgása (vibrátó, kórus-lebegés, levegőzaj) teljesen megmarad; puha, élő hang, de az ismétlés néha hallható lüktetés lehet.");
        Hu("flux.onset.label", "ONSET (természetes hangindítás)",
            "Bekapcsolva (ON) minden új hang a forrás valódi kezdetével indul (a pengetés, harangütés, lélegzet-indítás vagy vonókezdés), majd kb. 80 ms után 120 ms alatt átúszik a SCAN pozíciónál ismétlődő szeletbe. Kikapcsolva (OFF) a hang rögtön a szeletben indul, ez tiszta, folyamatos hangszínt ad (pad, drón). Csak az új hangokra hat.");
        Hu("flux.onset.0", "ONSET · OFF", "A hang közvetlenül az ismétlődő szeletben indul: nincs természetes ütés vagy lélegzet-kezdés, a hangszín azonnal a SCAN pozíció szerinti.");
        Hu("flux.onset.1", "ONSET · ON", "A hang a forrás saját kezdetével indul (kb. 200 ms), és onnan úszik át a szeletbe; így a pengetett, ütött, fúvott hangok jellegzetes indulása megmarad. Alapérték.");
        Hu("flux.subocct.label", "SUB OCT (al-oszcillátor oktáv)",
            "Az al-oszcillátor (sub) eltolása a hanghoz képest −2 … +2 oktáv között. Az átállás 5 ms alatt csúszik át, nem kattan.");
        Hu("flux.subocct", "SUB OCT", "Az al-oszcillátor oktáveltolása: −2 két oktávval mélyebb, 0 egyező, +2 két oktávval magasabb. A SMP<>SUB (BALANCE) gombbal keverheted a mintához.", "−2 … +2 oktáv");

        // ---- the OSC / MOD knobs while FLUXY is the structure
        Knob("knob.harmonic.flux", "POSITION · FLUXY",
            "A szelet helye a felvételben: 0 az első, 127 az utolsó (256 szeletből). Folyamatosan állítható, a szomszédos szeletek közt átúszik, így kézzel vagy LFO-val simán söpörhető. A MOD (SCAN) ezt a pozíciót ringatja a SCAN WIDTH mértékével.", "0 – 127");
        Knob("knob.pitch.flux", "PITCH · FLUXY",
            "A minta (a forrás) hangmagasságának eltolása a hanghoz képest: ±12 félhang, 5 centes lépésekben. Az al-oszcillátor nem követi, az a hangot követi.", "-12 … +12 félhang");
        Knob("knob.detune.flux", "SUB DET · FLUXY",
            "Az al-oszcillátor finomhangolása a mintához képest: ±50 cent (négyzetes görbe: középen finom). Kis értéken lassú lebegést ad a minta és az al-oszcillátor között.", "±50 cent");
        Knob("knob.balance.flux", "SMP<>SUB · FLUXY",
            "A minta és az al-oszcillátor aránya (egyenlő teljesítményű): balra csak a minta, jobbra csak az al-oszcillátor szól. Az al-oszcillátor 6 dB-lel a minta alatt van, így középen (CNTR) is a forrás vezet; a természetes hangzáshoz tartsd balra (kb. 20–30). A WAVE választja az al-oszcillátor hullámformáját, a SUB OCT az oktávját.", "CNTR = 63,5");
        Knob("knob.modrate.scan", "SCAN RATE · FLUXY",
            "A söprés sebessége a szeleteken át: a MOD LFO sebessége (tempóhoz is köthető). Az útvonalat a MOD SHAPE adja: a fűrész felfelé, a fordított fűrész lefelé, a háromszög oda-vissza söpör; a RampDown a „backtide”: visszafelé söpör, miközben a közép ciklusonként előre csúszik. A söprés a felvétel két végén visszapattan.", "0,02 – 30 Hz");
        Knob("knob.moddepth.scan", "SCAN WIDTH · FLUXY",
            "A söprés szélessége a POSITION körül: 0 = egyetlen szeleten áll (fagyasztott), 127 = a teljes forrást bejárja. Alacsonyan finom hangszín-mozgás, magasan nagy átalakulás a forrás elejétől a végéig.", "0 – 127");
    }
}

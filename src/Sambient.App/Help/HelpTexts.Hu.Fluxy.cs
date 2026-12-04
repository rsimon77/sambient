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
            "BOW1 – vonóval megszólaltatott húr, lassú, meleg hangerő-hullámzás (A3). A szeletek a vonónyomás és a vonósebesség változását járják be.",
            "BOW2 – mély vonós hang (E2), erős vonónyomással, érdes, csikorgó vonóhanggal.",
            "PLUCK – pengetett húr (G3), hosszan csengő lecsengéssel. A szeletek az ütéstől a halk lecsengésig mennek.",
            "HARP – hárfaszerű, ujjal pengetett hang (G4), világos hangszín, rövidebb lecsengés.",
            "BREATH – leheletes fuvolaszerű hang (A4), lassú fúvóerő-hullámzással és levegős zajjal.",
            "REED – lágy nádnyelves, harmónium-szerű hang (A3), lassan felerősödő, páratlan felharmonikusokkal.",
            "BELL – kolomp- vagy harangszerű fémes hang. Hangmagasság nélküli (C4 alapra hangolva): az ütés fényes zöngéje a mély zengésbe csendesül.",
            "GLASS – üveg-harmonika jellegű, csillámló hang (C5), a felső rezgések idővel beúsznak.",
            "CHOIR – énekhangszerű „áá” kórus (A3), négy kissé elhangolt hang, váltakozó belépésekkel. Valódi énekfelvételt nem tartalmaz.",
            "VOWEL – énekelt magánhangző, amely a-ból o-n át u-ba alakul át (E3). A szeletek söprése a magánhangzót morfolja.",
            "TINE – elektromos zongora / acélnyelves hangszer (A3): ütés-koppanás, majd lassú, harangszerű lecsengés.",
            "DUST – elhangolt pad-akkord (C–G–C) vonós hangokból, ritkás, szemcsés zajréteggel.",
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

        Hu("flux.loop.label", "LOOP (ismétlés-átúsztatás)",
            "A szeletek ismétlődésének (loopjának) átúsztatási hossza: rövidebbnél pontosabb, tisztább ismétlés, hosszabbnál puhább, elmosódottabb folytonosság.");
        Hu("flux.loop.0", "LOOP · SHORT", "Rövid átúsztatás (kb. 5 ms): feszes, pontos ismétlés, hangmagasságot őrző forrásoknál a legtisztább.");
        Hu("flux.loop.1", "LOOP · MED", "Közepes átúsztatás (kb. 20 ms): jó alapérték a legtöbb forráshoz.");
        Hu("flux.loop.2", "LOOP · LONG", "Hosszú átúsztatás (kb. 60 ms): puha, elmosódott ismétlés, zajos és hangmagasság nélküli forrásoknál a legsimább.");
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
            "A minta és az al-oszcillátor aránya (egyenlő teljesítményű): balra csak a minta, jobbra csak az al-oszcillátor szól, középen (CNTR) egyforma erősséggel. A WAVE választja az al-oszcillátor hullámformáját, a SUB OCT az oktávját.", "CNTR = 63,5");
        Knob("knob.modrate.scan", "SCAN RATE · FLUXY",
            "A söprés sebessége a szeleteken át: a MOD LFO sebessége (tempóhoz is köthető). Az útvonalat a MOD SHAPE adja: a fűrész felfelé, a fordított fűrész lefelé, a háromszög oda-vissza söpör; a RampDown a „backtide”: visszafelé söpör, miközben a közép ciklusonként előre csúszik. A söprés a felvétel két végén visszapattan.", "0,02 – 30 Hz");
        Knob("knob.moddepth.scan", "SCAN WIDTH · FLUXY",
            "A söprés szélessége a POSITION körül: 0 = egyetlen szeleten áll (fagyasztott), 127 = a teljes forrást bejárja. Alacsonyan finom hangszín-mozgás, magasan nagy átalakulás a forrás elejétől a végéig.", "0 – 127");
    }
}

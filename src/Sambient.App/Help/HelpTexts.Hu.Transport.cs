namespace Sambient.App.Tips;

public static partial class HelpTexts
{
    /// <summary>Keyboard shortcuts listed in the "?" popover: (keys, description).</summary>
    public static IReadOnlyList<(string Keys, string Text)> ShortcutLines => Language == "en" ? ShortcutLinesEn : ShortcutLinesHu;

    private static readonly (string, string)[] ShortcutLinesHu =
    [
        ("Szóköz", "lejátszás / leállítás"),
        ("Shift+Szóköz", "leállítás természetes lecsengéssel"),
        ("R", "felvétel be / ki"),
        ("M", "metronóm"),
        ("N", "PRM REC (paraméterfelvétel)"),
        ("← →", "lépéskurzor mozgatása"),
        ("Delete / Backspace", "a kijelölt lépés törlése"),
        ("1 – 4", "réteg kiválasztása"),
        ("Cmd+N / O / S", "új / megnyitás / mentés"),
        ("Cmd+Shift+S", "mentés új néven"),
        ("Cmd+Z / Shift+Cmd+Z", "piano roll: visszavonás / újra"),
        ("A W S E D F T G Y H U J K O L P", "zongorabillentyűk (soha nem parancsok)"),
        (", és .", "billentyűzet-oktáv le / fel"),
    ];

    private static readonly (string, string)[] ShortcutLinesEn = [];

    public static string ShortcutsTitle => Language == "en" ? "Keyboard shortcuts" : "Gyorsbillentyűk";
    public static string ShortcutsHint => Language == "en"
        ? "Hover over any control for an explanation; right-click a knob for MIDI learn."
        : "Vidd az egeret bármelyik kezelőelem fölé a magyarázathoz; knobokon jobb klikk = MIDI learn.";

    private static void AddTransport()
    {
        Hu("transport.play", "PLAY",
            "Elindítja az aktuális pattern (mintázat) lejátszását az 1. lépéstől; a lejátszó közben is újraindítja. A SONG sor gombja ezzel szemben a teljes dal-láncot játssza.",
            shortcut: "Szóköz", midi: true);
        Hu("transport.stop", "STOP",
            "Leállítja a lejátszást és elengedi az összes szóló hangot (gyors lecsengéssel). Shift+kattintással természetes leállítás: a hangok a saját release-ükkel cseng ki.",
            shortcut: "Szóköz (lejátszás közben); Shift+Szóköz = természetes", midi: true);
        Hu("transport.nat", "NAT (natural stop)",
            "Ha be van kapcsolva, a STOP gomb mindig természetesen állít le: a megszólaló hangok a rétegek release-ével cseng ki ahelyett, hogy gyorsan elhalnának.");
        Hu("transport.rec", "REC (felvétel)",
            "Felvételi mód. Leállított állapotban lépésenkénti (step) felvétel: a lejátszott hang a kijelölt lépésbe kerül. Lejátszás közben valós idejű felvétel a billentyűről / MIDI-ről: a hangok a lejátszófej aktuális lépésébe kerülnek.",
            shortcut: "R", midi: true);
        Hu("transport.ovr", "OVR (overwrite)",
            "Felülírás: felvétel közben a lejátszófej által érintett lépések régi hangjai törlődnek, mielőtt az újak bekerülnek. Kikapcsolva a felvétel csak hozzáad a meglévő hangokhoz.");
        Hu("transport.prmrec", "PRM REC (paraméterfelvétel)",
            "Lejátszás közben a gombok (knobok) mozgatása az aktuális lépés P-lockjává válik: a lépés a rögzített paraméterértékkel szólal meg. A felvett zárak a lépés részletei között törölhetők.",
            shortcut: "N", midi: true);
        Hu("transport.metro", "METRO (metronóm)",
            "Be/ki kapcsolja a metronómot. Jobb klikk: a metronóm hangereje (0–15) és az előszámlálás (pre-count, OFF vagy 1–8 leütés) a valós idejű REC előtt.",
            shortcut: "M");
        Hu("transport.bpm", "BPM",
            "A tempó ütés per percben. Ez határozza meg a lépések hosszát, az arpeggiátor sebességét és a tempóhoz kötött effektek időzítését.",
            range: "40 – 250 BPM");
        Hu("transport.bpmmode", "BPM mód: PTN / GLBL",
            "PTN: a betöltött palette (pattern) a saját tempójával érkezik, és átveszi a BPM-et. GLBL: a jelenlegi BPM megmarad palette-váltáskor is. A beállítás a projekttel mentődik.");
        Hu("transport.palette", "Aktuális palette",
            "A betöltött pattern palette helye (bank + slot, pl. A01) és neve.");
        Hu("transport.queued", "Sorba állított palette",
            "A lejátszás közben kiválasztott palette a jelenlegi pattern-ciklus végén vált be; addig villogva jelzi, mi következik.");
        Hu("transport.cycle", "Ciklusszámláló",
            "Hányadik pattern-ciklusnál tart a lejátszás (CYC n); leállítva „CYC –”.");
        Hu("transport.recmode", "Felvételi állapot",
            "A felvétel aktuális módja (step vagy valós idejű REC), amikor a REC be van kapcsolva.");
        Hu("transport.help", "Súgó és gyorsbillentyűk",
            "Megnyitja a gyorsbillentyűk listáját. Vidd az egeret bármelyik kezelőelem fölé a magyarázathoz; a knobokon jobb klikk = MIDI learn.");
        Hu("song.play", "PLAY SONG / STOP SONG",
            "A projekt dal-láncát (CHAIN) játssza az első bejegyzéstől – vagy a CHAIN / RELAXATION panelen kijelölt bejegyzéstől – a LOOP, REPEATS és RELAXATION beállításokkal. Újra megnyomva leállítja a dalt.");
        Hu("song.pos", "Dal-pozíció",
            "Hol tart a dal: lánc-bejegyzés / palette / pattern-ciklus.");
    }

    private static void AddHeader()
    {
        Hu("header.device", "Hangkimeneti eszköz",
            "A hangkártya vagy kimenet, amelyen a Sambient játszik. Váltáskor az audio-stream újraindul az új eszközzel. A választást név szerint megjegyzi a program: a következő indításkor is ezt nyitja meg. Ha az eszköz épp nincs csatlakoztatva, a rendszer alapértelmezett kimenete szól (az állapotsor jelzi), de a mentett választás megmarad.");
        Hu("audio.dropouts", "Kiesések (dropouts)",
            "Hányszor akadt meg a hangkimenet, mióta az audio-stream elindult vagy a számlálót nulláztad. „late”: a hangkártya a vártnál később kérte a következő puffert (hallható kattanás vagy kiesés). „underflow”: a meghajtó jelezte, hogy kifogyott a hangadat. A második sor a hangmotor leghosszabb számítási idejét mutatja egy pufferre, a puffer hosszához mérve: ha ez 100 % közelébe ér, a motor nem bírja a terhelést. Ha sok a kiesés, növeld a puffer méretét. Eszköz- vagy pufferváltáskor a számlálók nullázódnak.");
        Hu("audio.dropouts.reset", "Kiesésszámláló nullázása",
            "Nullázza a kiesések számát és a leghosszabb számítási időt. Hasznos, ha egy beállítás (pufferméret, több réteg, effekt) hatását akarod mérni.");
        Hu("status.dropouts", "Hangkimeneti kiesések",
            "A hangkimenet ennyiszer akadt meg (kattanás, kiesés) az indítás vagy az utolsó nullázás óta. Részletek és nullázás: AUDIO ▾ panel, DROPOUTS. Ha gyakran nő, növeld a puffer méretét.");
        Hu("header.audio", "Audio beállítások",
            "Megnyitja az audio beállításokat: a puffer méretét (késleltetés és megbízhatóság közti kompromisszum) és az állapotsort.");
        Hu("audio.buffer", "Pufferméret (frame)",
            "Az audiopuffer mérete kockákban (frame) 48 kHz-en. Kisebb puffer = kisebb késleltetés a billentyű és a hang között, de nagyobb az esélye a pattogásnak, kihagyásnak. Nagyobb puffer = stabilabb, de lomhább. Váltáskor a stream újraindul.",
            range: "128 / 256 / 512 / 1024 frame");
        Hu("buffer.128", "128 frame", "≈ 2,7 ms pufferenként: a legkisebb késleltetés (élő játékhoz), de gyengébb gépen pattoghat.");
        Hu("buffer.256", "256 frame", "≈ 5,3 ms pufferenként: jó kompromisszum élő játékhoz.");
        Hu("buffer.512", "512 frame", "≈ 10,7 ms pufferenként: az alapértelmezett; megbízható, a késleltetés még kényelmes.");
        Hu("buffer.1024", "1024 frame", "≈ 21,3 ms pufferenként: a legbiztosabb, terhelt gépen is; érezhető késleltetés élő játéknál.");
        Hu("device.item", "Kimeneti eszköz", "Erre az audio-kimenetre vált át a Sambient.");
        Hu("header.keyboard", "Keyboard (képernyőn megjelenő billentyűzet)",
            "Megjeleníti / elrejti az ablak alján a zongorabillentyűket. A számítógép billentyűzete is játszható (A W S E D F T G Y/Z H U J K O L P), az oktáv a , és . billentyűvel vált.");
        Hu("header.master", "Master hangerő",
            "A teljes kimenet hangereje a pattern szint és az effektek után. 0 = néma, középállás = 0 dB, maximum = +6 dB.",
            range: "-végtelen … +6 dB (63,5 = 0 dB)");
        Knob("knob.mastervolume", "MASTER VOL",
            "A teljes kimenet hangereje a pattern szint és az effektek után. 0 = néma, középállás = 0 dB, maximum = +6 dB.",
            "-végtelen … +6 dB (63,5 = 0 dB)");

        Hu("project.name", "Projektnév",
            "A projekt neve. Írd át és nyomj Entert az átnevezéshez; a projekt mind a 128 palette-et, a láncot és a beállításokat egyetlen fájlban tartalmazza.");
        Hu("project.dirty", "Nem mentett változások",
            "A projekt módosult a mentett fájl óta. Mentés (Cmd+S) után eltűnik; bezáráskor a program rákérdez.");
        Hu("project.new", "New (új projekt)", "Új, üres projektet kezd az alapértelmezett palette-ekkel. Ha vannak nem mentett változások, rákérdez a mentésre.", shortcut: "Cmd+N");
        Hu("project.open", "Open… (megnyitás)", "Megnyit egy .sambient projektfájlt a fájlválasztóval.", shortcut: "Cmd+O");
        Hu("project.recent", "Recent (legutóbbiak)", "A 10 legutóbb megnyitott projekt listája: egy kattintás a megnyitás.");
        Hu("project.save", "Save (mentés)", "Elmenti a projektet a jelenlegi fájljába (a szerkesztett palette-tel együtt).", shortcut: "Cmd+S");
        Hu("project.saveas", "Save As… (mentés másként)", "Elmenti a projektet új néven / helyen; ettől kezdve az lesz az aktuális projekt.", shortcut: "Cmd+Shift+S");
        Hu("project.revert", "Revert (visszaállítás)", "Eldobja az összes nem mentett változást, és újratölti a projektet a mentett fájlból. Megerősítést kér.");
        Hu("project.path", "Projektfájl helye", "A jelenlegi projekt fájljának elérési útja.");
    }
}

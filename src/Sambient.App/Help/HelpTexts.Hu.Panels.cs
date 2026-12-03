namespace Sambient.App.Tips;

/// <summary>Hungarian tooltips of the MIDI and SAMPLING drawer tabs (topic ids "mp.*" and "sp.*").</summary>
public static partial class HelpTexts
{
    private static void AddPanels()
    {
        AddMidiPanel();
        AddSamplingPanel();
    }

    private static void AddMidiPanel()
    {
        Hu("mp.status", "MIDI állapot",
            "A Launchkey MK3 észlelésének állapota (csatlakozva / nincs csatlakoztatva / részleges: hiányzó portok). A Launchkey portjait a program automatikusan megnyitja, ha a bemeneti lista nincs kézzel módosítva.");
        Hu("mp.rescan", "Portok újraolvasása",
            "Újra felsorolja a rendszer MIDI-portjait, és megnyitja a kijelölteket. Általában nem kell: a lista kétmásodpercenként magától frissül, és a csatlakoztatást / kihúzást is észreveszi.");
        Hu("mp.port.in", "MIDI bemeneti port",
            "A kijelölt bemenetekről érkező üzenetek (hang, CC, pitch bend, program change, óra) hatnak a programra. Több bemenet is kijelölhető. Az első kézi módosítás után a Launchkey-alapértelmezés helyett a saját listád érvényes. A kihúzott, de kijelölt port szürkén „nem csatlakoztatva” jelzéssel marad a listán, és visszadugáskor újra megnyílik.");
        Hu("mp.port.out", "MIDI kimeneti port",
            "A kijelölt kimenetekre megy ki, amit a program küld: a rétegek hangjai és a szekvenszer hangjai (O.CH csatornákon), a TX.CC gombmozgások, a TX.PC program change, a TX.CK óra, a THRU továbbított üzenetei és az Active Sensing. Alapból nincs kimenet kijelölve.");
        Hu("mp.ch.layer", "L1–L4 vételi csatorna",
            "Melyik MIDI-csatornán érkező hangok szólaltatják meg az adott réteget. OFF = a réteget csatorna nem éri el (a hangot az AUTO csatorna a kiválasztott rétegre küldi). Több réteg ugyanazt a csatornát is használhatja: ilyenkor mind megszólal. Régi viselkedés: L1–L4 = 1–4. csatorna.",
            "OFF, 1 – 16");
        Hu("mp.ch.auto", "AUTO csatorna",
            "Az ezen a csatornán érkező hangok a KIVÁLASZTOTT réteget szólaltatják meg. ANY (alap) = minden csatorna, amelyet nem foglal le egy réteg (L1–L4). OFF = a nem lefoglalt csatornák hangjait a program elhagyja.",
            "OFF, 1 – 16, ANY");
        Hu("mp.ch.pt", "PT.CH pattern-csatorna",
            "A pattern-szintű üzenetek (program change = palette-váltás) fogadási csatornája. ANY (alap) = bármelyik csatorna, OFF = nem fogad pattern-szintű üzenetet.",
            "OFF, 1 – 16, ANY");
        Hu("mp.ch.out", "O.CH kimeneti csatorna",
            "A réteg hangjai ezen a MIDI-csatornán mennek ki a kimeneti portokra. AUTO: a réteg vételi csatornája (ha van), különben az AUTO csatorna (ha 1–16), különben a réteg száma.",
            "AUTO, 1 – 16");
        Hu("mp.ch.pc", "PC csatorna",
            "A program change (palette-váltás) vételi és küldési csatornája. AUTO = a PT.CH csatornát követi; küldéskor PT.CH = OFF / ANY esetén az 1. csatornán megy ki.",
            "AUTO, 1 – 16");
        Hu("mp.rxpc", "RX.PC – program change fogadása",
            "Bekapcsolva a bejövő program change palette-et vált: a program száma = bank × 16 + hely (0–127 = A1…H16). A PT.CH / PC csatorna szűri.");
        Hu("mp.txpc", "TX.PC – program change küldése",
            "Bekapcsolva palette-váltáskor (palette-gomb, lánc, sor) program change megy ki a kimeneti portokra a PC csatornán.");
        Hu("mp.txcc", "TX.CC – gombmozgások küldése",
            "Bekapcsolva a képernyőn mozgatott gomb a hozzárendelt CC-t elküldi a kimeneti portokra (ugyanaz a CC-térkép, mint a MIDI learn-nél). A bejövő MIDI-ből vezérelt mozgás nem megy vissza.");
        Hu("mp.thru", "THRU – továbbítás",
            "Bekapcsolva a bemeneteken érkező hang, CC, pitch bend, aftertouch és program change változtatás nélkül továbbmegy a kimeneti portokra is.");
        Hu("mp.txas", "TX.AS – Active Sensing küldése",
            "Bekapcsolva a program 0,3 másodpercenként Active Sensing üzenetet küld a kimenetekre, hogy a fogadó eszköz észlelje a kapcsolat megszakadását.");
        Hu("mp.rxas", "RX.AS – Active Sensing figyelése",
            "Bekapcsolva, ha az Active Sensing-et küldő bemenet elnémul (0,4 másodpercig nem jön semmi), a program minden megnyomott hangot elenged, így nem ragad be hang kihúzott kábelnél.");
        Hu("mp.clock.source", "Óra-forrás",
            "INT: a program saját tempója vezet. MIDI: a külső MIDI-órát követi (24 ppqn + Start / Stop / Continue), a tempót a beérkező órából becsli; ilyenkor a BPM nem állítható kézzel. Az óra bemeneti portja a mellette lévő listából választható.");
        Hu("mp.clock.port", "Óra bemeneti port",
            "Melyik megnyitott bemenet hordozza a külső órát. AUTO = az első megnyitott bemenet. Csak MIDI óra-forrásnál használható.");
        Hu("mp.txck", "TX.CK – óra küldése",
            "Bekapcsolva a program mesterként 24 ppqn órát és Start / Stop üzenetet küld a kimeneti portokra, így külső gépek (dobgép, szekvenszer) követik a tempót.");
        Hu("mp.clock.bpm", "Külső tempó",
            "A külső órából becsült tempó (BPM), amíg a program a MIDI-órát követi. „Waiting for clock” = még nem érkezett elég óra-impulzus.");
        Hu("mp.latch", "Gomb-latch (pickup)",
            "Bekapcsolva (LATCH) a MIDI-gomb nem ugrik: addig nem változtatja a paramétert, amíg a fizikai gomb állása el nem éri a tárolt értéket. Rétegváltáskor és palette-betöltéskor újra „meg kell fogni” a gombot. Kikapcsolva (Jump) a paraméter azonnal a gomb állására ugrik.");
        Hu("mp.pitchbend", "Pitch bend tartomány",
            "A pitch bend kerék teljes kitérése félhangban (0 = ki, 2 = alap, legfeljebb 24 = két oktáv). Minden rétegre érvényes.",
            "0 – 24 félhang");
        Hu("mp.learn", "MIDI learn",
            "Jobb klikk egy gombon, majd mozgass egy gombot a kontrolleren: a CC hozzá lesz rendelve. A hozzárendelés a gomb helyi menüjében törölhető. A beállítás elmentődik.");
        Hu("mp.last", "Utolsó MIDI-üzenet",
            "A legutóbb beérkezett MIDI-üzenet szövege (port, csatorna, hang / CC). Hibakereséshez: látszik, hogy a kontroller üzenete eljut-e a programhoz.");
    }

    private static void AddSamplingPanel()
    {
        Hu("sp.device", "Bemeneti eszköz",
            "A hangbemenet (mikrofon, vonali bemenet, hangkártya). A „System default input” a rendszer alapértelmezett bemenete. A választás elmentődik; a program mindig kikapcsolt bemenettel indul, így nem lehet visszacsatolás.");
        Hu("sp.devices.refresh", "Eszközlista frissítése",
            "Újra felsorolja a hangbemeneteket (például egy frissen csatlakoztatott hangkártya után).");
        Hu("sp.input.toggle", "Bemenet indítása / leállítása",
            "Elindítja vagy leállítja a hangbemenetet. Indításig a program semmit nem hallgat. macOS-en első indításkor a rendszer rákérdez a mikrofon-hozzáférésre; ha elutasítottad, a bemenet csak csendet ad (a Rendszerbeállítások > Adatvédelem > Mikrofon alatt engedélyezhető). Hangszóróval együtt visszacsatolás lehet: használj fejhallgatót.");
        Hu("sp.status", "Bemenet állapota",
            "Mutatja, hogy a bemenet fut-e, melyik eszközön, vagy mi a hiba és mit kell tenni (nincs eszköz, foglalt eszköz, megtagadott mikrofon-engedély).");
        Hu("sp.meter", "Bemeneti jelszint",
            "A bemenet bal és jobb csatornájának csúcsszintje a GAIN előtt (−60 … 0 dBFS). Ha a jel a skála végéig ér, a CLIP jelzés bekapcsol.");
        Hu("sp.clip", "CLIP jelzés",
            "Pirosra vált, ha a bemenet elérte a teljes kivezérlést (torzulás veszélye). Kattintásra törlődik. Csökkentsd a forrás szintjét, ne a GAIN-t: az a mérő után hat.");
        Knob("sp.gain", "LINE IN GAIN",
            "A bemenet erősítése mindenhol: a közvetlen keverékben, a NOISE réteg LN.IN forrásában és a felvételnél is. MUTE = némítva, 0 dB középen, legfeljebb +6 dB. A beállítás elmentődik.",
            "MUTE, −60 … +6 dB");
        Knob("sp.rev", "LINE IN → REVERB",
            "Mennyi megy a bemenet közvetlen keverékéből a reverbbe. OFF = semmi.",
            "OFF, 1 – 127");
        Knob("sp.shim", "LINE IN → SHIMMER",
            "Mennyi megy a bemenet közvetlen keverékéből a shimmer reverbbe. OFF = semmi.",
            "OFF, 1 – 127");
        Hu("sp.mono", "MONO",
            "Bekapcsolva a bemenet két csatornája mono-ra összegződik (L = R). Egy hangszeres / mikrofonos forrásnál hasznos, ha a hangkártya csak az egyik csatornára adja a jelet.");
        Hu("sp.fx", "LINE IN → FX",
            "Bekapcsolva a bemenet közvetlen keveréke átmegy a mester FX-en; kikapcsolva megkerüli azt (csak a reverb / shimmer küldés hat rá).");
        Hu("sp.lnin", "LN.IN a NOISE rétegen",
            "A NOISE réteg WAVE listájának utolsó eleme az LN.IN: ilyenkor a réteg a hangbemenetet szólaltatja meg a rétegfeldolgozáson (szűrő, burkoló, LFO) keresztül.");
        Hu("sp.slot", "Cél-slot",
            "Melyik NOISE slotba (1–8) kerül a felvétel / az importált WAV, és melyiket érintik az alatta lévő műveletek.",
            "1 – 8");
        Hu("sp.slot.caption", "Slot állapota",
            "A kiválasztott slot neve és forrása: gyári (generált) textúra vagy saját minta (felvétel / import). A saját minták a projekttel együtt mentődnek.");
        Hu("sp.slot.name", "Slot neve",
            "A slot mintájának neve (4–8 karakter: A–Z, 0–9, szóköz, . - _ + #). Az átnevezés a RENAME gombbal vagy Enterrel hagyható jóvá.");
        Hu("sp.rename", "Slot átnevezése",
            "A beírt névre nevezi át a slot mintáját. A gyári textúra átnevezése saját mintának számít, és a névvel együtt a projekt része lesz.");
        Hu("sp.revert", "Visszaállítás gyárira",
            "Eldobja a slot saját mintáját, és visszaállítja a gyári textúrát. Csak saját mintánál használható; a projektben a slot felülírása is törlődik.");
        Hu("sp.import", "WAV importálása",
            "Egy WAV fájlt tölt a kiválasztott slotba: legfeljebb az első 8 másodperc, 32 kHz-re átmintavételezve, a lent beállított hurok-crossfade-del és normalizálással. Hibás vagy nem támogatott fájlnál a státuszsor mondja meg az okot.");
        Hu("sp.export", "WAV exportálása",
            "A kiválasztott slot mintáját 16 bites WAV fájlba menti.");
        Hu("sp.autorec", "AUTO-REC küszöb",
            "OFF: a felvétel az ARM után azonnal indul. Küszöbértéknél (−60 … −20 dB) az ARM után a program megvárja, amíg a bemenet jele átlépi a küszöböt, és csak akkor kezd rögzíteni.",
            "OFF, −60 … −20 dB");
        Hu("sp.xfade", "Hurok-crossfade",
            "A minta végét a kezdetére keveri, hogy a hurok ne kattanjon. OFF = nincs. Az 1–4 másodperces keverés a minta hosszát rövidíti. Importra is érvényes.",
            "OFF, 1 – 4 s");
        Hu("sp.curve", "Crossfade görbe",
            "EXP: egyenlő teljesítményű (szinusz / koszinusz) átúsztatás, nem esik be a szint nem korrelált anyagnál. LINE: lineáris átúsztatás.");
        Hu("sp.normalize", "Normalizálás",
            "Bekapcsolva a kész minta legerősebb csúcsát −1 dBFS-re emeli. Felvételre és importra is érvényes.");
        Hu("sp.arm", "ARM – felvétel előkészítése",
            "Előkészíti a felvételt a cél-slotba (legfeljebb 8 másodperc). AUTO-REC OFF-nál azonnal indul, különben a küszöb átlépésére vár. Csak futó bemenettel használható: előbb indítsd el a bemenetet.");
        Hu("sp.stop", "STOP – felvétel lezárása",
            "A futó felvételt az eddig rögzítettel lezárja és feldolgozza; a várakozó (armed) felvételt megszakítja.");
        Hu("sp.cancel", "CANCEL – felvétel elvetése",
            "A várakozó vagy futó felvételt eldobja, a slot változatlan marad.");
        Hu("sp.state", "Felvétel állapota",
            "Ready: kész egy új felvételre. Waiting: a küszöb átlépésére vár. Recording: rögzít. Processing: átmintavételez, crossfade-el és normalizál. Done: a minta a slotban van.");
        Hu("sp.progress", "Felvétel előrehaladása",
            "A rögzített idő a 8 másodperces maximumhoz képest. A maximumnál a felvétel magától lezárul.");
        Hu("sp.result", "Felvétel eredménye",
            "A legutóbbi felvétel eredménye: melyik slotba, milyen néven került, vagy mi volt a hiba.");
        Hu("sp.slot.status", "Slot-művelet eredménye",
            "Az átnevezés, visszaállítás, import és export eredménye vagy hibaüzenete (például sérült, nem támogatott vagy túl nagy WAV fájl).");
    }
}

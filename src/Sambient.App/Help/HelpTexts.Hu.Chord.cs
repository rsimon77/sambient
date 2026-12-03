namespace Sambient.App.Tips;

public static partial class HelpTexts
{
    private static void AddChord()
    {
        Hu("chord.label", "CHORD (akkordmód)",
            "Akkordmód: egyetlen lenyomott billentyű egy egész akkordot szólaltat meg a kiválasztott rétegen (billentyűzet, képernyő-zongora és MIDI egyaránt). A STYLE választja ki az akkordtípust, a VOICING a hangok elosztását, az INV a fordítást. Az akkord a VOICE módokkal együtt működik: ARP-ban az akkord hangjait arpeggiózza, HOLD-dal az egész akkord rögzül. A NOISE rétegen nincs akkordmód.");

        string[] style =
        [
            "Ki: egy billentyű egy hang.",
            "Hármashangzat: a skála fokaiból épített alap-, terc- és kvintszint (pl. C-dúrban C–E–G, a D billentyűn D–F–A).",
            "Szeptim: hármashangzat plusz a skála hetedik foka (C–E–G–H).",
            "Nóna: szeptim plusz a nóna – öt hang, teli, álmodozó hangzás.",
            "Sus2: a terc helyett a skála második foka (C–D–G): nyitott, lebegő.",
            "Sus4: a terc helyett a skála negyedik foka (C–F–G): feszes, megoldásra váró.",
            "Add9: hármashangzat plusz a nóna a szeptim nélkül (C–E–G–D'): fényes, modern.",
            "Kvart-akkord: a skála fokain egymásra rakott kvartok (C–F–B): kereső, hangulatos, funkció nélküli.",
            "Power: gyökér, kvint és oktáv – fix intervallumok, a skálától függetlenül.",
            "Akkordpad I–vi–IV–V: a 12 billentyű 4 akkordot ad a híres I–vi–IV–V körből, három színben (sor: alap / szeptimes / kilences).",
            "Akkordpad ii–V–I: ii–V–I–vi menet szeptimes, jazzes ambient akkordokkal.",
            "Akkordpad Lydian: I–II–vii–V a lydian hangsorból – lebegő, fényes, filmzenei.",
            "Akkordpad Aeolian: i–VI–III–VII, a klasszikus moll ambient-menet.",
            "Akkordpad Dorian: i–IV–bVII–v, melankolikus, mégis reményteli dór menet.",
            "Akkordpad Suspended: csupa sus akkord (Isus2–IVsus2–Vsus4–VIsus2): feloldás nélküli, lebegő pad.",
            "Akkordpad moll ii–V–i: a minor ii–V–i–VI menet, sötétebb jazzes színekkel.",
            "Akkordpad Mixolydian: I–bVII–IV–v, a nyitott, népies-rockos mixolíd menet.",
        ];
        string[] styleName = ["OFF", "TRIAD", "7TH", "9TH", "SUS2", "SUS4", "ADD9", "QUART", "POWER",
            "P:1645", "P:251", "P:LYD", "P:AEO", "P:DOR", "P:SUS", "P:M251", "P:MIX"];
        for (int i = 0; i < style.Length; i++) Hu("chord.style." + i, "CHORD · " + styleName[i], style[i]);

        Hu("chord.voicing.label", "VOICING (hangelosztás)", "Az akkord hangjainak elrendezése: CLOSE (szűk), OPEN (nyitott) vagy SPREAD (szétszórt, külön basszushanggal).");
        Hu("chord.voicing.0", "VOICING · CLOSE", "Szűk fekvés: az akkord hangjai egymás fölött, a legkisebb távolságban.");
        Hu("chord.voicing.1", "VOICING · OPEN", "Nyitott fekvés: a második legmélyebb hang egy oktávval feljebb kerül, az akkord szélesebb és levegősebb.");
        Hu("chord.voicing.2", "VOICING · SPREAD", "Szétszórt fekvés: nyitott fekvés, plusz a gyökér egy oktávval lejjebb basszusnak. Legfeljebb 8 hang szólal meg.");
        Hu("chord.inv", "INV (fordítás)",
            "Az akkord fordítása: ahányat állítasz, annyiszor kerül a legmélyebb hang egy oktávval feljebb (0 = alaphelyzet). A hangzás súlypontja így követi a dallamot.",
            "0 – 3");
        Hu("chord.scaleroot", "SCALE ROOT (skála alaphangja)",
            "A skála alaphangja, amelyre az akkordmód épít (C … B). Tiszta dúr / moll temperamentum esetén a réteg KEY értéke adja az alaphangot, és ez a beállítás nem számít.");
        string[] scale = ["Dúr (ionos)", "Természetes moll (aeolian)", "Dór", "Lydian", "Mixolydian", "Dúr pentaton", "Moll pentaton"];
        string[] scaleName = ["MAJOR", "MINOR", "DORIAN", "LYDIAN", "MIXOLYD", "MAJ.PENT", "MIN.PENT"];
        for (int i = 0; i < scale.Length; i++)
            Hu("chord.scaletype." + i, "SCALE · " + scaleName[i],
                scale[i] + ": az akkordmód ezen a hangsoron épít. A skálán kívüli billentyű a legközelebbi skálafokra igazodik. Tiszta dúr / moll temperamentumnál a temperamentum dönt (PR.MJ = dúr, PR.MN = moll).");
    }
}

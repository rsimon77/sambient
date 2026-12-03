namespace Sambient.App.Tips;

public static partial class HelpTexts
{
    private static void AddExtras()
    {
        Knob("knob.arpprobability", "DICE (valószínűség)",
            "Az arpeggiator kockája: annak az esélye, hogy egy arpeggio-hang megszólal. 100% = minden lépés szól, alacsonyabb értéknél a lépések egy része véletlenszerűen kimarad (25% = átlagosan minden negyedik hang szól). Csak ARP módban hallható.",
            "25 – 100 %");
        Hu("midi.latch", "Gomb-latch (pickup)",
            "Bekapcsolva a MIDI-gomb nem ugrik: addig nem változtatja a paramétert, amíg a fizikai gomb állása el nem éri a tárolt értéket (±1 tűréssel). Rétegváltáskor és palette-betöltéskor újra „meg kell fogni” a gombot. A várakozó gombon szaggatott ív és nyíl mutatja, merre kell tekerni. Kikapcsolva (Jump) a paraméter azonnal a gomb állására ugrik.");
        Hu("midi.pitchbend", "Pitch bend tartomány",
            "A pitch bend kerék teljes kitérése félhangban (0 = ki, 2 = alap, legfeljebb 24 = két oktáv). Minden rétegre érvényes.",
            "0 – 24 félhang");
        Hu("budget.classic", "Klasszikus polifónia-keret",
            "Bekapcsolva a hangszerhez hűen 34 oszcillátor oszlik meg az összes réteg között. Egy hang költsége a struktúra oszcillátorszáma (DRONE 2, PAD 3, ATMOS1 3, ATMOS2 3, NOISE 1), UNISON-ban négyszeres. Ha a keret betelik, a legalacsonyabb prioritású réteg (L4 → L1) hangjait némítja a program: előbb a lecsengőket, aztán a legrégebbieket. Kikapcsolva a polifónia korlátlan (amit a processzor bír).");
        Hu("budget.osc", "Oszcillátor-használat",
            "Az éppen használt oszcillátorok száma a klasszikus 34-es kerethez képest. Kikapcsolt keretnél csak tájékoztató jellegű.");
        Hu("wave.rename", "WAVE átnevezése",
            "A kiválasztott WAVE saját neve (4–8 karakter: A–Z, 0–9, pont, kötőjel). A név a projekttel együtt mentődik, és a WAVE-listában, a rétegcsíkon jelenik meg az alap név helyett.");
        Hu("wave.rename.reset", "Név visszaállítása",
            "Visszaállítja a WAVE eredeti rövid nevét.");
        Hu("wave.rename.input", "Új név",
            "4–8 karakter: nagybetűk, számok, pont és kötőjel. Az Enter menti, az Esc elveti.");
        Hu("pattern.bars", "Pattern hossza (ütem)",
            "A pattern-palette hossza 4/4 ütemekben (1–512). Lánc / sor esetén a következő palette ennek az ütemszámnak a végén lép be. AUTO (0): a leghosszabb sáv ciklusa dönt. A palette-tel együtt mentődik.",
            "AUTO, 1 – 512 ütem");
    }
}

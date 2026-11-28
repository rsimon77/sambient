namespace Sambient.App.Tips;

public static partial class HelpTexts
{
    /// <summary>LFO / MOD shape names in <c>Sambient.Engine.LfoShape</c> order.</summary>
    public static readonly string[] LfoShapeNames =
    [
        "SINE", "SQAR", "TRI", "SAW", "R.SAW", "RND", "S.RND", "LOG", "R.LOG", "PL.10", "PL.25", "PL.75", "PL.90",
        "STP.2", "STP.3", "STP.4", "STP.5", "STP.6", "STP.7", "RMP+", "RMP−", "L.SIN", "L.TRI", "L.S.RN",
    ];

    /// <summary>LFO destination names in <c>Sambient.Engine.LfoAssign</c> order.</summary>
    public static readonly string[] LfoAssignNames =
        ["OFF", "TUNE", "HARM", "BAL", "PTCH", "DT.FB", "L1.RT", "L1.DP", "MD.RT", "MD.DP", "FL.CO", "FL.RS", "PAN", "LVL", "→SM", "→RV", "O.LVL"];

    private static void AddLfo()
    {
        string[] shape = [
            "Szinusz: lágy, szabályos hullám – természetes vibrato / tremolo.",
            "Négyszög: két szint között ugrál – kapcsolgatós, megszakításos hatás.",
            "Háromszög: lineárisan fel-le – a szinusznál kicsit élesebb, egyenletes mozgás.",
            "Fűrész: lassan emelkedik, majd hirtelen visszaugrik.",
            "Fordított fűrész: hirtelen felugrik, majd lassan lecsúszik.",
            "Véletlen (sample & hold): minden ciklusban új, véletlen szintre ugrik.",
            "Sima véletlen: véletlen szintek között lágyan úszik át.",
            "Logaritmikus: gyorsan emelkedik, majd lelassulva ellaposodik; minden ciklusban újraindul.",
            "Fordított logaritmikus: lassan indul, majd gyorsulva esik vissza – a LOG időbeli tükörképe.",
            "Impulzus 10 %: a ciklus 10 %-ában magas, egyébként alacsony.",
            "Impulzus 25 %: a ciklus 25 %-ában magas, egyébként alacsony.",
            "Impulzus 75 %: a ciklus 75 %-ában magas, egyébként alacsony.",
            "Impulzus 90 %: a ciklus 90 %-ában magas, egyébként alacsony.",
            "Lépcső 2 szinttel: két szint közti váltogatás egyenlő időközökkel.",
            "Lépcső 3 szinttel: három egyenletes szint, ciklusonként végigjárva.",
            "Lépcső 4 szinttel: négy egyenletes szint, ciklusonként végigjárva.",
            "Lépcső 5 szinttel: öt egyenletes szint, ciklusonként végigjárva.",
            "Lépcső 6 szinttel: hat egyenletes szint, ciklusonként végigjárva.",
            "Lépcső 7 szinttel: hét egyenletes szint, ciklusonként végigjárva.",
            "Rámpa fel: lineáris emelkedés a ciklus alatt; TRIG 1–8 mellett egyszeri felfutás, ami a végén megáll.",
            "Rámpa le: lineáris csökkenés a ciklus alatt; TRIG 1–8 mellett egyszeri lefutás, ami a végén megáll.",
            "Lassú szinusz: a SINE 1/8 sebességgel – nagyon lassú hullámzás.",
            "Lassú háromszög: a TRI 1/8 sebességgel.",
            "Lassú sima véletlen: az S.RND 1/8 sebességgel – lassan sodródó, kiszámíthatatlan mozgás.",
        ];
        for (int i = 0; i < shape.Length; i++) Hu("lfoshape." + i, "SHAPE · " + LfoShapeNames[i], shape[i]);

        string[] assign = [
            "Nincs cél: az LFO nem hat semmire.",
            "Hangolás: az LFO a réteg hangmagasságát mozgatja (vibrato). Teljes mélységnél ±12 félhang (a mélység négyzetesen hat).",
            "A wavetable pozíciót (HARMONIC) mozgatja: a hangszín hullámzik.",
            "Az oszcillátorok arányát (BALANCE) mozgatja. A NOISE rétegen nem választható.",
            "A PITCH gomb értékét mozgatja: a 2. / Yin oszcillátor (ATMOS2-nél az FM arány) hangmagassága hullámzik.",
            "A DETUNE gombot mozgatja (ATMOS2-nél az FM visszacsatolást): lebegő, kórusos mozgás.",
            "Az LFO 1 sebességét mozgatja (csak az LFO 2-nek választható): LFO az LFO-n.",
            "Az LFO 1 mélységét mozgatja (csak az LFO 2-nek választható).",
            "A struktúra MOD LFO-jának sebességét mozgatja.",
            "A struktúra MOD LFO-jának mélységét mozgatja.",
            "A szűrő vágási frekvenciáját (CUTOFF) mozgatja: wah-szerű, lélegző hangszín.",
            "A szűrő rezonanciáját (RESO) mozgatja.",
            "A réteg sztereó helyzetét (PAN) mozgatja: autopan.",
            "A réteg hangerejét mozgatja: tremolo (a szint nem megy az alap fölé, csak lefelé ingadozik).",
            "A shimmer send mennyiségét mozgatja: a csillogó reverb szintje hullámzik.",
            "A reverb send mennyiségét mozgatja: a visszhang mennyisége hullámzik.",
            "Az oszcillátor szintjét (a szűrő előtt) mozgatja – csak az LFO 1-nek választható. A szűrőt hajtja kevésbé / jobban.",
        ];
        for (int i = 0; i < assign.Length; i++) Hu("assign." + i, "ASSIGN · " + LfoAssignNames[i], assign[i]);

        Hu("lfo.shape", "SHAPE", "Az LFO hullámformája.");
        Hu("lfo.assign", "ASSIGN", "Az LFO célja: melyik paramétert mozgatja.");
        Hu("lfo.trig", "TRIG", "Az LFO indítása a hang kezdetén (note-on).");
        Hu("trig.off", "TRIG · OFF",
            "Szabadon futó LFO: nem indul újra a hangokkal, folyamatosan kering. Az azonos rétegen szóló hangok ugyanazt a hullámot követik.");
        Hu("trig.cycles", "TRIG · 1 – 8",
            "A hang kezdetén az LFO újraindul, a megadott számú ciklust lefuttatja, majd az utolsó értéken megáll. Egyszeri mozgásokhoz, burkoló-szerű hatáshoz.");
        Hu("trig.inf", "TRIG · INF", "Az LFO minden hang kezdetén újraindul, és végtelenül ismétlődik.");
        Knob("knob.lforate", "LFO RATE", "Az LFO sebessége. Exponenciális skála (a lassú tartományban finom a felbontás). A „L.” jelű hullámformák ennek 1/8-ával futnak.",
            "0,02 – 30 Hz");
        Knob("knob.lfodepth", "LFO DEPTH", "Az LFO hatásának mértéke a kiválasztott célon (ASSIGN). 0 = nincs hatás.", "0 – 127");
        Hu("lfo.preview", "LFO előnézet", "A kiválasztott hullámforma két periódusa, a DEPTH mértékével skálázva. Csak szemléltetés: a tényleges sebességet a RATE adja.");
    }
}

namespace Sambient.App.Tips;

public static partial class HelpTexts
{
    private static void AddWaves()
    {
        string[] names = ["SAW.S", "SQR.D", "SIN.S", "SIN.D", "SQR.S", "TRI.S", "SQ.SN", "EV.OD", "OCTV", "SIN.M", "SIN.F", "TRI.F", "SIN.C", "FM.CR", "FM.OD", "SYNC",
            "HRM.1", "HRM.2", "CL.FM", "FRML", "FRM.1", "FRM.2", "27.PS", "FM.WF", "FM.PF", "AD.MP", "BCHL", "SQR.R", "RNDM", "S.RND", "TRI.N", "WH.NS"];
        string[] text = [
            "Hullámformált fűrész: a lágy, lekerekített fűrésztől a fényes, zümmögő formált fűrészig morfol.",
            "PWM négyszög: a kitöltési tényező 50 %-tól 3 %-ig szűkül – a hang egyre vékonyabb, orrhangúbb.",
            "Hullámformált szinusz: a tiszta szinuszból egyre jobban meghajtott, felharmonikusokban gazdag hang lesz.",
            "Szinusz modulált kitöltéssel: a tiszta szinuszból összecsípett, impulzusszerű szinusz.",
            "Hullámformált négyszög: a szinusz fokozatosan négyszöggé élesedik.",
            "Hullámformált háromszög: a lágy háromszögből lekerekített trapéz, aszimmetrikus középtartománnyal.",
            "Szinusszal formált négyszög: az élek ringanak, és további impulzusokra hasadnak.",
            "Páros → páratlan: a csak páros felharmonikusokat tartalmazó spektrumból a csak páratlanokat tartalmazóba morfol.",
            "Oktávra zárt alaphullám-halom: egyetlen szinuszból egészen öt rétegű négyszög / fűrész / háromszög kombinációig.",
            "Morfoló felharmonikusok: a szinusz minden részhangja a saját ütemében erősödik és halkul.",
            "Hullámhajtogatott szinusz: a hajtogatás mértéke 1-től 6-ig nő – egyre csengőbb, gazdagabb hang.",
            "Hullámhajtogatott háromszög: lágy cikcakk-hajtások, a gain 1-től 6,5-ig.",
            "Bit-crusholt szinusz: finom kvantálástól az 1 bites négyszögig.",
            "Bit-crusholt FM szinusz: az FM mélység és a kvantálás együtt nő – rücskös, digitális hang.",
            "FM szinusz, ami túlvezérlésbe morfol: a tiszta FM-től a telített, sűrű hullámig.",
            "Hard-sync fűrészek: egy fűrésztől három söprő szolga-fűrészig – klasszikus „sync-sweep” hang.",
            "Fűrész + additív felharmonikus-dudor + hard-sync szinusz felharmonikus.",
            "A HRM.1 hullám + egy FM-modulált felharmonikus hang.",
            "FM egy digitálisan vágott szinuszon: a tiszta szinusztól a vágott, négyszög-szerű FM hangig.",
            "Hullámhajtogatott, majd vágott szinusz: hajtások lapított, vágott csúcsokkal.",
            "FM szinusz mozgó formánscsúccsal (középpont 2 – 18 felharmonikus): emberi, szájszerű hangszín.",
            "Magánhangzó-formánsok (a-e-i-o-u) a HARMONIC mentén, némi FM-remegéssel – „éneklő” wavetable.",
            "Szinusz plusz egy kiemelkedő felharmonikus, ami 27 felharmonikus-pozíción lép / csúszik végig.",
            "FM-modulált háromszög hullámhajtogatón át: gazdag, fémes-üveges hang.",
            "Kétoperátoros FM (fázismoduláció), 1:1 arány, index 0-tól 8-ig.",
            "Additív felharmonikus-morf (háromszög, fűrész, harang-részhangok) hullámhajtogatással.",
            "Nyugat-parti (Buchla-stílusú) komplex oszcillátor: FM plusz kaszkádolt hullámhajtogatás.",
            "Négyszög, amelyet véletlen zaj amplitúdó-modulál – érdes, recsegős hang.",
            "127 különálló véletlen hullámforma (a 0. keret szinusz): kiszámíthatatlan, minden HARMONIC-állás más.",
            "Simán morfoló véletlen hullámformák (13 kulcskeret): a HARMONIC mozgatásakor lágyan változó hangszín.",
            "Háromszög, amelybe rózsaszín → fehér zaj-spektrum úszik be: a tiszta hangtól a susogásig.",
            "Fehérzaj-spektrum keretek (sávszélesség 1-től 1024 felharmonikusig): a HARMONIC gyors modulálásával zajt kapsz.",
        ];
        for (int i = 0; i < 32; i++) Hu("wave." + (i + 1), $"WAVE {i + 1} · {names[i]}", text[i]);

        Hu("wave.na", "Nem elérhető WAVE", "Ez a WAVE-hely üres, nem választható.");

        string[] noiseNames = ["RAIN", "FIRE", "RMBL", "FRST", "SEA", "WIND", "WODS", "FLUT"];
        string[] noiseText = [
            "Eső: sűrű, sztereó esőcseppek és zúgás – puha, folyamatos zajszőnyeg.",
            "Tűz: mély hörgő lángzúgás szikrázó, pattogó recsegéssel.",
            "Dörmögés: nagyon mély, lassan hullámzó morajlás (kb. 100–140 Hz), szinte érezhető basszus.",
            "Fagy: jeges, magas, levegős csillogás üveges csilingeléssel és alsó zörejjel.",
            "Tenger: hullámok, amelyek 4 másodpercenként érkeznek, habzó taréjjal és mély alapzúgással.",
            "Szél: kavargó, hullámzó fuvallatok, fütyülő felhangokkal.",
            "Erdő: levélzizegés és távoli madárcsiripelés.",
            "Fuvola: fuvolaszerű, leheletes hang öt részhanggal, C4-re hangolva (a 60-as MIDI hang adja az eredeti magasságot).",
        ];
        for (int i = 0; i < 8; i++) Hu("noise." + (i + 1), $"NOISE {i + 1} · {noiseNames[i]}", noiseText[i] + " 8 másodperces, zökkenőmentesen ismétlődő sztereó minta.");
        Hu("noise.9", "NOISE 9 · LN.IN", "Vonalbemenet (LINE IN): a réteg forrása a hangkártya / mikrofon bemenete a minták helyett. A billentyűzet, a HARMONIC és a hangmagasság-moduláció ilyenkor nem működik; a jel a réteg szűrőjén, burkolóján (ATTACK / RELEASE), szintjén és panján megy át.");
    }
}

namespace Sambient.App.Tips;

public static partial class HelpTexts
{
    /// <summary>Structure keys used in context ids, in <c>Sambient.Engine.Structure</c> order.</summary>
    public static readonly string[] StructureKeys = ["drone1", "drone2", "pad1", "pad2", "atmos1", "atmos2", "flux"];

    private static void AddStructures()
    {
        Hu("structure.label", "OSC / STRUCTURE",
            "A BlendWave hangmotor szerkezete: hány oszcillátor szól, hogyan viszonyulnak egymáshoz (Yang = a HARMONIC felé, Yin = attól elfelé mozdul a MOD hatására), és mit vezérel a MOD LFO. A NOISE rétegnek nincs struktúrája.");
        Hu("structure.drone1", "DRONE1",
            "Két Yang oszcillátor. A 2. oszcillátor hangmagassága = hang + PITCH + DETUNE; a MOD ennek finomhangolását (detune) ringatja. A BALANCE az 1. és 2. oszcillátor aránya. Alapoktáv −2, a release 20 s-ig állítható – mély, lebegő drone-okhoz.");
        Hu("structure.drone2", "DRONE2",
            "Egy Yang és egy Yin oszcillátor. A 2. oszcillátor hangmagassága = hang + PITCH + DETUNE; a MOD a HARMONIC-ot húzza: a Yang felé, a Yin ellenkező irányba. A BALANCE az 1. és 2. oszcillátor aránya. Alapoktáv −2, release 20 s-ig.");
        Hu("structure.pad1", "PAD1",
            "Egy Yang és két Yin oszcillátor: a két Yin hangmagassága = hang + PITCH ± DETUNE (szétnyílás). A MOD a HARMONIC-ot mozgatja. A BALANCE a Yin és a Yang oszcillátorok aránya – tágas, kórusos padokhoz.");
        Hu("structure.pad2", "PAD2",
            "Két Yang (a 2. fix +3 cent eltolással, kórushatás) és egy Yin oszcillátor; a Yin hangmagassága = hang + PITCH + DETUNE. A MOD a HARMONIC-ot mozgatja. A BALANCE az 1–2. oszcillátor és a 3. (Yin) aránya.");
        Hu("structure.atmos1", "ATMOS1",
            "Egyetlen Yang oszcillátor (hangmagasság = hang + PITCH + DETUNE), amelynek kimenetét a MOD gyűrűmodulálja: lassú sebességen tremolo, gyors sebességen (akár 2 kHz-ig) fémes gyűrűmoduláció. Nincs BALANCE. Polifónia-keretben 3 oszcillátornak számít.");
        Hu("structure.atmos2", "ATMOS2",
            "FM-pár: a WAVE-ből (HARMONIC pozícióval) képzett vivőt egy szinuszos modulátor fázismodulálja. PITCH = a modulátor aránya (RATIO 0,50–15,99), BALANCE = az FM mennyisége (FM AMT), DETUNE = a modulátor visszacsatolása (FEEDBK). A MOD a ratio-t söpri ±1 oktávnyit.");
        Hu("structure.diagram", "Struktúra-ábra",
            "A Yin–Yang ábra az aktuális struktúra oszcillátorait mutatja: fekete-fehér pontok a Yin és a Yang szerepű oszcillátorok.");
        Hu("structure.none", "Nincs struktúra", "A NOISE rétegnek nincs BlendWave struktúrája: egy mintalejátszó, a HARMONIC pedig a zaj és a minta keverése.");

        // ---- context-dependent OSC knobs: PITCH / DETUNE / BALANCE per structure and for the NOISE layer
        string[] sem = { "A 2. oszcillátor hangmagassága a hanghoz képest", "A 2. oszcillátor hangmagassága a hanghoz képest",
            "A két Yin oszcillátor közös eltolása a hanghoz képest", "A 3. (Yin) oszcillátor hangmagassága a hanghoz képest",
            "Az oszcillátor hangmagassága a hanghoz képest" };
        string[] who = { "DRONE1", "DRONE2", "PAD1", "PAD2", "ATMOS1" };
        for (int i = 0; i < 5; i++)
            Knob("knob.pitch." + StructureKeys[i], "PITCH · " + who[i],
                sem[i] + ": ±12 félhang, 5 centes (1/20 félhang) lépésekben. A közös hangmagasságtól elcsúsztatva akkordszerű, intervallumos hangzást kapsz.", "-12 … +12 félhang");
        Knob("knob.pitch.atmos2", "RATIO · ATMOS2",
            "Az FM modulátor frekvenciaaránya a vivőhöz képest: 0,50 és 15,99 között, középen pontosan 1,00. Egész arányok harmonikus, tört arányok harsogó, harang-szerű színt adnak.", "×0,50 … ×15,99 (középen ×1,00)");
        Knob("knob.pitch.noise", "PITCH · NOISE",
            "A minta lejátszási sebessége: ±12 félhangot transzponálja a mintát (sebességgel és hangszínnel együtt), 5 centes lépésekben.", "-12 … +12 félhang");

        string[] det = { "A 2. oszcillátor finomhangolása (detune): kis értéknél lassú lebegés, nagyobbnál kórushatás. A MOD is ezt mozgatja.",
            "A 2. oszcillátor finomhangolása (detune): lassú lebegés (fluktuáció), nagyobbnál kórushatás.",
            "A két Yin oszcillátor ellentétes irányú szétnyitása: az egyik felfelé, a másik lefelé hangolódik – tágas, kórusos hang.",
            "A 3. (Yin) oszcillátor finomhangolása a két Yang-hoz képest: lassú lebegés, kórushatás.",
            "Az oszcillátor finomhangolása a hanghoz képest." };
        for (int i = 0; i < 5; i++)
            Knob("knob.detune." + StructureKeys[i], "DETUNE · " + who[i], det[i], "±50 cent (négyzetes görbe: középen finom)");
        Knob("knob.detune.atmos2", "FEEDBK · ATMOS2",
            "Az FM modulátor önvisszacsatolása: 0-nál tiszta szinusz, magasabb értéknél a modulátor spektruma gazdagodik (fűrészes, harsogó irányba).", "0 – 127 (0 – 1,6 rad)");
        Knob("knob.detune.noise", "DETUNE · NOISE",
            "A minta finomhangolása a lejátszott hanghoz képest: ±50 cent, kis értéken finom lebegést ad több hang / réteg együtt-szólásakor.", "±50 cent");

        string[] bal = { "Az 1. és a 2. oszcillátor aránya (egyenlő teljesítményű): a szélén csak az egyik szól.",
            "Az 1. és a 2. oszcillátor aránya (egyenlő teljesítményű): a szélén csak az egyik szól.",
            "A Yin (két oszcillátor) és a Yang oszcillátor aránya: balra a Yin, jobbra a Yang szól erősebben.",
            "Az 1–2. oszcillátor (Yang pár) és a 3. (Yin) oszcillátor aránya: balra a pár, jobbra a Yin szól erősebben.",
            "" };
        for (int i = 0; i < 4; i++)
            Knob("knob.balance." + StructureKeys[i], "BALANCE · " + who[i], bal[i], "CNTR = 63,5");
        Hu("knob.balance.atmos1", "BALANCE · ATMOS1 (inaktív)", "Az ATMOS1-nek egyetlen oszcillátora van, így nincs mit kiegyensúlyozni: a gomb szürke.");
        Knob("knob.balance.atmos2", "FM AMT · ATMOS2",
            "Az FM mennyisége (modulációs index): 0-nál tiszta vivő, magasabb értéknél egyre több oldalsáv. A motor a legmagasabb oldalsávot az aliasing elkerülésére hangonként korlátozza.", "0 – 127 (0 – 10 rad, négyzetes)");
        Hu("knob.balance.noise", "BALANCE · NOISE (inaktív)", "A NOISE rétegen a zaj és a minta arányát a HARMONIC gomb (NOISE↔SAMPLE) állítja, ezért ez a gomb szürke.");

        // ---- MOD (structure-specific LFO)
        Hu("mod.label", "MOD", "A struktúra saját LFO-ja: hangonként újraindul a hang kezdetén. Hogy mit mozgat, az a struktúrától függ (lásd a felirat a MOD SHAPE alatt).");
        string[] modKey = { "detune", "harmonic", "ring", "ratio", "pitch" };
        string[] modWhat = {
            "a 2. oszcillátor detune-ját (±1 félhangig, a mélység négyzetesen)",
            "a HARMONIC pozíciót: a Yang oszcillátorokét felfelé, a Yin-ét lefelé",
            "a kimenet gyűrűmodulációját (tremolo → fémes gyűrűmoduláció)",
            "az FM modulátor arányát (RATIO), ±1 oktávnyit",
            "a minta hangmagasságát (vibrato)" };
        string[] modTitle = { "DRONE1", "DRONE2 / PAD1 / PAD2", "ATMOS1", "ATMOS2", "NOISE" };
        for (int i = 0; i < 5; i++)
        {
            string rateText = i == 2
                ? "A sebesség 0,02 Hz-től 2 kHz-ig (audio-frekvenciáig) állítható: alacsonyan tremolo, magasan fémes gyűrűmoduláció."
                : "A sebesség 0,02 Hz – 30 Hz között állítható, exponenciális skálán.";
            Knob("knob.modrate." + modKey[i], "MOD RATE · " + modTitle[i], $"A MOD LFO sebessége. Ez az LFO {modWhat[i]} mozgatja. {rateText}",
                i == 2 ? "0,02 Hz – 2 kHz" : "0,02 – 30 Hz");
            Knob("knob.moddepth." + modKey[i], "MOD DEPTH · " + modTitle[i], $"A MOD hatásának mértéke: az LFO {modWhat[i]} mozgatja. 0 = nincs moduláció.", "0 – 127");
        }
        Hu("mod.caption", "MOD célpont", "Megmutatja, mit mozgat az aktuális struktúra MOD LFO-ja.");
        Hu("lfo.preview.mod", "MOD előnézet", "A kiválasztott MOD hullámforma két periódusa, a MOD DEPTH mértékével skálázva.");

        // ---- VOICE
        Hu("voice.label", "VOICE (hangkiosztás)",
            "Hogyan kezeli a réteg az egyszerre lejátszott hangokat: polifonikus, monofonikus, legato, unison vagy arpeggiátor.");
        Hu("voice.poly", "POLY", "Polifonikus: minden lenyomott billentyű külön hangot szólaltat meg. Nincs külön beállítás.");
        Hu("voice.mono", "MONO",
            "Egyszerre egy hang szól (a legutóbb lenyomott billentyű); minden új hang újraindítja a burkolót. A GLIDE gombbal csúszó átmenet állítható a hangok között.");
        Hu("voice.legato", "LGT (legato)",
            "Egy hang szól; ha a hangok átfedik egymást, a burkoló nem indul újra, csak a hangmagasság csúszik át (GLIDE). Folyamatos, énekelhető vonalakhoz.");
        Hu("voice.unison", "UNI (unison)",
            "Minden hanghoz 4 hang szól egyszerre, a UNISON DETUNE mértékével egymáshoz képest elhangolva és sztereóban szétosztva – vastag, szuper-fűrészes hangzás. A NOISE rétegen nem elérhető.");
        Hu("voice.arp", "ARP (arpeggiátor)",
            "A lenyomott hangokból arpeggiót játszik. A típust az ARP TYPE, a sebességet a NOTE (lépéshossz a BPM-hez képest) állítja.");
        Knob("knob.glide", "GLIDE",
            "A hangok közti csúszás ideje MONO és LEGATO módban: az új hang ennyi idő alatt csúszik át az előzőtől. 0 = azonnali váltás.", "0 ms – 10 s");
        Knob("knob.unisondetune", "UNISON DETUNE",
            "A 4 unison hang egymástól való elhangolása: kis értéknél selymes kórus, nagyobbnál szélesen szétnyílt hang.", "0 – 20 cent");
        Hu("voice.arptype", "ARP TYPE", "Az arpeggiátor járási iránya / mintája (UP, DOWN, U.D, D.U, U.A.D, D.A.U, RNDM, UP+1, UP+2, DN−1, DN−2, P.O).");
        Hu("voice.arpnote", "ARP NOTE (sebesség)", "Az arpeggiátor lépéshossza a tempóhoz képest (pl. 1/16 = tizenhatod). Ugyanez a paraméter a szekvenszer lépéshossza (NOTE).",
            range: "8/1 … 1/32");
        Hu("voice.adj.none", "POLY: nincs hangkiosztás-beállítás", "POLY módban nincs további beállítás.");

        string[] arpNames = ["UP", "DOWN", "U.D", "D.U", "U.A.D", "D.A.U", "RNDM", "UP+1", "UP+2", "DN−1", "DN−2", "P.O"];
        string[] arpText = [
            "Felfelé: a lenyomott hangok növekvő sorrendben (C E G).",
            "Lefelé: a lenyomott hangok csökkenő sorrendben (G E C).",
            "Fel-le: felfelé, majd vissza, a szélső hangokat nem ismételve (C E G E).",
            "Le-fel: lefelé, majd vissza, a szélső hangokat nem ismételve (G E C E).",
            "Fel-és-le: felfelé, majd vissza, a szélső hangokat megismételve (C E G G E C).",
            "Le-és-fel: lefelé, majd vissza, a szélső hangokat megismételve (G E C C E G).",
            "Véletlen: minden lépésben egy véletlenszerűen választott lenyomott hang.",
            "Felfelé, majd ugyanaz egy oktávval magasabban (C E G C' E' G').",
            "Felfelé, majd ugyanaz egy, majd két oktávval magasabban.",
            "Lefelé, majd ugyanaz egy oktávval mélyebben.",
            "Lefelé, majd ugyanaz egy, majd két oktávval mélyebben.",
            "Lejátszási sorrend (Play Order): a hangok olyan sorrendben, ahogy lenyomtad őket."];
        for (int i = 0; i < arpNames.Length; i++) Hu("arp." + i, "ARP · " + arpNames[i], arpText[i]);

        Hu("note.item", "Lépéshossz", "Egy lépés időtartama a tempóhoz képest (8/1 = nyolc egész, 1/16 = tizenhatod; T = triola, pont = pontozott). Rövidebb = gyorsabb.");
        Hu("rndstep.item", "RND STEP egység", "A véletlen sorrendben lejátszott lépésblokkok mérete (OFF = nincs keverés; lásd RND SEQ).");
        Hu("expander.seq", "STEP SEQUENCER", "A kiválasztott réteg lépés-szekvenszere: lépésrács vagy piano roll, felvételi segédek, hossz, lépéshossz, kezelő gombok. Kattints a ki- / becsukáshoz.");
        Hu("expander.patterns", "PATTERN PALETTES", "A 128 pattern palette (8 bank × 16 slot) böngészője: kiválasztás, mentés, visszaállítás. Kattints a ki- / becsukáshoz.");
        Hu("expander.chain", "CHAIN / RELAXATION", "A dal-lánc szerkesztése: palette-ek sorba állítása, ismétlések, relaxation átúszás. Kattints a ki- / becsukáshoz.");
        Hu("expander.tuning", "TUNING", "Hangolás: temperamentum, kulcs, master tune és TUNE ALL. Kattints a ki- / becsukáshoz.");
        Hu("expander.midi", "MIDI / Launchkey", "A Launchkey / MIDI csatlakozás állapota és a csatorna → réteg leképezés. Kattints a ki- / becsukáshoz.");
        Hu("voicemode.item.disabled", "Nem elérhető", "Ez a mód ezen a rétegen nem használható.");
    }
}

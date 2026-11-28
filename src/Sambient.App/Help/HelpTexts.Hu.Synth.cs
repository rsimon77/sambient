namespace Sambient.App.Tips;

public static partial class HelpTexts
{
    private static void AddSynth()
    {
        // ---- mixer strip
        Hu("strip.select", "Réteg kiválasztása",
            "Kiválasztja a réteget: a szerkesztő panelek, a billentyűzet és a szekvenszer-szerkesztés erre a rétegre vonatkoznak. L1–L3 BlendWave szintetizátor-réteg, L4 a NOISE (mintalejátszó) réteg.",
            shortcut: "1 – 4");
        Hu("strip.mute", "Mute (némítás)",
            "Lenémítja a réteget. A MUTE: SEQ / SND kapcsoló dönt róla, hogy teljes némítás (SND), vagy csak a szekvenszer hangjai némulnak (SEQ).");
        Knob("knob.level", "LEVEL (réteg hangerő)",
            "A réteg hangereje a keverőben (a pan és a send-ek előtt). 0 = néma, középállás = 0 dB, maximum = +6 dB.", "-végtelen … +6 dB (63,5 = 0 dB)");
        Knob("knob.pan", "PAN",
            "A réteg sztereó helyzete (egyenlő teljesítményű pan). Középen C, szélen teljesen balra / jobbra.", "L 63 … C … R 63");
        Knob("knob.reverbsend", "REVERB send",
            "Mennyit küld a réteg a reverb buszra (a LEVEL és PAN után). 0 = semennyit, a visszhang mennyiségét a REVERB panel MIX gombja szabja meg.", "0 – 127");
        Knob("knob.shimmersend", "SHIMMER send",
            "Mennyit küld a réteg a shimmer buszra: a jel +12 félhanggal (egy oktávval feljebb) tolva kerül a reverbbe, csillogó, égi hatást adva.", "0 – 127");

        // ---- layer editor
        Hu("layer.wave.synth", "WAVE", "A réteg hullámformája: 32 wavetable közül választhatsz, mindegyik 128 morfolható állapotot (HARMONIC) tartalmaz.");
        Hu("wave.preview.synth", "WAVE előnézet",
            "Az aktuális WAVE és HARMONIC-állás hullámformája (oszcilloszkóp-nézet). A HARMONIC mozgatásával a görbe alakja is változik.");
        Hu("wave.preview.noise", "NOISE előnézet",
            "A kiválasztott zaj-textúra mintájának hullámformája (sztereó, 8 másodperces loop).");
        Knob("knob.harmonic", "HARMONIC",
            "A wavetable pozíciója: a WAVE 128 állapota között morfol (a hangszín, felharmonikus-tartalom változik). A MOD és az LFO is mozgathatja a modulációs struktúráknál.",
            "0 – 127");
        Knob("knob.harmonic.noise", "NOISE ↔ SAMPLE",
            "A NOISE rétegen a zaj és a minta közti keverést állítja: 0 = csak a generált zaj, a középállás (CNTR) a kettő egyenlő arányban, 127 = csak a minta. A kijelzés a százalékos arányt mutatja (N = zaj, S = minta).",
            "0 – 127 (CNTR = 63,5)");
        Knob("knob.cutoff", "CUTOFF",
            "A szűrő vágási frekvenciája. Aluláteresztőnél (LPF) e fölötti, felüláteresztőnél (HPF) e alatti tartományt vágja; sáváteresztőnél (BPF) a sáv közepe. Exponenciális skála.",
            "70 Hz – 14,4 kHz");
        Knob("knob.resonance", "RESO",
            "A szűrő rezonanciája a vágási frekvencia körül: LPF / HPF esetén a Q-t (0,3–10) állítja, BPF esetén a sávszélességet (nagyobb érték = keskenyebb sáv). A szűrő 12 dB/oktáv meredekségű.",
            "Q 0,3 – 10 (BPF: 3,3 – 0,5 oktáv)");
        Knob("knob.attack", "ATTACK",
            "A hang felfutási ideje: ennyi idő alatt éri el a teljes hangerőt a billentyű lenyomása után. Exponenciális skála, finom felbontással a rövid időknél.",
            "0 ms – 10 s");
        Knob("knob.release", "RELEASE",
            "A hang lecsengési ideje a billentyű elengedése után. DRONE struktúráknál a tartomány 20 s-ig terjed.",
            "0 ms – 10 s (DRONE: 20 s)");
        Knob("knob.velocity", "VELO",
            "Rögzített velocity (erősség) azokhoz a hangforrásokhoz, amelyeknek nincs velocity-je: a számítógép- és a képernyő-billentyűzethez. A MIDI-billentyűzet a saját velocity-jét használja.",
            "1 – 127");
        Hu("layer.filter", "Szűrő típusa",
            "A réteg szűrője: Off (nincs szűrés), LPF aluláteresztő, HPF felüláteresztő, BPF sáváteresztő. A CUTOFF és a RESO gomb ezt vezérli.");
        Hu("filter.off", "Off", "Nincs szűrés: a jel közvetlenül a burkolóra megy.");
        Hu("filter.lpf", "LPF (aluláteresztő)", "A vágási frekvencia fölötti részeket csökkenti: a hang lágyabb, sötétebb lesz.");
        Hu("filter.hpf", "HPF (felüláteresztő)", "A vágási frekvencia alatti részeket csökkenti: a hang vékonyabb, levegősebb lesz.");
        Hu("filter.bpf", "BPF (sáváteresztő)", "Csak a vágási frekvencia körüli sávot engedi át; a RESO ilyenkor a sáv szélességét állítja.");
        Hu("octave.down", "Oktáv le", "A réteg hangját egy oktávval lejjebb viszi.", range: "-3 … +3 oktáv");
        Hu("octave.up", "Oktáv fel", "A réteg hangját egy oktávval feljebb viszi.", range: "-3 … +3 oktáv");
        Hu("octave.normal", "Réteg oktáv",
            "A réteg oktáv-eltolása a − és + gombokkal. A DRONE struktúrák alapértelmezett oktávja −2.", range: "-3 … +3");
        Hu("octave.special", "Réteg oktáv (inaktív)",
            "SLFG / CHKR / PLNT hangolásnál az oktáv-eltolás nincs hatással: a kiválasztott koncert-hangmagasság érvényes.");
        Hu("layer.playmode", "PLAY mód (NOISE)",
            "A NOISE réteg lejátszási módja: LOOP = a minta a billentyű lenyomása alatt folyamatosan ismétlődik; SHOT = a minta egyszer játszódik le a végéig.");
        Hu("playmode.loop", "LOOP", "A minta zökkenőmentesen ismétlődik, amíg a hang szól.");
        Hu("playmode.shot", "SHOT", "A minta egyszer lejátszódik az elejétől a végéig, majd megáll.");

        // ---- keyboard panel
        Hu("kbd.octave.down", "Billentyűzet oktáv le", "A képernyő-billentyűzet három oktávos tartományát egy oktávval lejjebb tolja.", shortcut: ",");
        Hu("kbd.octave.up", "Billentyűzet oktáv fel", "A képernyő-billentyűzet három oktávos tartományát egy oktávval feljebb tolja.", shortcut: ".");
        Hu("kbd.range", "Billentyűzet tartomány", "A látható zongora hangtartománya (három oktáv).");
        Hu("kbd.computer", "Számítógép-billentyűk",
            "A számítógép billentyűzete is zongora: A W S E D F T G Y/Z H U J K O L P a hangok (C-től a következő oktáv D#-jéig; a fekete billentyűk a felső sorban), a , és . billentyű az oktávot váltja. Ezek soha nem parancsok.");
        Hu("kbd.hold", "HOLD",
            "Bekapcsolva a billentyű-kattintás (vagy számítógép-billentyű) rögzíti / feloldja a hangot a kiválasztott rétegen – így a hang magától szól tovább, amíg fel nem oldod.");
        Hu("kbd.release", "Release holds",
            "Elengedi a kiválasztott réteg rögzített (HOLD) hangjait. Shift+kattintás: az összes réteg hangjait elengedi.");
        Hu("kbd.piano", "Zongora",
            "Kattints a billentyűre a hang megszólaltatásához a kiválasztott rétegen; a billentyű alsó részére kattintva erősebb a hang (velocity 40–127). Lenyomott gombbal végighúzva glissando. HOLD módban a kattintás rögzíti a hangot. A számítógép billentyűzete: A W S E D F T G Y/Z H U J K O L P, oktáv: , és .");

        // ---- MIDI
        Hu("midi.channel", "Launchkey MIDI-csatorna → réteg",
            "Bekapcsolva a Launchkey MIDI-csatornája (1–4) a megfelelő réteget (L1–L4) játssza. Kikapcsolva minden hang a kiválasztott rétegre megy.");
        Hu("midi.ports", "MIDI portok", "A rendszerben talált MIDI-bemenetek listája.");
        Hu("midi.status", "MIDI állapot", "A Launchkey keresésének / csatlakozásának állapota és az utolsó MIDI-esemény.");
        Hu("status.voices", "Hangok", "A jelenleg megszólaló hangok (voice) száma az összes rétegen.");
        Hu("status.meter", "Szintjelző", "A master kimenet bal / jobb csatornájának szintje.");
    }
}

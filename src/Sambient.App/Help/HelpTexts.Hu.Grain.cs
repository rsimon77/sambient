namespace Sambient.App.Tips;

public static partial class HelpTexts
{
    private static void AddGrain()
    {
        Hu("grain.label", "GRAIN (szemcsés effekt)",
            "Send-effekt a reverb mellett: a rétegek GRAIN send-je egy tempóhoz szinkronizált, sztereó felvételi pufferbe vezeti a jelet, az effekt pedig ebből apró, ablakozott szemcsék (grainek) felhőjét játssza vissza – véletlen helyről, sebességgel, hangmagassággal és sztereó szórással. A TYPE 16 hangolt patch közül választ, a GRAIN A / GRAIN B makrógombok patchenként más-más paramétereket mozgatnak. A visszatérő jel a master FX elé kerül, a →REV pedig a reverbbe is beküldi (csillogó, shimmer-szerű textúrák).");

        string[] name = ["CLOUD", "SHIMMER", "OCT DWN", "RVSWELL", "STUTTER", "FROZEN", "SCATTER", "SLOWMO", "FIFTHS", "OCT RND", "SCALE", "GLITCH", "SMEAR", "RAIN", "TIDE", "CHOIR"];
        string[] body =
        [
            "Lágy, hangmagasság nélküli felhő: sűrű, hosszú szemcsék véletlen helyről, a sztereó képben szétszórva. A: sűrűség + szemcseméret, B: sztereó szórás + kezdőpont-szórás.",
            "Oktávval feljebb szóló csillogás visszacsatolással; a szemcsék egy része véletlenül oktávot vált. A: sűrűség + méret, B: a véletlen oktávváltás valószínűsége + enyhe sebességváltozás.",
            "Oktávval lejjebb szóló, nagy, lassú szemcsék: mély, szélesedő hangtest. A: sűrűség + méret, B: a hangmagasság az alaphang felé nyílik + sztereó szélesség.",
            "Fordított duzzadás: a szemcsék visszafelé szólnak, lassan felfutó, hirtelen végű burkolóval. A: sűrűség + méret, B: a szemcsék mekkora része szól előre (B jobbra = több előre) + sebesség.",
            "Ritmikus ismétlések közvetlenül a puffer vége mögül, szabályos időközökkel. A: ismétlési sűrűség + hossz, B: fordított szemcsék aránya + kezdőpont-szórás.",
            "Befagyasztott pad: a patch megállítja a felvételt, a hosszú szemcsék a pufferben tartott hangot játsszák, kvint- és oktávszínekkel. A: sűrűség + méret, B: a kvint / oktáv színek aránya + sebesség. (A patch megállítja a felvételt: előbb játssz a rétegen, utána válts erre a patchre, hogy a hang a pufferben maradjon.)",
            "Rövid, szórt szemcsék a teljes pufferből, részben fordítva: pettyes, pattogó textúra. A: sűrűség + méret, B: fordított arány + kezdőpont-szórás.",
            "Félsebességű szalag: a szemcsék lassabban, egy oktávval lejjebb játszódnak. A: sűrűség + méret, B: sebesség + kis fordított arány.",
            "Harmonikus glória: a szemcsék véletlenül kvintet vagy oktávot (föl és le) vesznek fel. A: sűrűség + méret, B: a hangköz-váltások aránya + sztereó szórás.",
            "Oktáv-véletlen: a szemcsék véletlenül egy oktávval feljebb vagy lejjebb szólnak. A: sűrűség + méret, B: a váltás valószínűsége + sebesség.",
            "A hangsor (SCALE) hangköveivel játszik: a szemcsék véletlenül a hangsorban maradó hangközt (2., 4., 5., oktáv) kapnak – önjátszó hárfa a bemenetből. A: sűrűség + méret, B: a váltás valószínűsége + kezdőpont-szórás.",
            "Mikro-glitchek: parányi, gyors, félig fordított szemcsék. A: sűrűség + méret, B: sebesség + fordított arány.",
            "Óriási, sűrű szemcsék visszacsatolással: elmosódó, lebegő massza. A: sűrűség + méret, B: sebesség + visszacsatolás.",
            "Eső: apró, felfelé hangolt, ritka cseppek. A: sűrűség + méret, B: a hangmagasság-váltás valószínűsége + sztereó szórás.",
            "Dagály: lassú, fele részben fordított, kicsit lelassított szemcsék, amelyek be- és kimosódnak. A: sűrűség + méret, B: fordított arány + sebesség.",
            "Kórus-pad: kvinttel feljebb szóló, puha szemcsék a hangsor hangközeivel és sok visszacsatolással. A: sűrűség + méret, B: a hangköz-váltás valószínűsége + hangmagasság.",
        ];
        for (int i = 0; i < name.Length; i++) Hu("grain.type." + i, "GRAIN · " + name[i], body[i]);

        Knob("knob.graina", "GRAIN A",
            "Az aktuális patch első makrógombja: patchenként két alapparamétert mozgat együtt (a legtöbbnél a szemcsék sűrűségét és méretét). Középállás = a patch eredeti hangja; ennél balra / jobbra ez csökken / nő.",
            "0 – 127 (63,5 = a patch)");
        Knob("knob.grainb", "GRAIN B",
            "Az aktuális patch második makrógombja: patchenként két másik paramétert mozgat (pl. hangmagasság-szórás és sebesség, fordított arány, kezdőpont-szórás). Középállás = a patch eredeti hangja.",
            "0 – 127 (63,5 = a patch)");
        Knob("knob.grainmix", "GRAIN MIX",
            "A grain effekt visszatérő (wet) jelének szintje a mixben. A rétegek GRAIN send-jei szabják meg, mennyi jel kerül a pufferbe, a MIX azt, hogy mennyit hallasz a felhőből.",
            "0 – 127");
        Knob("knob.graintoreverb", "GRAIN → REVERB",
            "Mennyit küld a grain effekt kimenete a reverbbe is. Nagy értéknél a szemcsefelhő a reverb farkába olvad – shimmer-szerű, kiterjedt textúrák. 0 = a grain szárazon marad.",
            "0 – 127");
        Knob("knob.grainsend", "GRAIN send",
            "Mennyit küld a réteg a grain effektbe (a LEVEL és PAN után). 0 = semennyit (a réteg nem kerül a pufferbe). Zárolható (P-lock) lépésenként, és MIDI-vel is tanítható.",
            "0 – 127");
        Knob("sp.grain", "LINE IN → GRAIN",
            "Mennyi megy a bemenet közvetlen keverékéből a grain effektbe. OFF = semmi.",
            "OFF, 1 – 127");
        Hu("grain.freeze", "FREEZE",
            "Megállítja a felvételi puffer írását: a szemcsék a pillanatnyilag benne lévő hangot játsszák tovább (befagyasztott pad), akkor is, ha a bemenet elhallgat. Újra kikapcsolva a puffer megint a bejövő jelet veszi fel.");
        Hu("grain.sync", "SYNC (felvételi hossz)",
            "A felvételi puffer hossza a tempóhoz kötve: 1/8, 1/4, 1/2 vagy 1 ütem a BPM szerint. Rövidebb puffernél a szemcsék a legutóbbi pillanatból szemeznek, hosszabbnál régebbi hangokat is előhoznak. A szemcsék mérete nem lehet nagyobb a puffernél.");
        Hu("grain.store", "STORE (patch mentése)",
            "A kiválasztott patch alapértékeibe beleégeti a GRAIN A / B gombok pillanatnyi állását (a gombok középre állnak vissza), és a patchet a projektben tárolja a neve alatt. A projekt megnyitásakor visszatölt, a gyári patch helyére lép.");
        Hu("grain.factory", "FACT (gyári patch)",
            "Törli a kiválasztott patch projektbeli, saját változatát: újra a gyári patch szól.");
        Hu("grain.user", "USER PATCH", "A kiválasztott patch a projektben tárolt saját változat (STORE), nem a gyári. A FACT visszaállítja a gyárit.");
        Hu("chain.grain", "GRAIN",
            "A grain effekt: a patch neve (a * saját patchet, az FRZ befagyasztást jelent) és a visszatérő jel szintje. A rétegek GRAIN send-jei táplálják; a kimenete a master FX elé, és a →REV szerint a reverbbe is kerül. Send nélkül a blokk halvány. Kattintás: a GRAIN szakasz felvillan.");
    }
}

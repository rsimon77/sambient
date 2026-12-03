namespace Sambient.App.Tips;

public static partial class HelpTexts
{
    public static readonly string[] ReverbNames = ["OFF", "SMALL L", "SMALL M", "SMALL H", "LARGE L", "LARGE M", "LARGE H", "INFINITY L", "INFINITY M", "INFINITY H", "MIRAGE"];
    public static readonly string[] FxNames = ["OFF", "TAPE DLY", "REV DLY", "DRIVE", "CRUSH", "TILT", "CHORUS"];

    private static void AddFx()
    {
        Hu("reverb.label", "REVERB", "A közös shimmer-reverb busz. A rétegek REVERB és SHIMMER send-je küld ide jelet; itt választod ki a reverb típusát és a visszatérő (wet) jel szintjét.");
        Knob("knob.reverbmix", "REVERB MIX", "A reverb visszatérő (wet) jelének szintje a mixben. A rétegek send-jei szabják meg, mennyi jel megy a reverbbe, a MIX azt, hogy mennyit hallasz belőle.", "0 – 127");

        string[] size = { "kis szoba", "nagy terem", "szinte végtelen, hatalmas tér" };
        string[] rt = { "kb. 1,5–2,3 s", "kb. 6,6–8,6 s", "több mint két perc" };
        string[] tone = { "sötét (L) – lágy, tompított, a magasak gyorsan csillapodnak", "semleges (M) – kiegyensúlyozott", "világos (H) – fényes, levegős" };
        Hu("reverb.type.0", "REVERB · OFF", "A reverb ki van kapcsolva: nincs visszhang, a send-ek hatástalanok.");
        for (int s = 0; s < 3; s++)
            for (int t = 0; t < 3; t++)
            {
                int idx = 1 + s * 3 + t;
                string sz = new[] { "SMALL", "LARGE", "INFINITY" }[s];
                Hu("reverb.type." + idx, "REVERB · " + ReverbNames[idx],
                    $"{char.ToUpper(size[s][0])}{size[s][1..]} ({rt[s]} lecsengés). Hangszín: {tone[t]}. A shimmer send a jelet +12 félhanggal (oktávval feljebb) vezeti a reverbbe, csillogó hatást adva.");
            }

        Hu("reverb.type.10", "REVERB · MIRAGE",
            "Hosszú, diffúz, kórusozott farok (kb. 14 s lecsengés): a késleltetővonalak lassú, véletlenszerű vándorlással modulálnak, ezért a farok enyhén „hullámzik” hangmagasságban, mintha délibáb lebegne. Sötétebb és lágyabb, mint az INFINITY. A shimmer send itt is +12 félhanggal vezeti a jelet a reverbbe.");

        Hu("fx.label", "MASTER FX", "A master effekt: egy insert effekt a teljes keverésen két makrógombbal (SPEED és AMOUNT), amelyek jelentése az effekt típusától függ.");
        string[] fxBody = [
            "Nincs effekt: a jel változatlanul halad át.",
            "Szalagos késleltetés: ping-pong visszhangok, enyhe hullámzással (wow/flutter), a visszacsatolás telítődik és sötétedik. A TIME mozgatásakor a hangmagasság szalagszerűen elcsúszik.",
            "Fordított késleltetés: a bejövő hang visszafelé szól vissza, átfedő ablakokkal – hátra felé duzzadó, ambient hatás.",
            "Torzítás (overdrive): aszimmetrikus lágy vágás 2× túlmintavételezéssel; erősebb meghajtásnál sötétebb, hogy a „sistergés” ne zavarjon.",
            "Bitcrusher + mintavétel-csökkentő: a bitmélységet (16→2 bit) és a mintavételi sebességet együtt rontja – digitális, szemcsés hang.",
            "Tilt EQ: egy pivot körül a mély és a magas sávot ellentétesen emeli / csökkenti – egyetlen gombbal sötétít vagy világosít.",
            "Sztereó kórus: csatornánként három modulált hang, a bal és jobb LFO ellenfázisban – tágas, selymes sokszorozás.",
        ];
        string[] spd = [
            "A SPEED nem hat, amíg nincs effekt kiválasztva.",
            "TIME: a késleltetés ideje, exponenciálisan 30 ms – 2 s.",
            "TIME: a visszafelé játszott ablak hossza, exponenciálisan 80 ms – 1,5 s.",
            "GAIN: a meghajtás mértéke, exponenciálisan 1× – 45×.",
            "BIT/RATE: a bitmélység (16 → 2 bit) és a mintavételi sebesség (a teljes → 4 %-a) együtt csökken.",
            "FREQ: a pivot (billenő-) frekvencia, exponenciálisan 150 Hz – 6 kHz.",
            "RATE: a kórus LFO-sebessége, exponenciálisan 0,05 – 5 Hz.",
        ];
        string[] amt = [
            "Az AMOUNT nem hat, amíg nincs effekt kiválasztva.",
            "AMOUNT: a visszacsatolás (ismétlések száma) és a keverés (wet) együtt nő.",
            "AMOUNT: a keverés (wet) és a visszacsatolás együtt nő.",
            "MIX: a torzított jel aránya a tiszta jelhez képest.",
            "MIX: a crushed jel aránya a tiszta jelhez képest.",
            "BALANCE: a tilt iránya és mértéke. Középen lapos; az egyik irányban a mélyek emelkednek és a magasak csökkennek, a másikban fordítva (±4,5 dB oldalanként).",
            "DEPTH/MIX: a moduláció mélysége és a keverés együtt nő.",
        ];
        for (int i = 0; i < 7; i++)
        {
            Hu("fx.type." + i, "FX · " + FxNames[i], fxBody[i]);
            Knob("knob.fxspeed." + i, i == 0 ? "FX SPEED" : "FX · " + new[] { "", "TIME", "TIME", "GAIN", "BIT/RATE", "FREQ", "RATE" }[i], spd[i], "0 – 127");
            Knob("knob.fxamount." + i, i == 0 ? "FX AMOUNT" : "FX · " + new[] { "", "AMOUNT", "AMOUNT", "MIX", "MIX", "BALANCE", "DEPTH/MIX" }[i], amt[i], "0 – 127");
        }

        Knob("knob.patternlevel", "PTN LVL (pattern szint)",
            "A pattern palette hangereje: a rétegek keveréke ezen megy át. 0 = néma, középállás = 0 dB, maximum = +6 dB.",
            "-végtelen … +6 dB (63,5 = 0 dB)");
        Hu("pattern.label", "PATTERN", "A pattern palette szintje és az effekt-sorrend (FX ROUTING).");
        Hu("fx.routing.post", "FX ROUTING · POST",
            "A master FX a pattern szint (PTN LVL) UTÁN van: ha a szintet lehúzod, az effekt farka (visszhang, lecsengés) tovább szól. Kattintásra PRE-re vált.");
        Hu("fx.routing.pre", "FX ROUTING · PRE",
            "A master FX a pattern szint (PTN LVL) ELŐTT van: a szint lehúzásával az effekt is elhallgat. Kattintásra POST-ra vált.");
    }

    private static void AddTuning()
    {
        Hu("tuning.label", "TUNING", "A hangolási rendszer: a temperamentum (a hangközök számítási módja), a réteg tonikája / koncert-hangmagassága, valamint a master és az összes réteg finomhangolása.");
        Hu("tuning.temperament", "TEMPERAMENT", "A pattern hangolási rendszere. A kiválasztott temperamentum minden rétegre érvényes; a KEY a réteg tonikáját / koncert-hangmagasságát adja meg.");
        string[] temp = [
            "Egyenletes temperálás (12-TET): a hagyományos zongorahangolás, minden félhang egyforma. KEY nincs.",
            "Tiszta dúr (just intonation, 5-limit): a hangközök egyszerű arányokból épülnek (pl. 5/4 nagyterc), tisztán rezegnek a tonika fölött – a KEY a tonika. A tonika megtartja a 12-TET magasságát.",
            "Tiszta moll (just intonation): a moll skála tiszta, egyszerű arányú hangközökkel (pl. 6/5 kisterc) – a KEY a tonika.",
            "Pythagoraszi hangolás (kvintlánc, kereszes írásmód): a hangok tiszta kvintek (3/2) láncából épülnek; tiszta kvintek, de tágabb (81/64) nagyterc. A KEY a tonika.",
            "Pythagoraszi hangolás (kvintlánc, bés írásmód): a tritónusz a Gb (1024/729) – a kvintlánc másik irányú elnevezése. A KEY a tonika.",
            "Solfeggio frekvenciák: a kiválasztott koncert-frekvencia (174–963 Hz) a C4-hez (60-as MIDI hang) rendelődik, a többi hang 12-TET-ben követi. A master tune és a réteg oktáv figyelmen kívül marad.",
            "Csakra-hangolás: a C4 hang a kiválasztott csakra-frekvencia (256–480 Hz), a többi 12-TET-ben követi. A master tune és a réteg oktáv figyelmen kívül marad.",
            "Bolygó-hangolás: a C4 hang a kiválasztott „bolygó” frekvenciája (kb. 194–352 Hz), a többi 12-TET-ben követi. A master tune és a réteg oktáv figyelmen kívül marad.",
        ];
        string[] tn = ["EQUA", "PR.MJ", "PR.MN", "PY.SH", "PY.FL", "SLFG", "CHKR", "PLNT"];
        for (int i = 0; i < temp.Length; i++) Hu("temperament." + i, "TEMPERAMENT · " + tn[i], temp[i]);

        Hu("key.equa", "KEY (nincs)", "Egyenletes temperálásnál (EQUA) nincs tonika, ezért a KEY inaktív.");
        Hu("key.tonic", "KEY · tonika",
            "A réteg tonikája (C … B): a tiszta / pythagoraszi hangolás erre a hangra épül, a tonika megtartja a 12-TET magasságát, a többi hang hozzá képest tisztán hangolódik.");
        Hu("key.solfeggio", "KEY · Solfeggio-frekvencia",
            "A C4-hez rendelt koncert-frekvencia Hz-ben (174, 285, 396, 417, 528, 639, 741, 852, 963); a többi hang 12-TET-ben követi.");
        Hu("key.chakra", "KEY · csakra",
            "Melyik csakra-frekvenciára hangolódik a C4 (1.–7., 256 – 480 Hz); a többi hang 12-TET-ben követi.");
        Hu("key.planetary", "KEY · bolygó",
            "Melyik bolygó-frekvenciára hangolódik a C4 (1.–7., kb. 194 – 352 Hz); a többi hang 12-TET-ben követi.");
        Knob("knob.mastertune", "MASTER TUNE",
            "A teljes rendszer finomhangolása centben (a 440 Hz-es A4 körül): lefelé / felfelé tolja az összes réteget. A kijelzés a Hz gombbal az A4 frekvenciájára váltható. A projekttel mentődik.",
            "-75 … +75 cent");
        Knob("knob.mastertune.special", "MASTER TUNE (inaktív)",
            "SLFG / CHKR / PLNT hangolásnál a master tune hatástalan: a kiválasztott koncert-hangmagasság változtatás nélkül érvényes.", "-75 … +75 cent");
        Hu("tuning.hz", "Hz kijelzés",
            "A MASTER TUNE kijelzése centről az A4 frekvenciájára (Hz) vált és vissza. Csak a kijelzést változtatja.");
        Knob("knob.tuneall", "TUNE ALL",
            "Valós idejű hangmagasság-eltolás az összes rétegre együtt, cent-pontossággal (±12 félhang). Dupla kattintás: nullázás. Játék közbeni pitch-csúsztatáshoz jó.",
            "-1200 … +1200 cent");
    }
}

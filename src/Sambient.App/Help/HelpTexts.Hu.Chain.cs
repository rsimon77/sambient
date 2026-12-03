namespace Sambient.App.Tips;

public static partial class HelpTexts
{
    /// <summary>Tooltips of the signal-flow strip (FX chain) above the FX row.</summary>
    private static void AddChain()
    {
        Hu("chain.view", "Jelút (signal flow)",
            "A hang útja a rétegektől a kimenetig. Minden blokk élő szintjelzőt és a legfontosabb beállítását mutatja; a nyilak zöldek, ha jel folyik rajtuk. " +
            "A kapcsolt FX ROUTING (PRE / POST) szerint a PTN LVL és a MASTER FX blokk helyet cserél. Kattints egy blokkra: a hozzá tartozó vezérlők felvillannak.");
        Hu("chain.line", "LINE IN",
            "A vonalbemenet (ha fut): a jele a keverékbe lép. „→ FX” esetén a master FX-en is átmegy (a szaggatott ív a keverési pontra mutat), BYPASS FX esetén megkerüli az FX-et és a pattern szintet, és közvetlenül a VOL elé érkezik. Kattintás: a SAMPLING fül megnyitása.");
        Hu("chain.layers", "LAYERS",
            "A négy réteg szintje a némítás után, a send-ek előtt (a halványabb oszlop némított réteg, a piros keretes a kijelölt). Kattintás: a leghangosabb réteg kijelölése.");
        Hu("chain.sends", "SENDS",
            "A reverb (R), a shimmer (S) és a grain (G) busz bemeneti szintje: a rétegek send-jei mennyit küldenek a közös shimmer-reverbbe és a grain effektbe. Kattintás: a REVERB szakasz felvillan.");
        Hu("chain.reverb", "REVERB",
            "A reverb típusa és visszatérő szintje (MIX); a sáv a wet jel szintjét mutatja. OFF esetén a blokk halvány, a send-ek hatástalanok. Kattintás: a REVERB szakasz felvillan.");
        Hu("chain.fx", "MASTER FX",
            "A master effekt típusa és két értéke (sebesség / mennyiség); a sáv az effekt kimenetének szintje. OFF = áthidalva (halvány blokk). Kattintás: a MASTER FX szakasz felvillan.");
        Hu("chain.ptn", "PTN LVL",
            "A pattern palette szintje dB-ben és a szint a blokk után. POST-ban az effekt előtt, PRE-ben az effekt után áll. Kattintás: a PATTERN szakasz felvillan.");
        Hu("chain.vol", "VOL",
            "A master hangerő dB-ben; a sáv a hangerő utáni, a lágy limiter előtti szintet mutatja.");
        Hu("chain.out", "OUT",
            "A kimenet bal (felső) és jobb (alsó) csatornájának csúcsszintje a lágy limiter után.");
    }
}

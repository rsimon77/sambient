namespace Sambient.App.Tips;

public static partial class HelpTexts
{
    private static void AddUi()
    {
        Hu("lcd", "LCD kijelző",
            "A kijelző első sora az aktuális palette-et mutatja (pl. B1-03 GLASSARP, sorban álló váltásnál a nyíllal jelölt következőt is), a második sor a kiválasztott réteget és a tempót. Bármelyik gomb, lista vagy kapcsoló érintésekor a második sor kb. 2 másodpercre a paraméter nevét és az új értékét írja ki, aztán visszaáll.");
        Hu("drawer.steps", "STEPS fül",
            "A lépés-sequencer részletei: AUTO-STEP, TIE, FOLLOW, a kijelölt lépés hangjai és zárolt (lock) paraméterei, másolás, törlés, transzponálás, véletlen lépés. A 16 lépésgomb a fiók felett mindig látszik.");
        Hu("drawer.roll", "PIANO ROLL fül",
            "A kiválasztott réteg sávja zongorahenger-szerkesztőben: hangok rajzolása, mozgatása, hosszának húzása, kijelölés, sebesség (velocity) sáv, FOLD és SCALE nézet.");
        Hu("drawer.patterns", "PATTERNS fül",
            "A 8 × 16 pattern-palette böngésző: banknak megfelelő fülek, 16 slot, mentés / visszatöltés, a palette hossza ütemben.");
        Hu("drawer.song", "SONG fül",
            "A projekt dal-lánca (chain): palette-ek sorrendje, ismétlések, LOOP és a RELAXATION (kifutás) beállításai, PLAY SONG.");
        Hu("drawer.tuning", "TUNING fül",
            "Hangolás: temperamentum (egyenletes, tiszta, Solfeggio, csakra, bolygó ...), kulcs / alaphang, MASTER TUNE és TUNE ALL.");
        Hu("drawer.midi", "MIDI fül",
            "MIDI-portok, csatornák, óra, program change és a Launchkey / MIDI-vezérlő beállításai.");
        Hu("drawer.sampling", "SAMPLING fül",
            "A NOISE-réteg mintái: line-in bemenet és felvétel.");
        Hu("drawer.keyboard", "KEYBOARD fül",
            "Képernyő-zongora a HOLD móddal és az oktáv-választóval. A számítógép billentyűzete a fül nélkül is játszik (A W S E D F T G Y/Z H U J K O L P).");
        Hu("drawer.toggle", "Fiók összecsukása",
            "Összecsukja a fiókot a fülsorra (több hely a hangszínszerkesztőnek), vagy újra kinyitja. A kiválasztott fül és az állapot megmarad a következő indításkor.");
        Hu("drawer.max", "Fiók maximalizálása",
            "A fiók átveszi a hangszínszerkesztő (réteg-szakasz) helyét, így több hely jut a zongorahengernek. A PIANO ROLL fülre váltva magától bekapcsol, más fülre váltva kikapcsol; a gombbal bármikor átállítható.");
        Hu("header.scale", "Felület mérete",
            "A teljes ablak vektoros nagyítása: 80 %, 90 %, 100 %, 110 %, 120 %, 135 % vagy 150 %. Gyorsbillentyű: Cmd + és Cmd − léptet, Cmd 0 visszaáll 100 %-ra (a View menüben is). A beállítás megmarad. Az ablak minimális mérete együtt skálázódik.");
        Hu("scale.item", "Méret",
            "Ennyi százalékra nagyítja / kicsinyíti a felületet.");
        Hu("project.menu", "Projekt menü",
            "New, Open, Recent (legutóbbi projektek), Save, Save As, Revert to Saved és a Sonicware Ambient preset importja. Ugyanezek a File menüben is megvannak, gyorsbillentyűkkel.");
        Hu("stepper.prev", "Előző érték",
            "Az előző elem a listában (a lista közepére kattintva az egész lista kinyílik). Letiltott elemeket kihagy.");
        Hu("stepper.next", "Következő érték",
            "A következő elem a listában (a lista közepére kattintva az egész lista kinyílik). Letiltott elemeket kihagy.");
    }
}

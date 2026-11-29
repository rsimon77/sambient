namespace Sambient.App.Tips;

public static partial class HelpTexts
{
    private static void AddSequencer()
    {
        Hu("seq.view.steps", "STEPS (lépésrács)",
            "A kiválasztott réteg sávja 16 lépéses oldalakra osztva, lépésgombokkal. Kattintás: kijelöli a lépést; lenyomva tartott lépés + lejátszott billentyű = hang közvetlen felvétele; lenyomva tartott lépés + knob = P-lock.");
        Hu("seq.view.roll", "PIANO ROLL",
            "A réteg sávja hangmagasság × idő rácson szerkeszthető: hangok rajzolása, mozgatása, nyújtása, kijelölése, velocity és valószínűség. Ugyanazokat az adatokat látod, mint a lépésrácson.");
        Hu("seq.autostep", "AUTO-STEP",
            "Lépésenkénti felvételnél (REC be, leállítva) a kurzor automatikusan a következő lépésre ugrik, amint elengedted a lenyomott billentyűket – így akkordokat és sorokat gyorsan bevihetsz.");
        Hu("seq.tie", "TIE (kötés)",
            "Kötött hang bevitele: kattints a kezdő lépésre, játssz le és tarts nyomva egy billentyűt, majd kattints a végső lépésre. A hang a két lépés között végig szól (hosszú hang).");
        Hu("seq.follow", "FOLLOW",
            "A látható 16 lépéses oldal követi a lejátszófejet, így mindig azt az oldalt látod, ahol a lejátszás tart.");
        Hu("seq.page", "Lépésoldal",
            "A 16 lépéses oldalak közti váltás (1–16, 17–32, …). Csak azok az oldalak aktívak, amelyek legalább egy lépése a sáv hosszán (LENGTH) belül van.");
        Hu("seq.step", "Lépésgomb",
            "Kattintás: kijelöli a lépést. Tartsd lenyomva és játssz egy hangot (vagy mozgass egy knobot), hogy közvetlenül hangot / P-lockot rögzíts rá. Jobb klikk: lépésmenü (valószínűség, törlés, másolás, beillesztés, Sound lock). A kék lépésen van hang, a jelző pont P-lockot, a zöld sáv kötést jelöl.");
        Hu("seq.step.lockdot", "P-lock jelző",
            "Ezen a lépésen paraméterzár (P-lock) van: a lépés lejátszásakor a rögzített paraméterértékek érvényesülnek.");

        Hu("roll.tool.draw", "DRAW eszköz",
            "Kattintás egy üres cellára: hang hozzáadása (húzással a hossza állítható). Hang húzása: mozgatás; a jobb szélének húzása: átméretezés. Cmd/Ctrl nyomva tartva téglalapos kijelölés.");
        Hu("roll.tool.select", "SELECT eszköz",
            "Húzz téglalapot az üres helyen a hangok kijelöléséhez. A kijelölt hangok együtt mozgathatók, másolhatók és a valószínűségük állítható.");
        Hu("roll.tool.erase", "ERASE eszköz",
            "Kattints egy hangra, vagy húzd át a hangok fölött a törléshez. A jobb gomb bármelyik eszköznél törlést jelent.");
        Hu("roll.fold", "FOLD",
            "Csak azokat a hangmagasságokat mutatja, amelyeken van hang – így kompakt, áttekinthető sorokat kapsz.");
        Hu("roll.scale", "SCALE",
            "Kiemeli a réteg tonikájához (KEY) tartozó skála sorait. Csak PR.MJ / PR.MN hangolásnál elérhető (dúr / moll skála).");
        Hu("roll.undo", "UNDO", "Visszavonja az utolsó piano roll szerkesztést.", shortcut: "Cmd/Ctrl+Z");
        Hu("roll.redo", "REDO", "Újra végrehajtja a visszavont szerkesztést.", shortcut: "Shift+Cmd/Ctrl+Z");
        Hu("roll.prob", "PROB (valószínűség)",
            "A kijelölt hangokhoz tartozó lépés(ek) valószínűségét állítja (25–100 %). Kisebb érték esetén a lépés csak olykor szólal meg, véletlenszerűen minden ciklusban újra eldöntve.",
            range: "25 / 50 / 75 / 90 / 100 %");
        Hu("roll.view", "Piano roll",
            "Bal oldalt a hangmagasságok billentyűi, felül a lépésléc, alul a velocity sáv.\n" +
            "Kattintás = hang hozzáadása (húzás = hossz) · húzás = mozgatás · jobb szél = átméretezés\n" +
            "Jobb klikk / söprés = törlés · Shift+kattintás = kijelölés bővítése · Cmd/Ctrl+húzás = téglalapos kijelölés\n" +
            "Cmd/Ctrl+A / C / X / V / Z = mind / másolás / kivágás / beillesztés / visszavonás · nyilak = léptetés (Shift = oktáv)\n" +
            "Cmd+görgő = idő nagyítása · Alt+görgő = hangmagasság nagyítása · Shift+görgő = oldalra görgetés\n" +
            "Lépésléc, felső rész: kattintás a számra = lépés kijelölése, az END jelölő húzása = sávhossz\n" +
            "Lépésléc, alsó csík: lejátszófej (háromszög) húzása vagy kattintás = ugrás az adott lépésre (Alt = lépések között is). Lejátszás közben azonnal odaugrik, leállítva a PLAY innen indul (a kezdőpontot a STOP újabb megnyomása törli)\n" +
            "Velocity sáv: húzás a sávon = erősség beállítása (húzással több hangon is)",
            shortcut: "Esc = kijelölés megszüntetése");
        Hu("roll.info", "Kijelölés információ", "A kijelölt hang(ok) adatai: hangnév, lépés, hossz, velocity és valószínűség.");

        Hu("step.details", "Kijelölt lépés", "A kijelölt lépés száma és valószínűsége. Jobb klikk egy lépésgombon: lépésmenü.");
        Hu("step.note.delete", "Hang törlése", "Törli ezt a hangot a kijelölt lépésről.");
        Hu("step.lock.delete", "Zár törlése", "Törli ezt a paraméterzárat (P-lock) a kijelölt lépésről.");

        Hu("seq.length", "LENGTH (sávhossz)",
            "A kiválasztott réteg sávjának hossza lépésben. A rétegek hossza különböző lehet, így poliritmusok és fázisban eltolódó ciklusok alakulhatnak ki.",
            range: "1 – 64 lépés");
        Hu("seq.note", "NOTE (lépéshossz)",
            "Egy lépés időtartama a tempóhoz képest (1/16 = tizenhatod, T = triola, ponttal = pontozott). Az arpeggiátornál ugyanez a sebesség. Rövidebb érték = gyorsabb sáv.",
            range: "8/1 … 1/32");
        Hu("seq.rndstep", "RND STEP",
            "Az RND SEQ bekapcsolt állapotában a sáv ekkora lépésblokkokra oszlik, és a blokkok véletlen sorrendben játszódnak le (a blokkon belül a lépések sorban). OFF = nincs keverés.",
            range: "OFF / 1 / 2 / 4 / 8 / 16 lépés");
        Hu("seq.dup2", "DUPLICATE ×2", "Megduplázza a sáv hosszát: a meglévő lépéseket lemásolja a hosszabbított részre (legfeljebb 64 lépésig).");
        Hu("seq.dup4", "DUPLICATE ×4", "Megnégyszerezi a sáv hosszát: a meglévő lépéseket háromszor lemásolja a hosszabbított részre (legfeljebb 64 lépésig).");
        Hu("seq.clearnotes", "CLEAR NOTES", "Törli a kiválasztott réteg sávjának minden hangját. A P-lockok megmaradnak.");
        Hu("seq.clearlocks", "CLEAR LOCKS", "Törli a kiválasztott réteg sávjának minden paraméterzárát (P-lock). A hangok megmaradnak.");
        Hu("seq.rndseq", "RND SEQ",
            "Véletlenszerű lépéssorrend: be van kapcsolva minden rétegre. A blokk méretét rétegenként az RND STEP adja; ha az OFF, a sáv a megszokott sorrendben játszik.");
        Hu("seq.transpose", "TRANSPOSE",
            "Az egész pattern eltolása félhangokban – a tárolt hangok nem változnak, csak a lejátszás. SLFG / CHKR / PLNT hangolásnál a skála kulcsát tolja el.",
            range: "-12 … +12 félhang");
        Hu("seq.muteseq", "MUTE: SEQ / SND",
            "A némítás módja. Kikapcsolva (SND): a lenémított réteg teljesen néma, bárki játssza. Bekapcsolva (SEQ): csak a szekvenszer hangjai némulnak el a lenémított rétegen, a billentyűzettel továbbra is játszhatod.");
    }

    private static void AddPatterns()
    {
        Hu("pattern.bank", "Bank fül",
            "A pattern palette-ek 8 bankba rendezettek (B1–B8), bankonként 16 slottal: összesen 128 palette. Kattints a bank megnyitásához; a slotok a banktól függően változnak.");
        Hu("pattern.save", "SAVE",
            "Elmenti a szerkesztett palette-et (a pattern hangjait, rétegbeállításait és effektjeit) a jelenlegi slotba. A sötétebb slot már mentett saját másolatot tartalmaz.");
        Hu("pattern.reload", "RELOAD",
            "Eldobja a szerkesztéseidet, és újratölti a palette-et a slotjából (gyári preset vagy mentett másolat).");
        Hu("pattern.slot", "Palette slot",
            "Kattintás: kiválasztja a palette-et (lejátszás közben a pattern-ciklus végén vált be). Jobb klikk: betöltés azonnal / mentés ide / init / átnevezés / gyári visszaállítás. A sötétebb slot saját mentést tartalmaz; a narancs szám a lánc-pozíciót jelzi.");
        Hu("pattern.chainpos", "Pozíció a láncban", "A palette ennél a sorszámnál (vagy sorszámoknál) szerepel a dal-láncban.");
        Hu("pattern.slotname", "Slot neve", "Írd be a palette nevét (legfeljebb 8 karakter), majd Enter; Esc = mégse.");

        Hu("chain.edit", "CHAIN EDIT",
            "Bekapcsolt állapotban a palette-slotra kattintás nem betölti, hanem hozzáfűzi a palette-et a dal-lánchoz.");
        Hu("chain.loop", "LOOP", "Az utolsó palette után a dal elölről kezdődik.");
        Hu("chain.repeats", "REPEATS",
            "Hány pattern-ciklust játszik le minden palette, mielőtt a lánc továbblép. Relaxation módban 2–10 ciklus állítható.",
            range: "1 – 99 (Relaxation: 2 – 10)");
        Hu("chain.relaxation", "RELAXATION",
            "Az ismétlések után a hang kiúszik (fade out), majd a következő palette beúszik (fade in) – lassú, ambient átmenetekhez.");
        Hu("chain.fade", "FADE",
            "A relaxation kiúsztatás / beúsztatás időtartama másodpercben.",
            range: "5 – 30 s");
        Hu("chain.fade.item", "Fade idő", "A relaxation átúszás hossza másodpercben.");
        Hu("chain.rrst", "R.RST (reverb reset)",
            "Minden palette-váltáskor kiüríti a reverb farkát. Kikapcsolva a reverb csak akkor áll újra, ha a reverb típusa megváltozik – így a lecsengés átúszik az új palette alá.");
        Hu("chain.play", "PLAY SONG",
            "A dal-lánc lejátszása az első bejegyzéstől (vagy a kijelölttől). Ez eltér a PLAY-től, ami mindig csak az aktuális pattern-t játssza.");
        Hu("chain.clear", "CLEAR", "Törli a dal-lánc összes bejegyzését.");
        Hu("chain.item", "Lánc-bejegyzés", "Kattints a kijelöléséhez: a PLAY SONG innen indul.");
        Hu("chain.item.up", "Korábbra", "A bejegyzés egy hellyel előrébb kerül a láncban.");
        Hu("chain.item.down", "Később", "A bejegyzés egy hellyel hátrébb kerül a láncban.");
        Hu("chain.item.remove", "Eltávolítás", "Kiveszi a bejegyzést a láncból.");
    }
}

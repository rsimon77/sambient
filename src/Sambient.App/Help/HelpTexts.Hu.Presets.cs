namespace Sambient.App.Tips;

public static partial class HelpTexts
{
    private static void AddPresets()
    {
        Hu("preset.box", "Réteg-preset",
            "A kiválasztott réteg hangját (hullám, struktúra, szűrő, burkoló, LFO-k, hangmód, szint, pan, küldések ...) tartalmazó preset neve; a • jel azt mutatja, hogy a preset betöltése óta módosítottad. A kattintás megnyitja a kereshető listát (FACTORY = a gyári palette-ekből származtatott, USER = saját). A szekvencia nem változik. Sambient-extra: az eredeti hangszernek csak teljes Pattern Palette-je van.");
        Hu("preset.prev", "Előző preset",
            "Az előző preset a listában (a rétegnek megfelelő típusból: SYNTH a 1–3., NOISE a 4. rétegnél).");
        Hu("preset.next", "Következő preset",
            "A következő preset a listában (a rétegnek megfelelő típusból: SYNTH a 1–3., NOISE a 4. rétegnél).");
        Hu("preset.filter", "Preset keresése",
            "Gépelj egy részletet a névből: a lista azonnal szűkül (FACTORY és USER csoport is).");
        Hu("preset.menu", "Preset menü",
            "Mentés saját presetként, a saját preset átnevezése vagy törlése. A gyári presetek nem módosíthatók.");
        Hu("preset.save", "Save as preset…",
            "A réteg jelenlegi hangját elmenti a saját (USER) preset-könyvtárba, minden projekt számára. Azonos nevű saját preset felülíródik.");
        Hu("preset.rename", "Rename preset…",
            "A kiválasztott saját preset átnevezése (gyári presetre nem működik).");
        Hu("preset.delete", "Delete preset",
            "A kiválasztott saját preset törlése a könyvtárból. A réteg hangja nem változik.");
        Hu("preset.name.input", "Preset neve",
            "Legfeljebb 24 karakter. Ugyanilyen nevű saját preset felülíródik.");
        Hu("strip.preset", "Réteg-preset",
            "A rétegre utoljára betöltött preset neve; • = azóta módosítottad, — = nincs betöltött preset (új palette betöltése után is).");
        Hu("spectrum", "Spektrumanalizátor",
            "Valós idejű spektrum (20 Hz – 20 kHz logaritmikus tengely, −90…0 dBFS, 1/6 oktáv simítással). A kitöltött görbe a pillanatnyi szint, a sárga vonal a lassan lecsengő csúcs-érték. A jobb felső kapcsoló választja ki a forrást.");
        Hu("spectrum.source.layer", "Analizátor: RÉTEG",
            "Az analizátor a kiválasztott réteg kimenetét mutatja (szint és pan után, mono összegként). Kattintásra a MASTER kimenetre vált.");
        Hu("spectrum.source.master", "Analizátor: MASTER",
            "Az analizátor a teljes master kimenetet mutatja (reverb, FX és hangerő után). Kattintásra a kiválasztott rétegre vált.");
    }
}

namespace Sambient.App.Tips;

public static partial class HelpTexts
{
    private static void AddImport()
    {
        Hu("project.import", "Import… (Ambient Ø preset)",
            "LIVEN Ambient Ø pattern-palette exportok (.syx, vagy .syx fájlokat tartalmazó .zip) beolvasása. Több fájl is kijelölhető. Utána egy ablakban kiválasztható, melyik palette-ek kerüljenek a projektbe, és hová.");
        Hu("project.importpack", "Import Preset Pack…",
            "Natív Sambient preset-csomag (.sambientpack) beolvasása. A csomag kész palette-eket tartalmaz (név, kategória, leírás): ezek minden Sambient-funkciót hordozhatnak (akkord mód, GRAIN, MIRAGE, p-lock). Utána ugyanaz az ablak nyílik meg, mint a hardver-importnál: kiválaszthatod, melyik palette-ek kerüljenek a projektbe, és hová (alapból a következő szabad felhasználói helyekre).");
        Hu("ambimp.list", "Talált palette-ek",
            "A kiválasztott fájlokban talált pattern palette-ek (preset-csomagnál a kategória és a leírás látszik, a tooltip a címkéket is mutatja). A pipa nélküliek kimaradnak. A figyelmeztetések száma azt mutatja, hány dolgot nem sikerült hűen átvenni (a pontos lista a tooltipben látszik).");
        Hu("ambimp.warnings", "Figyelmeztetések",
            "Az átvétel során talált eltérések: a készülék olyan beállításai, amelyeket a Sambient nem ismer vagy a formátumból még nem fejtettünk meg. Ezek alapértékkel kerülnek be.");
        Hu("ambimp.nextfree", "Következő szabad helyekre",
            "A palette-ek a felhasználói bankok (5–8) első szabad (INIT nevű) helyeire kerülnek, sorban. Semmi nem íródik felül.");
        Hu("ambimp.startat", "Megadott helytől kezdve",
            "A palette-ek a megadott bank / slot helytől kezdve, egymás után kerülnek be. A már használt (nem INIT) helyek felülíródnak: ezt a program külön megerősítteti.");
        Hu("ambimp.bank", "Bank", "A kezdő bank (1–8). Az 1–4. bank a gyári palette-eket tartalmazza.", range: "1 – 8");
        Hu("ambimp.slot", "Slot", "A kezdő slot a banken belül (1–16).", range: "1 – 16");
        Hu("ambimp.plan", "Cél helyek", "Előnézet: melyik palette melyik helyre kerül, és hány meglévő palette íródna felül.");
        Hu("ambimp.ok", "Import", "Beírja a kijelölt palette-eket a projektbe a tervezett helyekre, és a projektet módosítottnak jelöli (mentésig nem íródik fájlba).");
        Hu("ambimp.cancel", "Mégse", "Bezárja az ablakot, a projekt nem változik.");
    }
}

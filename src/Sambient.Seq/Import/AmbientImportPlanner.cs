namespace Sambient.Seq.Import;

public enum ImportTargetMode { NextFree, StartingAt }

/// <summary>One imported pattern and the slot it will be written to.</summary>
public sealed record ImportAssignment(int Bank, int Slot, string Name, PatternPalette Palette, IReadOnlyList<string> Warnings, bool Overwrites, string? ExistingName);

/// <summary>Where a set of converted patterns goes inside a project, and what would be overwritten.</summary>
public sealed class ImportPlan
{
    public List<ImportAssignment> Assignments { get; } = [];
    /// <summary>Patterns that did not fit (no free slot / past the last slot).</summary>
    public int NotPlaced { get; set; }
    public int OverwriteCount => Assignments.Count(a => a.Overwrites);
}

/// <summary>Slot selection for "Import Sonicware Ambient preset": next free user slots (INIT in banks 5-8) or a fixed start slot.</summary>
public static class AmbientImportPlanner
{
    public const string InitName = "INIT";

    /// <summary>A slot is free when its palette is named INIT (the default of banks 5-8).</summary>
    public static bool IsFree(Project project, int bank, int slot) => project.GetName(bank, slot).Trim() == InitName;

    public static ImportPlan Plan(Project project, IReadOnlyList<AmbientConversion> items, ImportTargetMode mode, int startBank = 4, int startSlot = 0)
    {
        var plan = new ImportPlan();
        int next = mode == ImportTargetMode.NextFree ? PatternBank.PresetBanks * PatternBank.SlotsPerBank : Math.Clamp(startBank, 0, PatternBank.Banks - 1) * PatternBank.SlotsPerBank + Math.Clamp(startSlot, 0, PatternBank.SlotsPerBank - 1);
        foreach (var it in items)
        {
            if (mode == ImportTargetMode.NextFree)
                while (next < Project.SlotCount && !IsFree(project, next / PatternBank.SlotsPerBank, next % PatternBank.SlotsPerBank)) next++;
            if (next >= Project.SlotCount) { plan.NotPlaced++; continue; }
            int bank = next / PatternBank.SlotsPerBank, slot = next % PatternBank.SlotsPerBank;
            bool free = IsFree(project, bank, slot);
            plan.Assignments.Add(new ImportAssignment(bank, slot, it.Palette.Name.TrimEnd(), it.Palette, it.Warnings, !free, free ? null : project.GetName(bank, slot).TrimEnd()));
            next++;
        }
        return plan;
    }

    /// <summary>Writes the plan into the project (marks it dirty). Returns the number of slots written.</summary>
    public static int Apply(Project project, ImportPlan plan)
    {
        int n = 0;
        foreach (var a in plan.Assignments) { project.SetPalette(a.Bank, a.Slot, a.Palette); n++; }
        return n;
    }
}

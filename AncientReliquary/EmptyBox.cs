using AncientReliquary.Rules;
using Kiln;

namespace AncientReliquary;

/// <summary>Moves everything out of a box into the normal chests of the same base. Run it before removing the mod.</summary>
public static class EmptyBox
{
    /// <summary>Moves what fits and leaves the rest in the box. Each move is the game's own, so gear keeps its state.</summary>
    public static async Task<string> Run(EntityId box)
    {
        if (!KilnFeatures.Ready || !Items.CheckedMovesAvailable) return "Kiln cannot move items safely on this game version. Nothing was moved.";
        if (Bases.Of(box) is not { } home) return "The box is not in a base.";

        var chests = Bases.Chests(home.Id).Where(c => BoxRules.IsGameChest(Spawn.Inspect(c)?.TemplateName ?? "")).ToList();
        if (chests.Count == 0) return "There is no normal chest in this base. Place some first. Nothing was moved.";

        int moved = 0;
        foreach (EntityId chest in chests)
        {
            foreach (InventorySlot slot in Items.Read(box)?.Slots.Where(s => !s.IsEmpty).ToList() ?? [])
            {
                if (Items.Read(chest)?.FreeSlots() is null or 0) break; // full: go on with the next chest
                MoveResult result = await Items.MoveChecked(box, slot, chest, slot.Count);
                moved += result.Done;
            }
        }

        int left = Items.Read(box)?.UsedSlots ?? -1;
        return left == 0
            ? $"The reliquary is empty. Moved {moved} items into {chests.Count} chest(s)."
            : $"Moved {moved} items, but {left} stack(s) are still in the reliquary. Place more chests and run this again.";
    }
}

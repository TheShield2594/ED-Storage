using AncientReliquary.Rules;
using Kiln;

namespace AncientReliquary;

/// <summary>
/// Moves everything out of a box into the normal chests of the same base, in stacks of the game's normal size. Run it before
/// removing the mod: without the mod the game cuts bigger stacks down and deletes the rest.
/// </summary>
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
        string problem = "";
        foreach (EntityId chest in chests)
        {
            int slots = Items.Read(chest)?.Slots.Count ?? 0;
            for (int slot = 0; slot < slots; slot++)
            {
                if (Items.Read(chest)?.Slots[slot] is not { IsEmpty: true }) continue; // filled, or the chest is gone
                while (true) // fill this one slot up to the game's normal size, in steps the game can split
                {
                    if (Items.Read(chest)?.Slots[slot] is not { } spot) break;
                    if (Items.Read(box)?.Slots.FirstOrDefault(s => !s.IsEmpty && (spot.IsEmpty || s.Item == spot.Item)) is not { } stack) break;
                    int room = StackSizes.Normal(stack.Item) - spot.Count;
                    if (room <= 0) break;
                    MoveResult result = await Items.MoveChecked(box, stack, chest, Stock.Portion(stack.Count, room), spot);
                    moved += result.Done;
                    if (result.Succeeded) continue;
                    problem = $" Last problem: {result.Status}, {result.Message}";
                    break;
                }
            }
        }

        int left = Items.Read(box)?.UsedSlots ?? -1;
        return left == 0
            ? $"The reliquary is empty. Moved {moved} items into {chests.Count} chest(s)."
            : $"Moved {moved} items, but {left} stack(s) are still in the reliquary. Place more chests and run this again.{problem}";
    }
}

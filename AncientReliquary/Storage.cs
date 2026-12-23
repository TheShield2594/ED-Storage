using AncientReliquary.Rules;
using Kiln;

namespace AncientReliquary;

/// <summary>How a move ended: how many items moved, and whether it stopped because the other side was full.</summary>
public readonly record struct Moved(long Count, bool Full);

/// <summary>
/// Reads and moves real stacks. Works on lists of containers, so linked boxes can come later. Server only, tick thread only.
/// </summary>
public static class Storage
{
    /// <summary>Every filled ordinary slot. Worn gear, currency and the like are left out.</summary>
    public static List<Stack> Read(IReadOnlyList<EntityId> containers)
    {
        if (!KilnFeatures.Ready) return [];
        List<Stack> stacks = [];
        for (int i = 0; i < containers.Count; i++)
        {
            var slots = Items.Read(containers[i])?.Slots ?? [];
            for (int slot = 0; slot < slots.Count; slot++)
            {
                InventorySlot s = slots[slot];
                if (s.IsEmpty || s.IsEquipped || s.Category != InventoryCategory.Generic) continue;
                stacks.Add(new Stack(i, slot, s.Item.Value, s.ItemEntity.Value, s.Count, s.Level, (int)(s.Rarity ?? 0),
                    Items.Get(s.Item)?.MaxStack ?? s.Count));
            }
        }
        return stacks;
    }

    /// <summary>
    /// Moves up to <paramref name="count"/> of one entry, stack by stack. Everything is read again before each stack, and the
    /// game itself checks that the slot still holds what we read. So when two players grab the same stack, one gets it and
    /// the other's move finds the next stack or stops. Nothing is ever taken without arriving: each move is one transaction.
    /// </summary>
    /// <param name="mayGoOn">Asked before every stack: is the player still there and near?</param>
    public static async Task<Moved> Move(IReadOnlyList<EntityId> from, IReadOnlyList<EntityId> to, Entry wanted, long count, Func<bool> mayGoOn)
    {
        if (!KilnFeatures.Ready || !Items.CheckedMovesAvailable) return new Moved(0, false);
        long moved = 0;
        int target = 0, changed = 0;
        bool smallSteps = false;
        HashSet<(int, int)> refused = []; // the game keeps held items and the action bar where they are

        while (moved < count && target < to.Count && mayGoOn())
        {
            if (Stock.Next(Read(from), wanted, refused) is not { } stack) return new Moved(moved, false);
            EntityId source = from[stack.Container];
            InventorySlot slot = Items.Read(source)!.Slots[stack.Slot];

            int portion = Stock.Portion(stack.Count, count - moved);
            if (smallSteps) portion = Math.Min(portion, Stock.MostSplitOff);
            MoveResult result = await Items.MoveChecked(source, slot, to[target], portion);
            moved += result.Done;
            switch (result.Status)
            {
                case ItemsStatus.Done: break;
                // A big stack may arrive in part only because the game had to split it. Go on in steps it can split.
                case ItemsStatus.Partial when portion > Stock.MostSplitOff: smallSteps = true; break;
                case ItemsStatus.Partial or ItemsStatus.NoRoom: target++; break; // this container is full: try the next
                case ItemsStatus.SlotChanged when ++changed < 20: break;          // someone else was faster: read again
                case ItemsStatus.Refused: refused.Add((stack.Container, stack.Slot)); break;
                default: return new Moved(moved, false);
            }
        }
        return new Moved(moved, target >= to.Count);
    }
}

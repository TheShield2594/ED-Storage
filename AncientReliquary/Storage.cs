using AncientReliquary.Rules;
using Kiln;

namespace AncientReliquary;

/// <summary>How a move ended: how many items moved, and whether it stopped because the other side was full.</summary>
public readonly record struct Moved(long Count, bool Full);

/// <summary>One side of a move: a player's backpack, or our boxes. A list, so linked boxes can come later.</summary>
public sealed record Side(IReadOnlyList<EntityId> Containers, bool AreBoxes)
{
    public static Side Backpack(EntityId player) => new([player], false);
    public static Side Boxes(params EntityId[] boxes) => new(boxes, true);
}

/// <summary>Reads and moves real stacks. Server only, tick thread only.</summary>
public static class Storage
{
    /// <summary>Every filled ordinary slot. Worn gear, currency and cores in a box's sockets are left out.</summary>
    public static List<Stack> Read(Side side)
    {
        if (!KilnFeatures.Ready) return [];
        List<Stack> stacks = [];
        for (int i = 0; i < side.Containers.Count; i++)
        {
            var slots = Items.Read(side.Containers[i])?.Slots ?? [];
            for (int slot = 0; slot < slots.Count; slot++)
            {
                InventorySlot s = slots[slot];
                if (s.IsEmpty || s.IsEquipped || s.Category != InventoryCategory.Generic) continue;
                if (side.AreBoxes && slot >= BoxSpace.FirstSocket && KeepingCores.RoomOf(s.Item.Value) > 0) continue;
                stacks.Add(new Stack(i, slot, s.Item.Value, s.ItemEntity.Value, s.Count, s.Level, (int)(s.Rarity ?? 0), StackSize(s)));
            }
        }
        return stacks;
    }

    /// <summary>The room in one box, or null if it cannot be read now.</summary>
    public static BoxSpace? SpaceOf(EntityId box) => KilnFeatures.Ready && Items.Read(box) is { Initialized: true } contents
        ? new BoxSpace([.. contents.Slots.Select(s => new SlotUse(s.Item.Value, !s.ItemEntity.IsNone, s.Count))], KeepingCores.RoomOf)
        : null;

    /// <summary>
    /// Moves up to <paramref name="count"/> of one entry, stack by stack. Everything is read again before each stack, and the
    /// game itself checks that the slot still holds what we read. So when two players grab the same stack, one gets it and
    /// the other's move finds the next stack or stops. Nothing is ever taken without arriving: each move is one transaction.
    /// </summary>
    /// <param name="mayGoOn">Asked before every stack: is the player still there and near?</param>
    public static async Task<Moved> Move(Side from, Side to, Entry wanted, long count, Func<bool> mayGoOn)
    {
        if (!KilnFeatures.Ready || !Items.CheckedMovesAvailable) return new Moved(0, false);
        long moved = 0;
        int target = 0, changed = 0;
        bool smallSteps = false;
        HashSet<(int, int)> refused = []; // the game keeps held items and the action bar where they are

        while (moved < count && target < to.Containers.Count && mayGoOn())
        {
            if (Stock.Next(Read(from), wanted, refused) is not { } stack) return new Moved(moved, false);
            EntityId source = from.Containers[stack.Container], goal = to.Containers[target];
            InventorySlot slot = Items.Read(source)!.Slots[stack.Slot];
            int portion = Stock.Portion(stack.Count, count - moved);

            // In a backpack the game chooses the slot. In a box we do: it must never be a socket, or one more than the cores allow.
            InventorySlot? spot = null;
            if (to.AreBoxes)
            {
                if (SpaceOf(goal)?.Place(stack.Item, stack.Gear != 0, stack.StackSize) is not { } place) { target++; continue; }
                spot = Items.Read(goal)!.Slots[place.Slot];
                portion = Stock.Portion(stack.Count, Math.Min(count - moved, place.Room));
            }
            else if (smallSteps) portion = Math.Min(portion, Stock.MostSplitOff);

            MoveResult result = await Items.MoveChecked(source, slot, goal, portion, spot);
            moved += result.Done;
            switch (result.Status)
            {
                case ItemsStatus.Done: break;
                // A big stack may arrive in part only because the game had to split it. Go on in steps it can split.
                case ItemsStatus.Partial when portion > Stock.MostSplitOff: smallSteps = true; break;
                // Someone else was faster: read again.
                case ItemsStatus.SlotChanged when ++changed < 20: break;
                case ItemsStatus.NoRoom when spot != null && ++changed < 20: break;
                case ItemsStatus.Partial or ItemsStatus.NoRoom: target++; break; // this container is full: try the next
                case ItemsStatus.Refused: refused.Add((stack.Container, stack.Slot)); break;
                default: return new Moved(moved, false);
            }
        }
        return new Moved(moved, target >= to.Containers.Count);
    }

    private static int StackSize(InventorySlot s) => Items.Get(s.Item)?.MaxStack ?? s.Count;
}

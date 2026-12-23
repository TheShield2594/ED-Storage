using AncientReliquary.Rules;
using Kiln;

namespace AncientReliquary;

/// <summary>Puts Keeping Cores into a box's sockets and takes them out. Each step is one checked move of the game, so a core
/// is always either in the box or in the backpack. Server only, tick thread only.</summary>
public static class Sockets
{
    /// <summary>Takes the core out of a socket, if the stacks in the box still fit without it.</summary>
    public static async Task<string> Take(EntityId player, EntityId box, int socket)
    {
        if (Storage.SpaceOf(box) is not { } space || space.Cores[socket] == 0) return "There is no core in that socket.";
        if (InTheWay(space, socket, 0) is { } text) return text;
        return await TakeOut(player, box, socket) ?? "Took out the core.";
    }

    /// <summary>Puts a core from the backpack into a socket. A core that is already there comes out first.</summary>
    public static async Task<string> Set(EntityId player, EntityId box, int socket, uint core)
    {
        if (!KilnFeatures.Ready) return "Off on this game version.";
        if (KeepingCores.RoomOf(core) == 0) return "Only Keeping Cores fit in a socket.";
        if (Storage.SpaceOf(box) is not { } space) return "Nothing moved.";
        if (space.IsBlocked(socket)) return "Something else lies in that socket. Withdraw it first.";
        if (space.Cores[socket] == core) return "That socket already holds such a core.";
        if (InBackpack(player, core).Count == 0) return "That core is no longer in your backpack.";

        bool swap = space.Cores[socket] != 0;
        if (swap)
        {
            // Between the two moves the box may hold more than it has room for. That is harmless: nothing leaves it.
            if (InTheWay(space, socket, core) is { } text) return text;
            if (await TakeOut(player, box, socket) is { } problem) return problem;
        }
        foreach (InventorySlot slot in InBackpack(player, core))
        {
            InventorySlot spot = Items.Read(box)!.Slots[BoxSpace.FirstSocket + socket];
            if (!spot.IsEmpty) break; // someone else was faster
            MoveResult result = await Items.MoveChecked(player, slot, box, 1, spot);
            if (result.Succeeded) return swap ? "Swapped the core." : "The core is set.";
            if (result.Status != ItemsStatus.Refused) break; // refused: on the action bar. Try the next one.
        }
        return swap ? "The old core is in your backpack, but the new one did not go in. Try again."
            : "The core did not go in. Take it off your action bar and try again.";
    }

    /// <summary>The first empty socket, or null.</summary>
    public static int? FirstFree(BoxSpace space)
    {
        for (int i = 0; i < BoxSpace.Sockets; i++)
            if (space.Cores[i] == 0 && !space.IsBlocked(i)) return i;
        return null;
    }

    private static string? InTheWay(BoxSpace space, int socket, uint replacement) =>
        space.StacksInTheWay(socket, replacement) is > 0 and var stacks
            ? $"This core is keeping your items. Take out {stacks} stack{(stacks == 1 ? "" : "s")} first." : null;

    /// <summary>Null when it worked, else what to tell the player.</summary>
    private static async Task<string?> TakeOut(EntityId player, EntityId box, int socket)
    {
        if (!KilnFeatures.Ready) return "Off on this game version.";
        InventorySlot slot = Items.Read(box)!.Slots[BoxSpace.FirstSocket + socket];
        MoveResult result = await Items.MoveChecked(box, slot, player, 1);
        return result.Succeeded ? null : result.Status == ItemsStatus.NoRoom ? "Backpack full. Nothing moved." : "The core did not come out. Try again.";
    }

    private static List<InventorySlot> InBackpack(EntityId player, uint core) =>
        !KilnFeatures.Ready ? [] : [.. (Items.Read(player)?.Slots ?? []).Where(s => !s.IsEmpty && s.Item.Value == core && s.Category == InventoryCategory.Generic)];
}

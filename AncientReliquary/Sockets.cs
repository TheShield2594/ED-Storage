using AncientReliquary.Rules;
using Kiln;

namespace AncientReliquary;

/// <summary>Puts Keeping Cores into a box's sockets and takes them out. Each step is one checked move of the game, so a core
/// is always either in the box or in the backpack. Server only, tick thread only.</summary>
public static class Sockets
{
    private const string Changed = "Someone else changed that socket. Look again.";

    /// <summary>Takes the core out of a socket, if the stacks in the box still fit without it.</summary>
    /// <param name="seen">The core the player saw there. If another lies there by now, nothing happens.</param>
    public static async Task<string> Take(EntityId player, EntityId box, int socket, uint seen)
    {
        if (Storage.SpaceOf(box) is not { } space || space.Cores[socket] == 0) return "There is no core in that socket.";
        if (space.Cores[socket] != seen) return Changed;
        if (InTheWay(space, socket, 0) is { } text) return text;
        return await TakeOut(player, box, socket) ?? "Took out the core.";
    }

    /// <summary>Puts a core from the backpack into a socket. A core that is already there comes out first.</summary>
    /// <param name="seen">The core the player saw there, 0 for an empty socket. If that changed, nothing happens.</param>
    public static async Task<string> Set(EntityId player, EntityId box, int socket, uint core, uint seen)
    {
        if (!KilnFeatures.Ready) return "Off on this game version.";
        if (KeepingCores.RoomOf(core) == 0) return "Only Keeping Cores fit in a socket.";
        if (Storage.SpaceOf(box) is not { } space) return "Nothing moved.";
        if (space.IsBlocked(socket)) return "Something else lies in that socket. Withdraw it first.";
        if (space.Cores[socket] != seen) return Changed;
        if (seen == core) return "That socket already holds such a core.";
        if (InBackpack(player, core).Count == 0) return "That core is no longer in your backpack.";

        bool swap = seen != 0;
        if (swap)
        {
            // Between the two moves the box may hold more than it has room for. That is harmless: nothing leaves it.
            if (InTheWay(space, socket, core) is { } text) return text;
            if (await TakeOut(player, box, socket) is { } problem) return problem;
        }
        if (await PutIn(player, box, socket, core)) return swap ? "Swapped the core." : "The core is set.";
        if (!swap) return "The core did not go in. Take it off your action bar and try again.";
        // The items in the box count on the old core's room, so it goes back.
        return await PutIn(player, box, socket, seen) ? "The new core did not go in, so the old one is back. Take the new one off your action bar and try again."
            : "The new core did not go in, and the old one is in your backpack. Set one of them again.";
    }

    /// <summary>Moves one such core from the backpack into an empty socket.</summary>
    private static async Task<bool> PutIn(EntityId player, EntityId box, int socket, uint core)
    {
        foreach (InventorySlot slot in InBackpack(player, core))
        {
            if (Items.Read(box)?.Slots[BoxSpace.FirstSocket + socket] is not { IsEmpty: true } spot) return false; // someone else was faster
            MoveResult result = await Items.MoveChecked(player, slot, box, 1, spot);
            if (result.Succeeded) return true;
            if (result.Status != ItemsStatus.Refused) return false; // refused: on the action bar. Try the next one.
        }
        return false;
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

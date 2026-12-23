using Kiln;

namespace AncientReliquary;

/// <summary>Chat commands. All but "open" and "addcore" are for admins and also work in the server console folder.</summary>
public sealed class ReliquaryCommands(ReliquaryGuard guard, Func<EntityId, bool> openNearest, Func<EntityId, Task<string>> addCore, Logger log)
{
    private bool _emptying;

    [Command("reliquary list", Description = "Lists every placed Ancient Reliquary", Permission = CommandPermission.Admin)]
    private string ListBoxes()
    {
        if (!KilnFeatures.Ready) throw new CommandException($"Off on this game version: {KilnFeatures.Missing}");
        if (guard.Boxes.Count == 0) return "No Ancient Reliquary is placed.";
        return string.Join("\n", guard.Boxes.Select((box, i) =>
            $"{i + 1}: at {World.Position(box)}, {(Storage.SpaceOf(box) is { } s ? $"{s.Used} of {s.Capacity} stacks, {s.Cores.Count(c => c != 0)} core(s)" : "not ready")}"));
    }

    /// <summary>A second way in, in case a game patch breaks opening the window from the box itself.</summary>
    [Command("reliquary open", Description = "Opens the nearest Ancient Reliquary")]
    private string Open(CommandContext c) =>
        c.Source.Player is { } player && openNearest(player) ? "Opening." : throw new CommandException("No Ancient Reliquary is close enough.");

    /// <summary>A second way in, like "open".</summary>
    [Command("reliquary addcore", Description = "Sets a Keeping Core from your backpack into the nearest Ancient Reliquary")]
    private async Task AddCore(CommandContext c)
    {
        if (c.Source.Player.IsNone) throw new CommandException("Only for players.");
        c.Reply(await addCore(c.Source.Player));
    }

    [Command("reliquary bigstacks", Description = "Lists stacks that would be cut if the mod were removed", Permission = CommandPermission.Admin)]
    private string BigStacks()
    {
        List<string> found = StackSizes.Oversized();
        return found.Count == 0 ? "No loaded container or online player holds a stack above the normal size." : string.Join("\n", found);
    }

    [Command("reliquary empty", Description = "Moves everything from a box into the normal chests of its base", Permission = CommandPermission.Admin)]
    private async Task Empty(CommandContext c, int number = 1)
    {
        if (number < 1 || number > guard.Boxes.Count) throw new CommandException($"There is no box {number}. See /reliquary list.");
        if (_emptying) throw new CommandException("Already emptying a box. Wait for it to finish.");
        _emptying = true;
        try
        {
            string result = await EmptyBox.Run(guard.Boxes[number - 1]);
            log.Info($"/reliquary empty {number}: {result}"); // the server console does not show late answers
            c.Reply(result);
        }
        finally { _emptying = false; }
    }
}

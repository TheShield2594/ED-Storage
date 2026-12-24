using AncientReliquary.Rules;
using Kiln;

namespace AncientReliquary;

/// <summary>Chat commands. All but "open" and "addcore" are for admins and also work in the server console folder.</summary>
public sealed class ReliquaryCommands(ReliquaryGuard guard, Func<EntityId, bool> openNearest, Func<EntityId, Task<string>> addCore, AncientFinds finds, Logger log)
{
    private readonly BoxNumbers<EntityId> _numbers = new();
    private bool _emptying;

    [Command("reliquary list", Description = "Lists every placed Ancient Reliquary", Permission = CommandPermission.Admin)]
    private string ListBoxes()
    {
        if (!KilnFeatures.Ready) throw new CommandException($"Off on this game version: {KilnFeatures.Missing}");
        if (guard.Boxes.Count == 0) return "No Ancient Reliquary is placed.";
        return string.Join("\n", _numbers.Of(guard.Boxes).Select(b =>
            $"{b.Number}: at {World.Position(b.Box)}, {(Storage.SpaceOf(b.Box) is { } s ? $"{s.Used} of {s.Capacity} stacks, {s.Cores.Count(c => c != 0)} core(s)" : "not ready")}"));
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

    /// <summary>For a server whose players find the pieces but not the recipes, and for testing.</summary>
    [Command("reliquary recipes", Description = "Opens the Keeping Core recipes for everyone in this world", Permission = CommandPermission.Admin)]
    private async Task Recipes(CommandContext c)
    {
        foreach (CoreKind kind in KeepingCores.Kinds) await finds.Open(kind);
        c.Reply("Done. The server log says if one failed.");
    }

    /// <summary>For testing, and to make good what a player lost.</summary>
    [Command("reliquary give", Description = "Gives yourself shards, silent cores or Keeping Cores", Permission = CommandPermission.Admin)]
    private async Task Give(CommandContext c, [Choice("shard", "silent", "kindled", "radiant")] string what, int count = 1)
    {
        if (c.Source.Player.IsNone) throw new CommandException("Only for players.");
        if (!KilnFeatures.Ready) throw new CommandException($"Off on this game version: {KilnFeatures.Missing}");
        if (count is < 1 or > 100) throw new CommandException("1 to 100.");
        ItemId item = KeepingCores.IdOf(what switch
        {
            "shard" => KeepingCores.Shard,
            "silent" => KeepingCores.SilentCore,
            "kindled" => KeepingCores.Kinds[0].Name,
            "radiant" => KeepingCores.Kinds[1].Name,
            _ => throw new CommandException("shard, silent, kindled or radiant."),
        });
        var given = await Items.Give(c.Source.Player, item, count);
        c.Reply(given.Done == count ? $"Gave {count}." : $"Gave {given.Done} of {count}. {given.Reason}");
    }

    [Command("reliquary bigstacks", Description = "Lists stacks that would be cut if the mod were removed", Permission = CommandPermission.Admin)]
    private string BigStacks()
    {
        if (!KilnFeatures.Ready) throw new CommandException($"Off on this game version, nothing was checked: {KilnFeatures.Missing}");
        List<string> found = StackSizes.Oversized();
        return found.Count == 0 ? "No loaded container or online player holds a stack above the normal size. Players who are offline were not checked." : string.Join("\n", found);
    }

    [Command("reliquary empty", Description = "Moves everything from a box into the normal chests of its base", Permission = CommandPermission.Admin)]
    private async Task Empty(CommandContext c, int number = 0)
    {
        if (_numbers.Find(number, guard.Boxes) is not { } box)
            throw new CommandException(number == 0 ? "Say which box: /reliquary empty 1. See /reliquary list." : $"There is no box {number}. See /reliquary list.");
        if (_emptying) throw new CommandException("Already emptying a box. Wait for it to finish.");
        _emptying = true;
        try
        {
            string result = await EmptyBox.Run(box);
            log.Info($"/reliquary empty, box at {World.Position(box)}: {result}"); // the server console does not show late answers
            c.Reply(result);
        }
        finally { _emptying = false; }
    }
}

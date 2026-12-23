using Kiln;

namespace AncientReliquary;

/// <summary>Admin commands, in chat or in the server console folder.</summary>
public sealed class ReliquaryCommands(ReliquaryGuard guard)
{
    private bool _emptying;

    [Command("reliquary list", Description = "Lists every placed Ancient Reliquary", Permission = CommandPermission.Admin)]
    private string ListBoxes()
    {
        if (!KilnFeatures.Ready) throw new CommandException($"Off on this game version: {KilnFeatures.Missing}");
        if (guard.Boxes.Count == 0) return "No Ancient Reliquary is placed.";
        return string.Join("\n", guard.Boxes.Select((box, i) =>
            $"{i + 1}: at {World.Position(box)}, {Items.Read(box)?.UsedSlots} of {Items.Read(box)?.AvailableSlots} slots used"));
    }

    [Command("reliquary empty", Description = "Moves everything from a box into the normal chests of its base", Permission = CommandPermission.Admin)]
    private async Task Empty(CommandContext c, int number = 1)
    {
        if (number < 1 || number > guard.Boxes.Count) throw new CommandException($"There is no box {number}. See /reliquary list.");
        if (_emptying) throw new CommandException("Already emptying a box. Wait for it to finish.");
        _emptying = true;
        try { c.Reply(await EmptyBox.Run(guard.Boxes[number - 1])); }
        finally { _emptying = false; }
    }
}

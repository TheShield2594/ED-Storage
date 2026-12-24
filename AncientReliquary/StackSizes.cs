using Kiln;

namespace AncientReliquary;

/// <summary>The server's settings file.</summary>
public sealed class ReliquaryConfig
{
    [Comment("How many times more materials fit in one stack, in every backpack and chest. 1 = the game's normal size. " +
             "WARNING: after raising this, never start the world without the mod or with a lower number: the game then cuts " +
             "every bigger stack while loading and DELETES the rest. First run /reliquary bigstacks and split what it lists.")]
    [Range(1, 10)]
    public int MaterialStackMultiplier { get; set; } = 1;
}

/// <summary>
/// Bigger stacks, off by default. The size belongs to the item, so it changes everywhere, not only in our box.
/// </summary>
public static class StackSizes
{
    /// <summary>Raises the stacks if the server's settings say so. Kiln runs this before the world's items are read, and tells
    /// the players' games.</summary>
    public static void Raise(int multiplier, Logger log)
    {
        if (multiplier <= 1) return;
        if (!Capabilities.Is("kiln.content"))
        {
            log.Error("EMERGENCY: bigger stacks are off on this game version. Stop the server now and restore a backup: big stacks were cut.");
            return;
        }
        Content.OnReady(_ =>
        {
            var report = Content.Apply($$"""
                { "items": { "*": { "@where": { "category": "Materials", "maxStackSize": ">1" },
                                    "maxStackSize": { "mul": {{multiplier}}, "max": 9999, "raiseOnly": true } } } }
                """, "bigger stacks");
            foreach (string error in report.Errors) log.Error($"Bigger stacks: {error}");
            log.Info($"Materials stack {multiplier} times higher. Do not start this world without the mod.");
        });
    }

    /// <summary>The game's own stack size of an item, without our change.</summary>
    public static int Normal(ItemId item)
    {
        long normal = Capabilities.Is("kiln.content") && Content.Ready ? Content.Items.Get(item)?.Original("maxStackSize").Integer ?? 0 : 0;
        return normal > 0 ? (int)normal : 1; // unknown: one by one is slow, but never too big
    }

    /// <summary>One line for every container and player that holds a stack above the normal size. Only what is loaded now:
    /// players who are offline are not counted.</summary>
    public static List<string> Oversized()
    {
        List<string> found = [];
        if (!KilnFeatures.Ready) return found;
        foreach (EntityId owner in Items.FindInventories(InventoryKinds.Containers | InventoryKinds.Players))
        {
            int? stacks = Items.Read(owner)?.Slots.Count(s => !s.IsEmpty && !s.IsGear && s.Count > Normal(s.Item));
            if (stacks == null) found.Add($"could not look into the inventory at {World.Position(owner)}, try again");
            else if (stacks > 0) found.Add($"{stacks} big stack(s) at {World.Position(owner)}");
        }
        return found;
    }
}

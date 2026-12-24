namespace AncientReliquary.Rules;

/// <summary>Which creatures carry the pieces for Keeping Cores, by the start of the game's own creature names.
/// The first line that fits counts. After a game patch, check the names with the server test "Drops".</summary>
public static class CreatureDrops
{
    /// <param name="Shards">How many Gatherer's Shards, when any.</param>
    private sealed record Source(string NameStart, int Shards, double ShardChance, double CoreChance);

    private static readonly Source[] Sources =
    [
        // The Hollow Halls: the big one at the end always pays, its elite guards sometimes.
        new("Enemy_Skeleton_Heavy_Cyclops_Dungeon", 3, 1, 0),
        new("Enemy_Skeleton_Heavy_Hero_Dungeon", 3, 1, 0),
        new("Enemy_Skeleton_Elite_Necromancer_Dungeon", 1, 0.5, 0),
        new("Enemy_Skeleton_Elite_Melee01_Dungeon", 1, 0.25, 0),
        // The Ancients' own machines. Only they carry Silent Cores.
        new("Enemy_AncientConstruct_Heavy", 3, 1, 1),
        new("Enemy_AncientConstruct_Modular", 1, 0.5, 0.1),
    ];

    /// <summary>What this creature leaves behind.</summary>
    /// <param name="random">Gives a number from 0 up to 1.</param>
    public static (int Shards, int SilentCores) Roll(string creature, Func<double> random)
    {
        Source? source = Sources.FirstOrDefault(s => creature.StartsWith(s.NameStart, StringComparison.Ordinal));
        if (source == null) return (0, 0);
        return (random() < source.ShardChance ? source.Shards : 0, random() < source.CoreChance ? 1 : 0);
    }

    /// <summary>For the server test: the names above, to compare with the game's.</summary>
    public static IEnumerable<string> NameStarts => Sources.Select(s => s.NameStart);
}

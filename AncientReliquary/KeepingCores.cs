using Kiln;

namespace AncientReliquary;

/// <summary>One kind of Keeping Core.</summary>
/// <param name="Name">NEVER change it: saved items point to it.</param>
/// <param name="Room">How many stacks it makes room for in a box.</param>
/// <param name="Needs">The recipe, at the workbench.</param>
/// <param name="FoundBy">The piece that opens the recipe when somebody first carries it.</param>
/// <param name="Knowledge">What the world then knows. NEVER change it. It must also be in quests/recipes.json.</param>
public sealed record CoreKind(string Name, string Title, string Description, int Room, Rarity Rarity, VisualBlock Look, Dictionary<ItemRef, int> Needs, string FoundBy, string Knowledge)
{
    public string KnowledgeName => "ancient-reliquary:" + Knowledge;
}

/// <summary>The cores that make room in a box ("drives" in the docs). Never use one as an ingredient: stations craft from the
/// box, so they would take it out of its socket.</summary>
public static class KeepingCores
{
    /// <summary>What Ancient creatures leave behind, see <see cref="Rules.CreatureDrops"/>. NEVER change these names.</summary>
    public const string Shard = "gatherers-shard", SilentCore = "silent-core";

    public static readonly IReadOnlyList<CoreKind> Kinds =
    [
        new("keeping-core-1", "Kindled Keeping Core",
            "Taken from a gatherer and woken by the Flame. It remembers where things belong.\nSet in an Ancient Reliquary, it keeps 12 stacks.",
            12, Rarity.Uncommon, Looks.Item(Looks.Core1, "core1"), new() { [Shard] = 3, ["Material_T1_Metal_Scraps"] = 5, ["Build_TerrainMaterial_T1_Stone"] = 10 },
            Shard, "kindled_core_known"),
        new("keeping-core-2", "Radiant Keeping Core",
            "Two rings hold a brighter light. It forgets nothing it was given.\nSet in an Ancient Reliquary, it keeps 23 stacks.",
            23, Rarity.Epic, Looks.Item(Looks.Core2, "core2"), new() { [SilentCore] = 1, [Shard] = 3, ["Material_T1_Metal_Sheets"] = 5 },
            SilentCore, "radiant_core_known"),
    ];

    private static readonly Dictionary<uint, int> Rooms = [];

    public static void Define()
    {
        Blocks.Define(Shard, new ItemBlock
        {
            Name = "Gatherer's Shard",
            Description = "A splinter of an Ancient core. It still reaches for its place.",
            Kind = ItemKind.Material,
            Stack = 100,
            Rarity = Rarity.Uncommon,
            Visual = Looks.Item(Looks.Shard, "shard"),
        });
        Blocks.Define(SilentCore, new ItemBlock
        {
            Name = "Silent Core",
            Description = "Whole, but asleep. The gatherer that carried it kept its load to the end.",
            Kind = ItemKind.Material,
            Stack = 20,
            Rarity = Rarity.Rare,
            Visual = Looks.Item(Looks.SilentCore, "silent"),
        });
        foreach (CoreKind kind in Kinds)
        {
            Blocks.Define(kind.Name, new ItemBlock
            {
                Name = kind.Title,
                Description = kind.Description,
                Kind = ItemKind.Material,
                Stack = 1, // one per socket
                Rarity = kind.Rarity,
                Visual = kind.Look,
                Recipe = new RecipeBlock { Station = StationKind.Workbench.Workshop, Needs = kind.Needs, Unlock = "knowledge:" + kind.Knowledge },
            });
        }
    }

    /// <summary>The item id of a core.</summary>
    public static ItemId IdOf(CoreKind kind) => IdOf(kind.Name);

    /// <summary>The item id of one of our items.</summary>
    public static ItemId IdOf(string name) => Items.Lookup("ancient-reliquary." + name)?.Id ?? ItemId.None;

    /// <summary>How many stacks this item makes room for; 0 when it is not a core.</summary>
    public static int RoomOf(uint item)
    {
        lock (Rooms) // the window asks from Kiln's drawing thread
        {
            if (Rooms.Count < Kinds.Count) // the item list is ready a little after the start
            {
                foreach (CoreKind kind in Kinds)
                    if (IdOf(kind) is { IsNone: false } id) Rooms[id.Value] = kind.Room;
            }
            return Rooms.GetValueOrDefault(item);
        }
    }
}

using Kiln;

namespace AncientReliquary;

/// <summary>One kind of Keeping Core.</summary>
/// <param name="Name">NEVER change it: saved items point to it.</param>
/// <param name="Room">How many stacks it makes room for in a box.</param>
/// <param name="Needs">The recipe, at the workbench. Cheap on purpose, for testing. The real ones come in milestone 5.</param>
public sealed record CoreKind(string Name, string Title, string Description, int Room, Rarity Rarity, string PlaceholderLook, Dictionary<ItemRef, int> Needs);

/// <summary>The cores that make room in a box ("drives" in the docs). Never use one as an ingredient: stations craft from the
/// box, so they would take it out of its socket.</summary>
public static class KeepingCores
{
    public static readonly IReadOnlyList<CoreKind> Kinds =
    [
        new("keeping-core-1", "Kindled Keeping Core",
            "Taken from a gatherer and woken by the Flame. It remembers where things belong.\nSet in an Ancient Reliquary, it keeps 12 stacks.",
            12, Rarity.Uncommon, "Material_T1_Fog_Core01_ShroudCore", new() { ["Material_T1_Wood_Logs"] = 10, ["Build_TerrainMaterial_T1_Stone"] = 10 }),
        new("keeping-core-2", "Radiant Keeping Core",
            "Two rings hold a brighter light. It forgets nothing it was given.\nSet in an Ancient Reliquary, it keeps 23 stacks.",
            23, Rarity.Epic, "Material_T7_Archaic_Core", new() { ["Material_T1_Wood_Logs"] = 20, ["Build_TerrainMaterial_T1_Stone"] = 20 }),
    ];

    private static readonly Dictionary<uint, int> Rooms = [];

    public static void Define()
    {
        foreach (CoreKind kind in Kinds)
        {
            Blocks.Define(kind.Name, new ItemBlock
            {
                Name = kind.Title,
                Description = kind.Description,
                Kind = ItemKind.Material,
                Stack = 1, // one per socket
                Rarity = kind.Rarity,
                Visual = new VisualBlock { Like = kind.PlaceholderLook },
                Recipe = new RecipeBlock { Station = StationKind.Workbench.Workshop, Needs = kind.Needs },
            });
        }
    }

    /// <summary>The item id of a core.</summary>
    public static ItemId IdOf(CoreKind kind) => Items.Lookup("ancient-reliquary." + kind.Name)?.Id ?? ItemId.None;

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

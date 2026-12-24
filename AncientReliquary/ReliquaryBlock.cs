using AncientReliquary.Rules;
using Kiln;

namespace AncientReliquary;

/// <summary>The box players craft and place. Kiln registers the item, its recipe and the placed object from this.</summary>
public static class ReliquaryBlock
{
    /// <summary>NEVER change these two names: every placed box in a saved world points to them.</summary>
    public const string Name = "reliquary";
    public const string Template = "ancient-reliquary." + Name + ".prop";

    public static void Define() => Blocks.Define(Name, new ContainerBlock
    {
        Name = "Ancient Reliquary",
        Description = "A relic chest of the Ancients. It keeps only as much as its cores can remember.",
        WindowTitle = "Ancient Reliquary",
        Slots = BoxRules.MaxSlots,
        CraftingStock = true, // stations craft from it, like from a magic chest
        AreaDeposit = false,

        // Everything but the look is the game's Enormous Magic Chest: size, collision, sounds, and the front that swings open.
        Visual = new VisualBlock { Like = "Prop_Storage_72_T6_Magic", Model = Looks.Box, Icon = "icons/box.png" },
        // The see-through picture while placing it. Kiln sets only the still one, and the chest's own would show through.
        Tweak =
        {
            { new Field<Guid>("items", "equipment.cursorSkinnedModel"), Guid.Parse(Looks.Box) },
            { new Field<Guid>("items", "equipment.cursorModel"), Guid.Empty },
        },

        // Known from the start and without a shard: the cores are what must be earned.
        Recipe = new RecipeBlock
        {
            Station = StationKind.Workbench.Workshop,
            Needs = { ["Build_TerrainMaterial_T1_Stone"] = 20, ["Material_T1_Wood_Logs"] = 10, ["Material_T1_Metal_Scraps"] = 10 },
        },
    });
}

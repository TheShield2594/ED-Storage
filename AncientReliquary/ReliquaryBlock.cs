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

        // Placeholder look until milestone 6: the game's Enormous Magic Chest.
        Visual = new VisualBlock { Like = "Prop_Storage_72_T6_Magic" },

        // Cheap on purpose, for testing. The real recipe comes in milestone 5.
        Recipe = new RecipeBlock
        {
            Station = StationKind.Workbench.Workshop,
            Needs = { ["Material_T1_Wood_Logs"] = 5 },
        },
    });
}

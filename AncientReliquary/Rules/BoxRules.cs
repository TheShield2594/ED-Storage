namespace AncientReliquary.Rules;

/// <summary>Plain rules about a box. No Kiln calls here, so they can be tested without the game.</summary>
public static class BoxRules
{
    /// <summary>The most slots Kiln allows in one container. How many may be used is up to <see cref="BoxSpace"/>.</summary>
    public const int MaxSlots = 120;

    /// <summary>A box's permanent id. Entity ids change at every restart, but a placed box never moves, so its spot
    /// (to 1/16 m) identifies it.</summary>
    public static string IdAt(double x, double y, double z) => $"{Sixteenths(x)}:{Sixteenths(y)}:{Sixteenths(z)}";

    /// <summary>May the "empty" command put items in this container? Only the game's own storage chests.</summary>
    public static bool IsGameChest(string templateName) =>
        (templateName.StartsWith("Prop_Storage_") || templateName.StartsWith("Prop_Decoration_T"))
        && templateName.Contains("_Storage_") && !templateName.Contains("Loot");

    private static long Sixteenths(double metres) => (long)Math.Round(metres * 16);
}

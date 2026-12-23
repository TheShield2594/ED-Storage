using Kiln;

namespace AncientReliquary;

/// <summary>The Kiln features this mod needs on the server. A game patch can switch one off until Kiln is updated.</summary>
public static class KilnFeatures
{
    /// <summary>All of them work. Check this before touching boxes or items.</summary>
    public static bool Ready =>
        Capabilities.Is("kiln.items") && Capabilities.Is("items.move") && Capabilities.Is("items.inventory_kinds")
        && Capabilities.Is("kiln.spawn") && Capabilities.Is("spawn.entities")
        && Capabilities.Is("gameplay.objects") && Capabilities.Is("stations.read");

    /// <summary>The ones that are off, for the log.</summary>
    public static string Missing => string.Join(", ", new[]
    {
        "kiln.items", "items.move", "items.inventory_kinds", "kiln.spawn", "spawn.entities", "gameplay.objects", "stations.read",
    }.Where(name => !Capabilities.Is(name)));

    /// <summary>Tells a player something in chat, if chat works.</summary>
    public static void Tell(EntityId player, string text)
    {
        if (Capabilities.Is("kiln.chat")) Chat.Tell(player, text);
    }
}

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

    /// <summary>We can also guard the Flame Altar around a box and know who may open chests. Without that nothing more goes into
    /// a box, but everything can still be taken out.</summary>
    public static bool MayStore =>
        Ready && Capabilities.Is("kiln.build") && Capabilities.Is("gameplay.altar_actions") && Capabilities.Is("kiln.players");

    public const string StoringIsOff = "Storing is off: this game version cannot protect the reliquary fully. You can still take things out.";

    /// <summary>The ones that are off, for the log.</summary>
    public static string Missing => string.Join(", ", new[]
    {
        "kiln.items", "items.move", "items.inventory_kinds", "kiln.spawn", "spawn.entities", "gameplay.objects", "stations.read",
        "kiln.build", "gameplay.altar_actions", "kiln.players",
    }.Where(name => !Capabilities.Is(name)));

    /// <summary>Tells a player something in chat, if chat works.</summary>
    public static void Tell(EntityId player, string text)
    {
        if (Capabilities.Is("kiln.chat")) Chat.Tell(player, text);
    }
}

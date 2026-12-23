using Kiln;

namespace AncientReliquary;

/// <summary>Entry point. Kiln creates it once on a dedicated server, and once in each player's game.</summary>
public sealed class ReliquaryMod : Mod
{
    private ReliquaryServer? _server;

    /// <summary>
    /// Keep this tiny. If OnLoad throws, the box does not exist, and placed boxes AND THEIR ITEMS drop out of the world.
    /// So it only defines the box. Everything that a game patch could break starts in <see cref="ReliquaryServer"/>.
    /// </summary>
    public override void OnLoad()
    {
        if (Capabilities.Is("kiln.gamedata")) ReliquaryBlock.Define();
        else Log.Error("EMERGENCY: the Ancient Reliquary could not be defined on this game version. Stop the server now and restore a backup: placed boxes and their items are missing.");

        string side = Client.IsDedicatedServer ? "dedicated server" : "game client";
        Log.Info($"Ancient Reliquary {Context.Info.Version} loaded on the {side}.");
    }

    /// <summary>A world starts: on a dedicated server, or in the game of a player who hosts.</summary>
    [Subscribe]
    private void OnServerStarted(ServerStartedEvent e)
    {
        Log.Info("Ancient Reliquary: the world is running.");
        _server = new ReliquaryServer(Context);
    }

    [Subscribe]
    private void OnServerStopping(ServerStoppingEvent e)
    {
        _server?.Dispose();
        _server = null;
    }
}

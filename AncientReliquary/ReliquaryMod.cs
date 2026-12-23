using Kiln;

namespace AncientReliquary;

/// <summary>Entry point. Kiln creates it once on a dedicated server, and once in each player's game.</summary>
public sealed class ReliquaryMod : Mod
{
    public override void OnLoad()
    {
        string side = Client.IsDedicatedServer ? "dedicated server" : "game client";
        Log.Info($"Ancient Reliquary {Context.Info.Version} loaded on the {side}.");
    }

    [Subscribe]
    private void OnServerStarted(ServerStartedEvent e) => Log.Info("Ancient Reliquary: the world is running.");
}

using AncientReliquary.Client;
using AncientReliquary.Net;
using Kiln;

namespace AncientReliquary;

/// <summary>Entry point. Kiln creates it once on a dedicated server, and once in each player's game.</summary>
public sealed class ReliquaryMod : Mod
{
    private ReliquaryServer? _server;
    private ReliquaryClient? _client;
    private NetChannel? _channel;

    /// <summary>
    /// Keep this tiny. If OnLoad throws, the box does not exist, and placed boxes AND THEIR ITEMS drop out of the world.
    /// So it only defines the box and its cores. Everything else may fail alone: the screen here, the rest in <see cref="ReliquaryServer"/>.
    /// </summary>
    public override void OnLoad()
    {
        if (Capabilities.Is("kiln.gamedata")) ReliquaryBlock.Define();
        else Log.Error("EMERGENCY: the Ancient Reliquary could not be defined on this game version. Stop the server now and restore a backup: placed boxes and their items are missing.");

        try { KeepingCores.Define(); }
        catch (Exception error) { Log.Error(error, "EMERGENCY: the Keeping Cores could not be defined. Stop the server now and restore a backup: cores in boxes and backpacks may be lost."); }

        string side = Kiln.Client.IsDedicatedServer ? "dedicated server" : "game client";
        Log.Info($"Ancient Reliquary {Context.Info.Version} loaded on the {side}.");

        try { StackSizes.Raise(Config.Register<ReliquaryConfig>().Value.MaterialStackMultiplier, Log); }
        catch (Exception error) { Log.Error(error, "Bigger stacks are off. If they were on before, stop the server now and restore a backup."); }

        try { StartScreen(); }
        catch (Exception error) { Log.Error(error, "The reliquary's own screen is off. The box still opens as a normal chest."); }
    }

    /// <summary>The connection between players and server, and in a player's game the window.</summary>
    private void StartScreen()
    {
        _channel = ReliquaryChannel.Open(
            onLook: (m, from) => _server?.OnLook(m, from), onMove: (m, from) => _server?.OnMove(m, from),
            onView: view => _client?.OnView(view), onAnswer: answer => _client?.OnAnswer(answer));
        if (Ui.Available) _client = new ReliquaryClient(_channel, Log, Context.Files.Exists("icons/socket.png") ? Context.Files.ReadAllBytes("icons/socket.png") : null);
    }

    /// <summary>A world starts: on a dedicated server, or in the game of a player who hosts.</summary>
    [Subscribe]
    private void OnServerStarted(ServerStartedEvent e)
    {
        Log.Info("Ancient Reliquary: the world is running.");
        _server = new ReliquaryServer(Context, () => _channel);
    }

    [Subscribe]
    private void OnServerStopping(ServerStoppingEvent e)
    {
        _server?.Dispose();
        _server = null;
    }
}

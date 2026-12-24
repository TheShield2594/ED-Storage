using AncientReliquary.Net;
using AncientReliquary.Rules;
using Kiln;

namespace AncientReliquary.Client;

/// <summary>
/// The player's side: opens our window over the game's chest screen when the chest is one of our boxes, and passes wishes to
/// the server. It never moves an item itself.
/// </summary>
public sealed class ReliquaryClient
{
    private readonly NetChannel _channel;
    private readonly ReliquaryWindow _window;
    private uint _number;
    private uint _ourBox; // the box the server last confirmed

    /// <param name="socketPng">The picture of an empty socket, or null.</param>
    public ReliquaryClient(NetChannel channel, Logger log, byte[]? socketPng)
    {
        _channel = channel;
        _window = new ReliquaryWindow(
            refresh: box => _channel.SendToServer(new LookRequest(box, Open: false)),
            move: (box, kind, entry, count, socket, seen) =>
                _channel.SendToServer(new MoveRequest(++_number, box, kind, entry?.Item ?? 0, entry?.Gear ?? 0, count, socket, seen)) ? _number : 0,
            roomOf: KeepingCores.RoomOf,
            socketPng);

        try
        {
            Ui.Inventory.ScreenChanged += (_, now) => AskAbout(now);

            // Only beside our own box: a way back to the window after closing it.
            Ui.Inventory.AddPanel("Ancient Reliquary", (ui, screen) =>
            {
                if (ui.Button("Open")) AskAbout(screen);
            }, new InventoryPanelOptions
            {
                Screens = InventoryScreens.Chest,
                When = screen => screen.Container.Value != 0 && screen.Container.Value == _ourBox && !_window.IsOpen,
            });
        }
        catch (KilnUnavailableException error)
        {
            log.Error($"Off on this game version: opening the window from the box itself. Use /reliquary open. {error.Message}");
        }
    }

    public void OnView(BoxView view)
    {
        if (view.Usable) _ourBox = view.Box;
        _window.Show(view);
    }

    public void OnAnswer(MoveAnswer answer) => _window.Answer(answer);

    /// <summary>Only the server knows which chests are ours. For any other chest its answer changes nothing.</summary>
    private void AskAbout(InventoryScreen? screen)
    {
        if (screen is { Kind: InventoryScreenKind.Chest, Container.Value: not 0 } chest)
            _channel.SendToServer(new LookRequest(chest.Container.Value, Open: true));
    }
}

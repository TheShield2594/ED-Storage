using AncientReliquary.Net;
using AncientReliquary.Rules;
using Kiln;

namespace AncientReliquary.Client;

/// <summary>
/// The box's window: backpack on the left, the combined contents and the sockets on the right, amount and
/// buttons below. Everything that uses
/// Kiln's experimental window kit is in this file. Kiln draws it on its own thread, so new data arrives as whole objects.
/// </summary>
public sealed class ReliquaryWindow
{
    private const int Columns = 8;
    private const float Gap = 6, SocketRow = 108, SocketSize = 72;
    private const long RefreshMs = 1000, GiveUpMs = 15000;

    private readonly Action<uint> _refresh;
    private readonly Func<uint, Wish, Entry?, long, int, uint, uint> _move;
    private readonly Func<uint, int> _roomOf;
    private readonly byte[]? _socketPng;
    private UiImage? _socket;
    private readonly UiKit _kit = new();
    private readonly UiScreen _screen;

    private volatile BoxView _view = BoxView.None(0);
    private BoxView _drawn = BoxView.None(0); // the view on the screen: a click means this box, even if a newer view just came in
    private volatile string _message = "";
    private volatile uint _asked, _answered; // request numbers. The answer can come before we note the question.
    private long _askedAt, _movedAt;

    private string _search = "";
    private bool _fromBox = true;
    private Entry? _chosen;
    private long _amount = 1;

    /// <param name="move">Box, wish, entry, amount, socket, the core seen in it. Gives the request's number, or 0 if it was not sent.</param>
    /// <param name="roomOf">How many stacks an item makes room for as a core; 0 for anything else.</param>
    /// <param name="socketPng">The picture of an empty socket. Without it the sockets are plain slots.</param>
    public ReliquaryWindow(Action<uint> refresh, Func<uint, Wish, Entry?, long, int, uint, uint> move, Func<uint, int> roomOf, byte[]? socketPng = null)
    {
        _socketPng = socketPng;
        _roomOf = roomOf;
        _refresh = refresh;
        _move = move;
        _screen = Ui.Screen("Ancient Reliquary", Draw, new UiScreenOptions { Width = 1560, Height = 900, ClassicLook = false });
    }

    public bool IsOpen => _screen.IsOpen;

    private bool Waiting => _asked > _answered;

    /// <summary>The server's latest view of the box.</summary>
    public void Show(BoxView view)
    {
        if (view.Open && view.Usable)
        {
            if (view.Box != _view.Box) (_chosen, _search) = (null, "");
            (_message, _view) = ("", view);
            _screen.Open();
        }
        else if (_screen.IsOpen && view.Box == _view.Box)
        {
            _view = view;
            if (!view.Usable) _screen.Close(); // too far away, or the box is gone
        }
    }

    public void Answer(MoveAnswer answer)
    {
        if (answer.Number < Math.Max(_asked, _answered)) return; // a late answer to an older request
        _message = answer.Text;
        _answered = answer.Number;
    }

    // ---------------------------------------------------------------- drawing

    private void Draw(UiDraw ui)
    {
        BoxView view = _drawn = _view;
        long now = Environment.TickCount64;
        if (now - _askedAt > RefreshMs) { _askedAt = now; _refresh(view.Box); } // others may use the box too
        if (Waiting && now - _movedAt > GiveUpMs) (_answered, _message) = (_asked, "The server did not answer.");

        // Keep the choice while the numbers change under it.
        var side = _fromBox ? view.Stored : view.Backpack;
        _chosen = side.FirstOrDefault(e => _chosen is { } c && e.Item == c.Item && e.Gear == c.Gear);

        UiKit k = _kit.Begin(ui);
        UiRect all = k.ContentArea;
        float footHeight = k.U(150), gap = k.U(16);
        float leftWidth = (all.Width - gap) * 0.5f, height = all.Height - footHeight - gap;

        Panel(ui, k, new UiRect(all.X, all.Y, leftWidth, height), "Backpack", "", view.Backpack, fromBox: false);
        Panel(ui, k, new UiRect(all.X + leftWidth + gap, all.Y, all.Width - leftWidth - gap, height),
            "Stored", $"{view.Used} of {view.Capacity} stacks", view.Stored, fromBox: true);
        Foot(ui, k, new UiRect(all.X, all.Y + height + gap, all.Width, footHeight), view);
    }

    private void Panel(UiDraw ui, UiKit k, UiRect area, string title, string counter, IReadOnlyList<Entry> entries, bool fromBox)
    {
        string id = fromBox ? "box" : "bag";
        k.At(area.X, area.Y);
        if (!ui.BeginGamePanel("##" + id, UiPanelStyle.Book, area.Width / k.Scale, area.Height / k.Scale)) return;
        try
        {
            k.BookHead(area, title, counter);
            var (search, list, foot) = k.BookLayout(area);
            float sockets = fromBox ? k.U(SocketRow) : 0;
            list = list with { Height = foot.Y + foot.Height - list.Y - sockets };
            if (fromBox)
            {
                SocketsRow(ui, k, new UiRect(foot.X, list.Y + list.Height, foot.Width, sockets));
                ui.PlaceNextWidget(search.X, search.Y, search.X + search.Width, search.Y + search.Height);
                ui.SearchField("##search", ref _search, "Search the reliquary");
                entries = Stock.Search(entries, _search, NameOf);
            }
            else
            {
                if (k.ButtonAt(search.X, search.Y, "Deposit matching", UiButtonKind.Secondary,
                        new UiWidgetOptions { Compact = true, Disabled = Waiting }))
                    Ask(Wish.DepositMatching, null, 0);
            }

            k.At(list.X, list.Y);
            if (ui.BeginChild("##grid" + id, list.Width, list.Height, UiChildFlags.NavFlattened, UiWindowFlags.NoBackground))
            {
                if (entries.Count == 0)
                {
                    string empty = !fromBox ? "Your backpack is empty." : _search.Length > 0 ? "Nothing matches."
                        : _drawn.Capacity == 0 ? "Without a Keeping Core it holds nothing. Set one below." : "The reliquary is empty.";
                    k.EmptyState(list, empty);
                }
                else Grid(ui, k, list, id, entries, fromBox);
            }
            ui.EndChild();
        }
        finally { ui.EndGamePanel(); }
    }

    /// <summary>The five sockets. Choosing a filled one takes the core out; an empty one takes the core chosen in the backpack,
    /// or else the best one there.</summary>
    private void SocketsRow(UiDraw ui, UiKit k, UiRect row)
    {
        k.Rule(row.X, row.X + row.Width, row.Y + k.U(8));
        BoxView view = _drawn;
        float side = k.U(SocketSize), y = row.Y + k.U(22);
        float labelX = row.X + view.Cores.Count * (side + k.U(12)) + k.U(4);
        k.Text(labelX, y + side / 2 - k.U(12), k.Fit("Keeping Cores", GameTextStyle.UiSecondary, 21, row.X + row.Width - labelX), GameTextStyle.UiSecondary, 21, UiToken.Sub);
        Entry? held = !_fromBox && _chosen is { } c && _roomOf(c.Item) > 0 ? c : null;
        for (int i = 0; i < view.Cores.Count; i++)
        {
            uint core = view.Cores[i];
            float x = row.X + i * (side + k.U(12));
            var (clicked, item) = k.Hit("##socket" + i, x, y, x + side, y + side, disabled: Waiting);
            Socket(ui, k, x, y, side, core, item);
            bool swap = core != 0 && held != null && held.Item != core;
            if (item.Hovered || (item.Focused && k.NavVisible))
            {
                string tip = core == 0 ? "Empty socket. Choose it to set a Keeping Core."
                    : $"{NameOf(core)}: room for {_roomOf(core)} stacks. Choose it to {(swap ? "swap it" : "take it out")}.";
                k.Tip(x, y + side, tip, row.X + row.Width);
            }
            if (!clicked) continue;
            Entry? best = held ?? view.Backpack.Where(e => _roomOf(e.Item) > 0).MaxBy(e => _roomOf(e.Item));
            if (core != 0) Ask(swap ? Wish.SetCore : Wish.TakeCore, swap ? held : null, 1, i, core);
            else if (best != null) Ask(Wish.SetCore, best, 1, i);
            else _message = "There is no Keeping Core in your backpack. Craft one at a Workbench.";
        }
    }

    /// <summary>One round socket, as on the front of the box, with its core in it.</summary>
    private void Socket(UiDraw ui, UiKit k, float x, float y, float side, uint core, in UiItem item)
    {
        UiImage? picture = core == 0 ? null : Ui.ItemImage(new ItemId(core));
        string? room = core == 0 ? null : _roomOf(core).ToString();
        _socket ??= _socketPng == null ? null : Ui.LoadImage(_socketPng);
        if (_socket == null)
        {
            k.ItemSlot(x, y, x + side, y + side, picture, false, item, corner: room);
            return;
        }
        k.At(x, y);
        ui.Image(_socket, side, side);
        if (picture != null)
        {
            float inset = side * 0.17f, size = side - 2 * inset;
            k.At(x + inset, y + inset);
            ui.ImageTrimmed(picture, size, size);
        }
        if (item.Hovered || (item.Focused && k.NavVisible))
            ui.DrawRect(UiLayer.Window, x, y, x + side, y + side, k.TokenColor(UiToken.Gold), side / 2, thickness: 2);
        if (room == null) return;
        float w = k.U(28), h = k.U(22), px = x + side - w * 0.8f, py = y + side - h;
        ui.DrawRect(UiLayer.Window, px, py, px + w, py + h, k.TokenColor(UiToken.PanelDark), k.U(4));
        k.Text(px + k.U(4), py + k.U(1), room, GameTextStyle.UiSecondary, 18);
    }

    /// <summary>The colours the game tints the slots of gear with. Kiln has no name for them; they match its own pages.</summary>
    private static Color? Tint(Entry entry) => !entry.IsGear ? null : (ItemRarity)entry.Rarity switch
    {
        ItemRarity.Common => new Color(0xa1, 0xae, 0x96),
        ItemRarity.Uncommon => new Color(0x3c, 0x9b, 0x5a),
        ItemRarity.Rare => new Color(0x78, 0xa1, 0xdb),
        ItemRarity.Epic => new Color(0x9c, 0x84, 0xd9),
        ItemRarity.Legendary => new Color(0xf6, 0xa0, 0x2c),
        _ => null,
    };

    private void Grid(UiDraw ui, UiKit k, UiRect list, string id, IReadOnlyList<Entry> entries, bool fromBox)
    {
        float room = list.Width - k.U(18); // the scrollbar
        float side = (room - (Columns - 1) * k.U(Gap)) / Columns, step = side + k.U(Gap), top = ui.Cursor.WindowY - ui.Cursor.ScrollY;
        for (int i = 0; i < entries.Count; i++)
        {
            Entry entry = entries[i];
            float x = list.X + i % Columns * step, y = top + k.U(4) + i / Columns * step;
            var (clicked, item) = k.Hit($"##{id}{entry.Item}.{entry.Gear}", x, y, x + side, y + side);
            bool chosen = _fromBox == fromBox && _chosen is { } c && c.Item == entry.Item && c.Gear == entry.Gear;
            string? corner = entry.IsGear ? $"Lv {entry.Level}" : UiKit.CountText(entry.Count);
            k.ItemSlot(x, y, x + side, y + side, Ui.ItemImage(new ItemId(entry.Item)), chosen, item, Tint(entry), corner);
            if (item.Hovered || (item.Focused && k.NavVisible)) k.Tip(x, y + side, NameOf(entry), list.X + list.Width);
            if (!clicked) continue;
            if (chosen) Move(_amount); // a second click moves what the stepper says
            else (_fromBox, _chosen, _amount) = (fromBox, entry, Math.Clamp(entry.Count, 1, Math.Max(1, entry.StackSize)));
        }
    }

    private void Foot(UiDraw ui, UiKit k, UiRect foot, BoxView view)
    {
        float right = foot.X + foot.Width, line = foot.Y + k.U(14);
        if (_chosen is not { } entry)
        {
            k.Text(foot.X, line, "Choose an item. Choose it again to move a stack.", GameTextStyle.UiBody, 24, UiToken.Sub);
        }
        else
        {
            string where = _fromBox ? "in the reliquary" : "in your backpack";
            string detail = entry.IsGear ? $"Level {entry.Level} · {(ItemRarity)entry.Rarity}" : $"{entry.Count:N0} {where}";
            k.Text(foot.X, line, k.Fit(NameOf(entry), GameTextStyle.UiListName, 28, foot.Width * 0.42f), GameTextStyle.UiListName, 28);
            k.Text(foot.X, line + k.U(36), detail, GameTextStyle.UiSecondary, 21, UiToken.Sub);

            string verb = _fromBox ? "Withdraw" : "Deposit";
            var button = new UiWidgetOptions { Disabled = Waiting };
            float allWidth = k.ButtonSize(verb + " all").Width, oneWidth = k.ButtonSize(verb).Width;
            _amount = Math.Clamp(_amount, 1, entry.Count);
            if (k.ButtonAt(right - allWidth, line, verb + " all", UiButtonKind.Secondary, button)) Move(entry.Count);
            if (k.ButtonAt(right - allWidth - oneWidth - k.U(12), line, verb, UiButtonKind.Primary, button)) Move(_amount);
            if (!entry.IsGear)
            {
                float stepper = k.StepperWidth(entry.Count.ToString("N0"));
                k.Stepper("##amount", right - allWidth - oneWidth - k.U(28) - stepper, line, ref _amount, 1, entry.Count,
                    new UiStepperOptions { PlateWidth = 90 });
            }
        }
        string message = Waiting ? "Moving..." : _message;
        k.Text(foot.X, foot.Y + foot.Height - k.U(40), k.Fit(message, GameTextStyle.UiBody, 24, foot.Width), GameTextStyle.UiBody, 24);
    }

    private void Move(long amount)
    {
        if (_chosen is { } entry) Ask(_fromBox ? Wish.Withdraw : Wish.Deposit, entry, amount);
    }

    private void Ask(Wish kind, Entry? entry, long amount, int socket = 0, uint seen = 0)
    {
        if (Waiting) return;
        _movedAt = Environment.TickCount64;
        _message = "";
        uint number = _move(_drawn.Box, kind, entry, amount, socket, seen);
        if (number == 0) _message = "Not connected to the server.";
        else _asked = number;
    }

    private static string NameOf(Entry entry) => NameOf(entry.Item);

    private static string NameOf(uint item) => Items.DisplayName(Items.ShownAs(new ItemId(item))) ?? "Unknown item";
}

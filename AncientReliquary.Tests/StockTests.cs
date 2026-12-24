using AncientReliquary.Net;
using AncientReliquary.Rules;
using Kiln;
using Xunit;

namespace AncientReliquary.Tests;

public sealed class StockTests
{
    private const uint Wood = 1, Stone = 2, Sword = 3;
    private static readonly HashSet<(int, int)> None = [];

    private static Stack Plain(int container, int slot, uint item, int count) => new(container, slot, item, 0, count, 0, 0, 1000);
    private static Stack Gear(int slot, uint id, int level) => new(0, slot, Sword, id, 1, level, 2, 1);
    private static string Name(Entry e) => e.Item switch { Wood => "Wood Logs", Stone => "Stone", _ => "Iron Sword" };

    [Fact]
    public void Matching_stacks_combine_across_containers()
    {
        var entries = Stock.Combine([Plain(0, 0, Wood, 250), Plain(0, 5, Stone, 7), Plain(1, 0, Wood, 40)]);
        Assert.Equal([(Wood, 290L), (Stone, 7L)], entries.Select(e => (e.Item, e.Count)));
    }

    [Fact]
    public void Gear_never_combines()
    {
        var entries = Stock.Combine([Gear(0, 77, 10), Gear(1, 78, 12)]);
        Assert.Equal([10, 12], entries.Select(e => e.Level));
    }

    [Fact]
    public void Search_needs_every_word_in_any_order_and_ignores_case()
    {
        var entries = Stock.Combine([Plain(0, 0, Wood, 1), Plain(0, 1, Stone, 1), Gear(2, 77, 10)]);
        Assert.Equal([Wood], Stock.Search(entries, " logs WOO", Name).Select(e => e.Item));
        Assert.Empty(Stock.Search(entries, "wood stone", Name));
        Assert.Equal([Sword, Stone, Wood], Stock.Search(entries, "", Name).Select(e => e.Item));
    }

    [Fact]
    public void The_smallest_stack_moves_first_and_refused_slots_are_skipped()
    {
        Stack[] stacks = [Plain(0, 0, Wood, 250), Plain(0, 1, Wood, 40), Plain(0, 2, Stone, 1)];
        Entry wood = Stock.Combine(stacks)[0];
        Assert.Equal(1, Stock.Next(stacks, wood, None)!.Slot);
        Assert.Equal(0, Stock.Next(stacks, wood, new HashSet<(int, int)> { (0, 1) })!.Slot);
        Assert.Null(Stock.Next([stacks[2]], wood, None));
    }

    [Theory]
    [InlineData(1000, 1000, 1000)] // whole stacks move at once
    [InlineData(1000, 500, 128)]
    [InlineData(1000, 40, 40)]
    [InlineData(30, 500, 30)]
    public void Part_of_a_stack_moves_in_steps_the_game_can_split(int stack, long wanted, int portion) =>
        Assert.Equal(portion, Stock.Portion(stack, wanted));

    [Fact]
    public void Asking_for_one_sword_never_moves_another()
    {
        Entry wanted = Stock.Combine([Gear(0, 77, 10)])[0];
        Assert.Null(Stock.Next([Gear(0, 78, 10)], wanted, None));
    }

    [Fact]
    public void Deposit_matching_takes_only_plain_items_the_box_knows()
    {
        var matching = Stock.Matching([Plain(0, 0, Wood, 5), Plain(0, 1, Stone, 5), Gear(2, 77, 10)], [Plain(0, 0, Wood, 1), Gear(1, 78, 10)]);
        Assert.Equal([Wood], matching.Select(e => e.Item));
    }

    [Theory]
    [InlineData(true, 3.0, true)]
    [InlineData(true, 10.1, false)]
    [InlineData(false, 3.0, false)]
    [InlineData(true, null, false)]
    [InlineData(true, double.NaN, false)]
    public void Only_our_box_and_only_nearby(bool ours, double? distance, bool allowed) =>
        Assert.Equal(allowed, RequestRules.InReach(ours, distance));

    [Fact]
    public void Repeated_and_senseless_requests_are_refused()
    {
        Assert.True(RequestRules.IsNew(5, 4));
        Assert.False(RequestRules.IsNew(5, 5));
        Assert.False(RequestRules.IsSensible(Wish.Withdraw, Wood, 0, 0));
        Assert.False(RequestRules.IsSensible(Wish.Deposit, Wood, -5, 0));
        Assert.False(RequestRules.IsSensible((Wish)9, Wood, 5, 0));
    }

    [Theory]
    [InlineData(Wish.Withdraw, 100, 100, false, "Took 100.")]
    [InlineData(Wish.Withdraw, 100, 40, true, "Backpack full. Took 40 of 100.")]
    [InlineData(Wish.Deposit, 100, 0, true, "The reliquary is full. Another Keeping Core would make room. Nothing moved.")]
    [InlineData(Wish.DepositMatching, 0, 0, false, "Nothing in your backpack matches what is stored.")]
    public void The_player_hears_what_really_moved(Wish wish, long wanted, long moved, bool full, string text) =>
        Assert.Equal(text, RequestRules.Answer(wish, wanted, moved, full));

    [Fact]
    public void Messages_survive_the_trip()
    {
        var view = new BoxView(9, true, true, 2, 24, [5, 0, 0, 0, 5], [new Entry(Wood, 0, 5_000_000_000, 0, 0, 1000)], [new Entry(Sword, 77, 1, 25, 3, 1)]);
        NetWriter writer = new();
        view.Encode(writer);
        NetReader reader = new(writer.WrittenSpan);
        BoxView back = BoxView.Decode(ref reader);
        Assert.Equal((view.Box, view.Usable, view.Open, view.Used, view.Capacity), (back.Box, back.Usable, back.Open, back.Used, back.Capacity));
        Assert.Equal(view.Cores, back.Cores);
        Assert.Equal(view.Stored, back.Stored);
        Assert.Equal(view.Backpack, back.Backpack);

        var move = new MoveRequest(3, 9, Wish.Deposit, Sword, 77, 1, 4, 5);
        writer = new();
        move.Encode(writer);
        reader = new(writer.WrittenSpan);
        Assert.Equal(move, MoveRequest.Decode(ref reader));
    }
}

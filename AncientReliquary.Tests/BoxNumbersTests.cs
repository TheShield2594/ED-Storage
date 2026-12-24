using AncientReliquary.Rules;
using Xunit;

namespace AncientReliquary.Tests;

public sealed class BoxNumbersTests
{
    [Fact]
    public void A_box_keeps_its_number_when_another_is_picked_up()
    {
        var numbers = new BoxNumbers<int>();
        Assert.Equal([(1, 10), (2, 20)], numbers.Of([10, 20]));

        Assert.Null(numbers.Find(1, [20]));
        Assert.Equal(20, numbers.Find(2, [20]));
        Assert.Equal([(2, 20), (3, 5)], numbers.Of([5, 20])); // number 1 is not given out again
    }

    [Fact]
    public void Without_a_number_there_must_be_exactly_one_box()
    {
        var numbers = new BoxNumbers<int>();
        Assert.Equal(20, numbers.Find(0, [20]));
        Assert.Null(numbers.Find(0, [10, 20]));
        Assert.Null(numbers.Find(0, []));
        Assert.Null(numbers.Find(-1, [10]));
    }
}

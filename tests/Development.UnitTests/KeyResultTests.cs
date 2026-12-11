using Development.Api.Models;

namespace Development.UnitTests;

public class KeyResultTests
{
    private static KeyResult Kr(decimal start, decimal target, decimal current) => new() { Start = start, Target = target, Current = current };

    [Theory]
    [InlineData(0, 100, 0, 0)]
    [InlineData(0, 100, 40, 40)]
    [InlineData(0, 100, 100, 100)]
    [InlineData(3000, 800, 1900, 50)]   // "reduce" key result: going DOWN is progress
    [InlineData(3000, 800, 800, 100)]
    public void Progress_is_the_share_of_the_way_from_start_to_target(decimal start, decimal target, decimal current, double expected) =>
        Assert.Equal(expected, Kr(start, target, current).Progress, precision: 1);

    [Theory]
    [InlineData(0, 100, 150, 100)]      // over-achieved: capped at 100
    [InlineData(0, 100, -20, 0)]        // went backwards: never below 0
    [InlineData(3000, 800, 3500, 0)]
    public void Progress_is_clamped_between_0_and_100(decimal start, decimal target, decimal current, double expected) =>
        Assert.Equal(expected, Kr(start, target, current).Progress, precision: 1);

    [Fact]
    public void Goal_progress_is_the_average_of_its_key_results()
    {
        var goal = new Goal { KeyResults = [Kr(0, 100, 50), Kr(0, 10, 10)] };
        Assert.Equal(75, goal.Progress);
    }

    [Fact]
    public void A_goal_without_key_results_has_no_progress() => Assert.Equal(0, new Goal().Progress);
}

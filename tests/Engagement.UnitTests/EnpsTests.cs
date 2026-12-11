using Engagement.Api.Endpoints;

namespace Engagement.UnitTests;

public class EnpsTests
{
    [Fact]
    public void All_promoters_is_plus_100() => Assert.Equal(100, EnpsCalculator.Calculate([9, 10, 10]));

    [Fact]
    public void All_detractors_is_minus_100() => Assert.Equal(-100, EnpsCalculator.Calculate([0, 3, 6]));

    [Fact]
    public void Passives_count_in_the_total_but_not_on_either_side() =>
        // 2 promoters, 1 detractor, 1 passive -> (2 - 1) / 4 = 25
        Assert.Equal(25, EnpsCalculator.Calculate([10, 9, 4, 7]));

    [Fact]
    public void No_answers_is_zero() => Assert.Equal(0, EnpsCalculator.Calculate([]));
}

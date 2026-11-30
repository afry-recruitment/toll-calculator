using Tolling.Rules;

namespace Tolling.Tests;

public class TollFreeDatesTests
{
    [Fact]
    public void Listed2013Date_IsTollFree()
    {
        DateOnly[] original2013List =
        [
            new(2013, 1, 1),
            new(2013, 3, 28), new(2013, 3, 29),
            new(2013, 4, 1), new(2013, 4, 30),
            new(2013, 5, 1), new(2013, 5, 8), new(2013, 5, 9),
            new(2013, 6, 5), new(2013, 6, 6), new(2013, 6, 21),
            .. Enumerable.Range(1, 31).Select(day => new DateOnly(2013, 7, day)),
            new(2013, 11, 1),
            new(2013, 12, 24), new(2013, 12, 25), new(2013, 12, 26), new(2013, 12, 31),
        ];

        Assert.All(original2013List, date => Assert.True(TollFreeDates.IsTollFree(date)));
    }

    [Theory]
    [InlineData(2013, 3, 27)]
    [InlineData(2013, 6, 28)]
    [InlineData(2013, 8, 1)]
    public void OrdinaryWeekday_IsNotTollFree(int year, int month, int day)
    {
        Assert.False(TollFreeDates.IsTollFree(new DateOnly(year, month, day)));
    }
}

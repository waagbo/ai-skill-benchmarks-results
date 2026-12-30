using TaskBoard.Web.Domain;

namespace TaskBoard.UnitTests;

public sealed class LabelRulesTests
{
    [Theory]
    [InlineData("Design", "design")]
    [InlineData("Straße", "STRAße")]
    [InlineData("Bug fix", "Bug  fix")]
    [InlineData("Bugfix", "Bug\u200Bfix")]
    [InlineData("Caf\u00E9", "Cafe\u0301")]
    public void Names_that_differ_only_by_case_count_as_the_same(string one, string other) =>
        Assert.Equal(LabelNames.Normalize(one), LabelNames.Normalize(other));

    [Fact]
    public void Different_names_stay_different() =>
        Assert.NotEqual(LabelNames.Normalize("Design"), LabelNames.Normalize("Designs"));
}

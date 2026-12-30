namespace TaskBoard.Rules.Tests;

public class LabelOrderTests
{
    private static readonly string[] On = ["Design", "Research"];

    [Fact]
    public void A_Label_ticked_on_goes_last() =>
        Assert.Equal(["Design", "Research", "Content"], LabelOrder.Tick(On, "Content", on: true));

    [Fact]
    public void A_Label_ticked_off_leaves_the_others_in_their_order() =>
        Assert.Equal(["Research"], LabelOrder.Tick(On, "Design", on: false));

    [Fact]
    public void A_Label_that_is_on_already_keeps_its_place() =>
        Assert.Equal(On, LabelOrder.Tick(On, "Design", on: true));
}

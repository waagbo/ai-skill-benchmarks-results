using TaskBoard.Shared.Rules;

namespace TaskBoard.Shared.Tests;

public class RetryIdTests
{
    [Fact]
    public void The_same_text_sent_again_goes_under_the_same_id()
    {
        var id = new RetryId();

        var first = id.For("To do");

        Assert.NotEqual(Guid.Empty, first);
        Assert.Equal(first, id.For("To do"));
    }

    [Fact]
    public void Other_text_goes_under_a_new_id()
    {
        var id = new RetryId();

        Assert.NotEqual(id.For("To do"), id.For("To do!"));
    }

    [Fact]
    public void Once_the_item_is_made_the_same_text_makes_another()
    {
        var id = new RetryId();
        var first = id.For("To do");

        id.Spend();

        Assert.NotEqual(first, id.For("To do"));
    }
}

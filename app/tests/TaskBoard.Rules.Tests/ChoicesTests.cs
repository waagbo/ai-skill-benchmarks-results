using TaskBoard.Shared.Rules;

namespace TaskBoard.Rules.Tests;

public sealed class ChoicesTests
{
    private sealed record Choice(int Id, string Name);

    private static readonly Choice Ann = new(1, "Ann");
    private static readonly Choice Ben = new(2, "Ben");
    private static readonly Choice Cat = new(3, "Cat");

    private static IReadOnlyList<Choice> Keeping(Choice[] offered, Choice[] before, params int[] chosen) =>
        Choices.Keeping(offered, before, choice => choice.Id, choice => chosen.Contains(choice.Id));

    [Fact]
    public void A_chosen_one_that_is_no_longer_offered_stays_in_its_place() =>
        Assert.Equal([Ann, Ben, Cat], Keeping(offered: [Ann, Cat], before: [Ann, Ben, Cat], chosen: 2));

    [Fact]
    public void An_unchosen_one_that_is_no_longer_offered_goes() =>
        Assert.Equal([Ann, Cat], Keeping(offered: [Ann, Cat], before: [Ann, Ben, Cat], chosen: 1));

    [Fact]
    public void What_is_offered_is_shown_as_it_is_now_and_in_its_order()
    {
        var renamed = Ann with { Name = "Anne" };

        Assert.Equal([Cat, renamed], Keeping(offered: [Cat, renamed], before: [Ann], chosen: 1));
    }

    [Fact]
    public void A_chosen_one_that_stood_first_stays_first() =>
        Assert.Equal([Ann, Ben, Cat], Keeping(offered: [Ben, Cat], before: [Ann, Ben], chosen: 1));
}

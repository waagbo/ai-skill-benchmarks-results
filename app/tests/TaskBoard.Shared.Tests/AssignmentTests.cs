using TaskBoard.Shared.Rules;

namespace TaskBoard.Shared.Tests;

/// <summary>Who is assigned to a card while the members of its board change.</summary>
public class AssignmentTests
{
    // Fixed, because a save gives the ids in their order.
    private static readonly Guid Alice = new("00000000-0000-0000-0000-000000000001");
    private static readonly Guid Bob = new("00000000-0000-0000-0000-000000000002");
    private static readonly Guid Carol = new("00000000-0000-0000-0000-000000000003");

    [Fact]
    public void A_save_puts_on_and_takes_off_those_it_was_offered() =>
        Assert.Equal([Bob], Assignment.Saved([Alice], [Bob], Members(Alice, Bob), offered: [Alice, Bob]));

    [Fact]
    public void A_save_keeps_the_assignment_of_a_member_it_was_not_offered() =>
        Assert.Equal([Alice, Bob], Assignment.Saved([Bob], [Alice], Members(Alice, Bob), offered: [Alice]));

    [Fact]
    public void A_save_without_a_list_of_those_offered_was_offered_all_members() =>
        Assert.Equal([Alice], Assignment.Saved([Bob], [Alice], Members(Alice, Bob), offered: null));

    [Fact]
    public void A_save_leaves_only_members_assigned() =>
        Assert.Equal([Alice], Assignment.Saved([Bob], [Alice, Carol], Members(Alice), offered: [Alice]));

    [Fact]
    public void Who_is_no_longer_a_member_goes_from_an_open_screen() =>
        Assert.Equal(
            [Alice],
            Assignment.Reoffered(
                shown: [Alice, Bob], offered: [Alice, Bob], Members(Alice), assigned: [Alice]));

    [Fact]
    public void Who_is_a_member_again_comes_with_the_assignment_the_card_kept() =>
        Assert.Equal(
            [Alice, Bob],
            Assignment.Reoffered(
                shown: [Alice], offered: [Alice], Members(Alice, Bob), assigned: [Alice, Bob]));

    // Bob was taken off on the screen and Carol put on, neither saved yet.
    [Fact]
    public void What_was_chosen_on_an_open_screen_stays() =>
        Assert.Equal(
            [Carol],
            Assignment.Reoffered(
                shown: [Carol], offered: [Bob, Carol], Members(Bob, Carol), assigned: [Bob]));

    private static HashSet<Guid> Members(params Guid[] ids) => [.. ids];
}

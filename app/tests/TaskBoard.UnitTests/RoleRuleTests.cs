using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Rules;
using Xunit;

namespace TaskBoard.UnitTests;

public sealed class RoleRuleTests
{
    private static readonly AppUser Carol = new() { Id = Guid.NewGuid(), DisplayName = "Carol Dahl" };

    private static BoardMember Member(BoardRole role) => new() { UserId = Guid.NewGuid(), Role = role };

    [Fact]
    public void The_owner_manages_members_and_deletes_the_board()
    {
        Assert.Null(Permissions.ManageMembers(BoardRole.Owner));
        Assert.Null(Permissions.DeleteBoard(BoardRole.Owner));
    }

    [Fact]
    public void A_member_does_neither()
    {
        Assert.Equal(RuleFailure.Forbidden, Permissions.ManageMembers(BoardRole.Member)?.Failure);
        Assert.Equal(RuleFailure.Forbidden, Permissions.DeleteBoard(BoardRole.Member)?.Failure);
        Assert.Equal(RuleFailure.Forbidden, MemberRules.Add(BoardRole.Member, Carol, alreadyMember: false)?.Failure);
        Assert.Equal(RuleFailure.Forbidden, MemberRules.Remove(BoardRole.Member, Member(BoardRole.Member))?.Failure);
    }

    [Fact]
    public void An_existing_user_can_be_added_once()
    {
        Assert.Null(MemberRules.Add(BoardRole.Owner, Carol, alreadyMember: false));
        Assert.Equal("Carol Dahl is already a member.", MemberRules.Add(BoardRole.Owner, Carol, alreadyMember: true)?.Message);
    }

    [Fact]
    public void Someone_without_a_user_cannot_be_added()
    {
        Assert.Equal("There is no user with that email address.", MemberRules.Add(BoardRole.Owner, user: null, alreadyMember: false)?.Message);
    }

    [Fact]
    public void The_owner_can_remove_members_but_not_the_owner()
    {
        Assert.Null(MemberRules.Remove(BoardRole.Owner, Member(BoardRole.Member)));
        Assert.Equal(RuleFailure.Invalid, MemberRules.Remove(BoardRole.Owner, Member(BoardRole.Owner))?.Failure);
        Assert.Equal(RuleFailure.NotFound, MemberRules.Remove(BoardRole.Owner, member: null)?.Failure);
    }
}

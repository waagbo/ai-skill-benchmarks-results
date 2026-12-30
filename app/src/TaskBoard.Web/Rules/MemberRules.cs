using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Rules;

public static class MemberRules
{
    /// <summary>Only someone who already has a user can be added; nobody is invited or registered.</summary>
    /// <param name="user">The user with the email address that was typed, if there is one.</param>
    public static RuleError? Add(BoardRole actor, AppUser? user, bool alreadyMember)
    {
        if (Permissions.ManageMembers(actor) is { } forbidden)
        {
            return forbidden;
        }

        if (user is null)
        {
            return RuleError.Invalid("There is no user with that email address.");
        }

        return alreadyMember ? RuleError.Invalid($"{user.DisplayName} is already a member.") : null;
    }

    public static RuleError? Remove(BoardRole actor, BoardMember? member)
    {
        if (Permissions.ManageMembers(actor) is { } forbidden)
        {
            return forbidden;
        }

        if (member is null)
        {
            return RuleError.NotFound("That person is not a member of the board.");
        }

        return member.Role == BoardRole.Owner ? RuleError.Invalid("The owner cannot be removed from the board.") : null;
    }
}

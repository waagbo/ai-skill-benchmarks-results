namespace TaskBoard.Shared;

public sealed record AddMemberRequest(string Email);

public static class MemberMessages
{
    public const string UnknownEmail = "No user has that email address.";
    public const string AlreadyMember = "That person is already a member of this board.";
    public const string OwnerStays = "The owner cannot be removed from the board.";
}

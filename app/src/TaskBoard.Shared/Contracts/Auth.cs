namespace TaskBoard.Shared;

public sealed record LoginRequest(string Email, string Password);

public sealed record UserDto(Guid Id, string Email, string DisplayName);

public static class AuthMessages
{
    /// <summary>One message for every failure, so that it does not reveal which accounts exist.</summary>
    public const string SignInFailed =
        "Wrong email or password, or the account is locked after too many attempts. Try again in a few minutes.";
}

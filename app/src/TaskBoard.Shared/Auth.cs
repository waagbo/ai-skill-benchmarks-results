namespace TaskBoard.Shared;

public sealed record SignInRequest(string Email, string Password);

public sealed record UserDto(Guid Id, string Name, string Email);

public static class ApiHeaders
{
    /// <summary>Required on every request that changes something. A cross-site form cannot set it.</summary>
    public const string Request = "X-TaskBoard";
}

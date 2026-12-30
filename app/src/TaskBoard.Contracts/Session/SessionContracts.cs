namespace TaskBoard.Contracts;

public sealed record SignInRequest(string Email, string Password);

public sealed record CurrentUser(Guid Id, string Name, string Email);

/// <summary>Sent back in the header on every state-changing request. It is bound to who is signed in.</summary>
public sealed record AntiforgeryToken(string Token)
{
    public const string HeaderName = "X-CSRF-TOKEN";
}

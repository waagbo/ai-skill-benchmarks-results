using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Users;
using TaskBoard.Web.Infrastructure;
using SignInResult = Microsoft.AspNetCore.Identity.SignInResult;

namespace TaskBoard.Web.Features.Session;

public sealed class SessionFeature : IFeature
{
    // One message for every way of failing, so that outsiders can't tell whether an email has a User.
    private const string SignInFailed =
        "Sign-in failed. Check your email and password. After several wrong passwords, wait a few minutes.";

    public void MapEndpoints(RouteGroupBuilder api)
    {
        var session = api.MapGroup("/session");
        session.MapGet("/antiforgery", GetAntiforgeryToken).AllowAnonymous();
        session.MapPost("/sign-in", SignInAsync).AllowAnonymous();
        session.MapPost("/sign-out", SignOutAsync);
        session.MapGet("/", GetCurrentUserAsync);
    }

    private static AntiforgeryToken GetAntiforgeryToken(IAntiforgery antiforgery, HttpContext context) =>
        new(antiforgery.GetAndStoreTokens(context).RequestToken!);

    private static async Task<IResult> SignInAsync(
        SignInRequest request, UserManager<User> users, SignInManager<User> signIn, AppDbContext database,
        CancellationToken cancellationToken)
    {
        var password = request.Password ?? "";
        var email = request.Email?.Trim() ?? "";

        // No address holds control characters, and the database refuses some of them.
        var user = email.Any(char.IsControl) ? null : await users.FindByEmailAsync(email);
        if (user is not null
            && await CheckInTurnAsync(user, password, users, signIn, database, cancellationToken) is { } result)
        {
            return result.Succeeded ? Results.Ok(Describe(user)) : Problems.NotSignedIn(SignInFailed);
        }

        // No password was checked, as the email is unknown or sign-in is locked. Do the same work all the same,
        // so that the time taken doesn't tell these apart from a wrong password.
        users.PasswordHasher.HashPassword(user ?? new User { Name = "" }, password);
        return Problems.NotSignedIn(SignInFailed);
    }

    // Attempts for one User take turns. Identity counts a wrong password on the User it has read, and drops the
    // count if another attempt changed that User in the meantime, so guesses sent together would get round the lockout.
    // Null if sign-in is locked and the password therefore not checked.
    private static async Task<SignInResult?> CheckInTurnAsync(
        User user, string password, UserManager<User> users, SignInManager<User> signIn, AppDbContext database,
        CancellationToken cancellationToken)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        await database.Database.ExecuteSqlAsync(
            $"""SELECT 1 FROM "AspNetUsers" WHERE "Id" = {user.Id} FOR NO KEY UPDATE""", cancellationToken);
        await database.Entry(user).ReloadAsync(cancellationToken);
        if (await users.IsLockedOutAsync(user))
        {
            return null;
        }

        var result = await signIn.PasswordSignInAsync(user, password, isPersistent: false, lockoutOnFailure: true);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    private static async Task<IResult> SignOutAsync(SignInManager<User> signIn)
    {
        await signIn.SignOutAsync();
        return Results.NoContent();
    }

    private static async Task<IResult> GetCurrentUserAsync(HttpContext context, UserManager<User> users)
    {
        var user = await users.GetUserAsync(context.User);
        return user is null ? Problems.NotSignedIn("Sign in to continue.") : Results.Ok(Describe(user));
    }

    private static CurrentUser Describe(User user) => new(user.Id, user.Name, user.Email!);
}

using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Auth;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Server.Api;

public sealed class SessionEndpoints : IApiArea
{
    public void Map(RouteGroupBuilder api)
    {
        api.MapPost("/session", SignIn).AllowAnonymous();
        api.MapGet("/session", GetCurrentUser);
        api.MapDelete("/session", SignOut);
    }

    private static async Task<IResult> SignIn(SignInRequest request, SignInManager<AppUser> signIn, AppDbContext db)
    {
        var users = signIn.UserManager;
        if (await users.FindByEmailAsync(request.Email) is { } user)
        {
            // One attempt at a time for each User. Attempts side by side would each read the same count of failures,
            // only one of them would be counted, and the lockout would never come.
            await using var transaction = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlAsync(
                $"""SELECT 1 FROM "AspNetUsers" WHERE "Id" = {user.Id} FOR NO KEY UPDATE""");
            await db.Entry(user).ReloadAsync();
            if (!await users.IsLockedOutAsync(user))
            {
                var result = await signIn.PasswordSignInAsync(
                    user, request.Password, isPersistent: false, lockoutOnFailure: true);
                await transaction.CommitAsync();
                return result.Succeeded ? Results.Ok(user.ToDto()) : Failed();
            }
        }

        // No password to check, for want of a User or during a lockout. Take as long as if there were one, so that the
        // time does not tell which emails are Users'. Hashing a password costs what checking one does.
        users.PasswordHasher.HashPassword(new AppUser { DisplayName = "" }, request.Password);
        return Failed();
    }

    private static async Task<IResult> SignOut(
        HttpContext http, SignInManager<AppUser> signIn, IHubContext<LiveHub> live)
    {
        var userId = http.User.GetUserId();
        await signIn.SignOutAsync();
        // After the answer, which takes the cookie away: a page told sooner could find that it still has its session.
        http.Response.OnCompleted(() => live.Clients.User(userId.ToString()).SendAsync(LiveUpdatesContract.CheckSession));
        return Results.NoContent();
    }

    // One answer for every failure, a lockout included, so that nobody can probe for Users.
    private static IResult Failed() => Results.StatusCode(StatusCodes.Status401Unauthorized);

    private static async Task<IResult> GetCurrentUser(ClaimsPrincipal principal, AppDbContext db) =>
        await db.Users.FindAsync(principal.GetUserId()) is { } user
            ? Results.Ok(user.ToDto())
            : Results.Unauthorized();
}

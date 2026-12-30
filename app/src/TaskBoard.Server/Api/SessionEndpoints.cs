using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

namespace TaskBoard.Server.Api;

public static class SessionEndpoints
{
    /// <summary>One message for every refusal, so that it does not tell which accounts exist.</summary>
    private const string Refusal =
        "Sign-in failed. Check the email and password. After 5 failed attempts an account is locked for 5 minutes.";

    public static void MapSessionEndpoints(this IEndpointRouteBuilder app, IEndpointRouteBuilder api)
    {
        app.MapGet("/api/antiforgery", (HttpContext context, IAntiforgery antiforgery) =>
            new AntiforgeryDto(antiforgery.GetAndStoreTokens(context).RequestToken!)).AllowAnonymous();

        app.MapPost("/api/session", SignIn).AllowAnonymous();

        api.MapGet("/session", async (ClaimsPrincipal principal, UserManager<User> users) =>
            await users.GetUserAsync(principal) is { } user
                ? Results.Ok(new UserDto(user.Id, user.Name))
                : Results.Unauthorized());

        api.MapDelete("/session", async (SignInManager<User> signIn) =>
        {
            await signIn.SignOutAsync();
            return Results.NoContent();
        });
    }

    private static async Task<IResult> SignIn(
        SignInRequest request, AppDbContext db, UserManager<User> users, SignInManager<User> signIn, IPasswordHasher<User> hasher)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        // Attempts on one account wait for each other, so that guesses sent together are all counted.
        var normalized = users.NormalizeEmail(Input.Email(request.Email));
        var user = (await db.Users
                .FromSql($"""SELECT * FROM "AspNetUsers" WHERE "NormalizedEmail" = {normalized} FOR UPDATE""")
                .ToListAsync())
            .SingleOrDefault();

        if (user is null || await users.IsLockedOutAsync(user))
        {
            // Takes as long as a wrong password does, so that timing does not tell which accounts exist.
            hasher.HashPassword(new User { Name = "" }, request.Password ?? "");
            return Problems.Refuse(StatusCodes.Status401Unauthorized, Refusal);
        }

        var result = await signIn.PasswordSignInAsync(user, request.Password ?? "", isPersistent: false, lockoutOnFailure: true);
        await transaction.CommitAsync();

        return result.Succeeded
            ? Results.Ok(new UserDto(user.Id, user.Name))
            : Problems.Refuse(StatusCodes.Status401Unauthorized, Refusal);
    }
}

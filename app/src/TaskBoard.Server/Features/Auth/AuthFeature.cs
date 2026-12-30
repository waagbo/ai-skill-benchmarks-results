using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Contracts.Auth;
using TaskBoard.Server.Data;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.Auth;

public sealed class AuthFeature : IFeature
{
    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        app.MapPost(ApiRoutes.SignIn, SignInAsync).AllowAnonymous();

        app.MapPost(ApiRoutes.SignOut, async (SignInManager<User> signIn) =>
        {
            await signIn.SignOutAsync();
            return TypedResults.NoContent();
        });

        app.MapGet(ApiRoutes.CurrentUser, async (ClaimsPrincipal principal, UserManager<User> users) =>
            await users.GetUserAsync(principal) is { } user
                ? Results.Ok(new CurrentUser(user.Id, user.Email!, user.DisplayName))
                : Results.Unauthorized());
    }

    /// <summary>Every failure is the same bare 401, so it cannot tell whether the email exists.</summary>
    private static async Task<IResult> SignInAsync(
        SignInRequest request, HttpContext context, AppDbContext db, UserManager<User> users,
        SignInManager<User> signIn)
    {
        if (string.IsNullOrEmpty(request.Email) || string.IsNullOrEmpty(request.Password))
        {
            return Results.Unauthorized();
        }

        // Attempts on one user are taken one at a time, or guesses sent together would be counted as one.
        // A write that changes nothing locks the user's row until the transaction ends.
        await using var transaction = await db.Database.BeginTransactionAsync();
        var email = users.NormalizeEmail(request.Email);
        await db.Users.Where(u => u.NormalizedEmail == email)
            .ExecuteUpdateAsync(set => set.SetProperty(u => u.AccessFailedCount, u => u.AccessFailedCount));

        var user = await users.FindByEmailAsync(request.Email);
        if (user is null || await users.IsLockedOutAsync(user))
        {
            // Costs the same time as checking a real password.
            users.PasswordHasher.HashPassword(new User { DisplayName = "" }, request.Password);
            return Results.Unauthorized();
        }

        var result = await signIn.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        await transaction.CommitAsync();
        if (!result.Succeeded)
        {
            return Results.Unauthorized();
        }

        await StartSessionAsync(context, signIn, user);
        return Results.NoContent();
    }

    /// <summary>
    /// Signs the user in under a session of its own, also in a browser that is signed in already: keeping that
    /// session's key would make every copy of the old cookie answer as the new user.
    /// </summary>
    private static async Task StartSessionAsync(HttpContext context, SignInManager<User> signIn, User user)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            await signIn.SignOutAsync();
        }

        // The cookie handler of this request has read the old key and would sign in under it again, even with
        // its session gone. A handler from a new scope finds no session, and so makes a new key.
        var requestServices = context.RequestServices;
        await using var scope = requestServices.CreateAsyncScope();
        context.RequestServices = scope.ServiceProvider;
        try
        {
            await signIn.SignInAsync(user, isPersistent: false, authenticationMethod: "pwd");
        }
        finally
        {
            context.RequestServices = requestServices;
        }
    }
}

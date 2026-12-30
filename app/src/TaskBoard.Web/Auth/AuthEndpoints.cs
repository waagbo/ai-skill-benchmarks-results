using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Auth;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this RouteGroupBuilder api)
    {
        var auth = api.MapGroup("/auth");

        auth.MapGet("/antiforgery", (ClaimsPrincipal user, IAntiforgery antiforgery, HttpContext context) =>
            new AntiforgeryDto(
                antiforgery.GetAndStoreTokens(context).RequestToken!,
                user.Identity?.IsAuthenticated is true ? user.UserId() : null))
            .AllowAnonymous();

        auth.MapPost("/login", LoginAsync).AllowAnonymous();

        auth.MapPost("/logout", async (
            ClaimsPrincipal user, AppDbContext db, HttpContext context, CancellationToken cancellation) =>
        {
            var id = user.SessionId();
            await db.Sessions.Where(s => s.Id == id).ExecuteDeleteAsync(cancellation);
            await context.SignOutAsync(IdentityConstants.ApplicationScheme);
            return Results.NoContent();
        });

        // Sent when the person types or clicks, also when what they do asks nothing else of the server.
        auth.MapPost("/renew", async (
            RenewSessionRequest request,
            ClaimsPrincipal user,
            AppDbContext db,
            SessionSettings settings,
            TimeProvider time,
            CancellationToken cancellation) =>
        {
            var ago = TimeSpan.FromSeconds(Math.Clamp(request.IdleSeconds, 0, settings.IdleTimeout.TotalSeconds));
            var seen = time.GetUtcNow() - ago;
            var id = user.SessionId();
            await db.Sessions.Where(s => s.Id == id && s.LastSeenAt < seen)
                .ExecuteUpdateAsync(update => update.SetProperty(s => s.LastSeenAt, seen), cancellation);
            return Results.NoContent();
        });

        auth.MapGet("/me", async (ClaimsPrincipal user, UserManager<AppUser> users) =>
        {
            var account = await users.GetUserAsync(user);
            return account is null ? Results.Unauthorized() : Results.Ok(ToDto(account));
        });
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request,
        AppDbContext db,
        UserManager<AppUser> users,
        SignInManager<AppUser> signIn,
        SessionSettings settings,
        TimeProvider time,
        CancellationToken cancellation)
    {
        // The same answer for an unknown address, a wrong password and a locked account.
        var refused = Problems.Of(
            StatusCodes.Status401Unauthorized, ErrorCodes.InvalidLogin, "The email or password is wrong.");
        var password = request.Password ?? "";

        var user = await users.FindByTypedEmailAsync(request.Email);
        if (user is null)
        {
            // Spends the time a password check takes, so the answer's delay does not tell who has an account.
            users.PasswordHasher.HashPassword(new AppUser { DisplayName = "" }, password);
            return refused;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);

        // Guesses that arrive at the same time wait for each other, so each one counts towards the lockout.
        await db.Database.ExecuteSqlAsync(
            $"""SELECT 1 FROM "AspNetUsers" WHERE "Id" = {user.Id} FOR UPDATE""", cancellation);
        await db.Entry(user).ReloadAsync(cancellation);

        var lockedAlready = await users.IsLockedOutAsync(user);
        var result = await signIn.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            await transaction.CommitAsync(cancellation);

            // A locked account is refused without a check of the password. Spend the time anyway.
            if (lockedAlready)
            {
                users.PasswordHasher.HashPassword(user, password);
            }

            return refused;
        }

        var now = time.GetUtcNow();
        await db.Sessions.Where(s => s.UserId == user.Id).Over(now, settings).ExecuteDeleteAsync(cancellation);
        var session = new Session { Id = Guid.CreateVersion7(), UserId = user.Id, CreatedAt = now, LastSeenAt = now };
        db.Sessions.Add(session);
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);

        await signIn.SignInWithClaimsAsync(
            user, isPersistent: false, [new Claim(Sessions.Claim, session.Id.ToString())]);
        return Results.Ok(ToDto(user));
    }

    private static UserDto ToDto(AppUser user) => new(user.Id, user.DisplayName, user.Email!, user.Color);
}

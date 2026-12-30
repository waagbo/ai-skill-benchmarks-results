using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Server.Services;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Server.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/auth");
        group.MapPost("/login", Login);
        group.MapPost("/logout", (Delegate)Logout).RequireAuthorization();
        group.MapGet("/me", Me).RequireAuthorization();
    }

    private static async Task<IResult> Login(
        LoginRequest request,
        HttpContext http,
        TaskBoardDbContext db,
        PasswordService passwords,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrEmpty(request.Password))
        {
            return Results.BadRequest(new ErrorResponse { Message = "Enter your email and password." });
        }

        var normalizedEmail = request.Email.Trim().Normalize().ToUpperInvariant();
        var user = await db.Users.SingleOrDefaultAsync(
            candidate => candidate.NormalizedEmail == normalizedEmail,
            cancellationToken);

        if (user is null || !passwords.Verify(request.Password, user.PasswordHash))
        {
            return Results.Json(
                new ErrorResponse { Message = "The email or password is incorrect." },
                statusCode: StatusCodes.Status401Unauthorized);
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Name),
            new Claim(ClaimTypes.Email, user.Email)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await http.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
            });

        return Results.Ok(Mappings.ToDto(user));
    }

    private static async Task<IResult> Logout(HttpContext http)
    {
        await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Results.Ok();
    }

    private static async Task<IResult> Me(
        ClaimsPrincipal principal,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        var userId = CurrentUser.GetUserId(principal);
        if (!userId.HasValue)
        {
            return Results.Unauthorized();
        }

        var user = await db.Users.FindAsync([userId.Value], cancellationToken);
        return user is null ? Results.Unauthorized() : Results.Ok(Mappings.ToDto(user));
    }
}

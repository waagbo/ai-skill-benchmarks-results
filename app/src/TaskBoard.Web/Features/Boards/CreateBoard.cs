using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Domain;

namespace TaskBoard.Web.Features.Boards;

internal static class CreateBoard
{
    public static async Task<Results<Ok<BoardSummary>, ValidationProblem>> HandleAsync(
        CreateBoardRequest request, ClaimsPrincipal user, BoardDbContext db, TimeProvider time, CancellationToken ct)
    {
        if (TextRules.Required(request.Name, Limits.BoardName) is not { } name)
        {
            return Requests.Invalid(nameof(request.Name), $"Enter a board name of 1 to {Limits.BoardName} characters.");
        }

        var board = new Board { Name = name, CreatedAt = time.GetUtcNow() };
        board.Members.Add(new BoardMember { UserId = user.UserId(), Role = BoardRole.Owner });
        db.Boards.Add(board);
        await db.SaveChangesAsync(ct);

        return TypedResults.Ok(new BoardSummary(board.Id, board.Name));
    }
}

using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

namespace TaskBoard.Server.Endpoints;

public static class EndpointHelpers
{
    public static Guid UserId(this ClaimsPrincipal principal) =>
        Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static Task<BoardMember?> MembershipAsync(this AppDbContext db, Guid boardId, ClaimsPrincipal principal)
    {
        var userId = principal.UserId();
        return db.BoardMembers.SingleOrDefaultAsync(m => m.BoardId == boardId && m.UserId == userId);
    }

    /// <summary>
    /// Serialises changes to the order of lists and cards on one board until the transaction ends,
    /// so that two people moving at the same time cannot leave duplicate positions.
    /// </summary>
    public static Task LockBoardAsync(this AppDbContext db, Guid boardId) =>
        db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Boards" WHERE "Id" = {boardId} FOR UPDATE""");

    public static string? Clean(string? value, int maxLength) =>
        value?.Trim() is { Length: > 0 } trimmed && trimmed.Length <= maxLength ? trimmed : null;

    public static IResult Invalid(string message) => Results.Problem(message, statusCode: StatusCodes.Status400BadRequest);

    public static IResult InvalidName(string what, int maxLength = Limits.Name) =>
        Invalid($"{what} must have between 1 and {maxLength} characters.");

    public static CardDto ToDto(this Card card) => new(
        card.Id,
        card.ListId,
        card.Title,
        card.Description,
        card.DueDate,
        [.. card.Labels.OrderBy(l => l.Position).Select(l => l.LabelId)],
        [.. card.Assignees.Select(a => a.UserId)],
        [.. card.Checklist.OrderBy(i => i.Position).Select(i => new ChecklistItemDto(i.Text, i.Done))],
        card.Version);
}

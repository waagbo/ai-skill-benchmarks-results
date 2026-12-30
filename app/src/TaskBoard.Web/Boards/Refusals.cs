using TaskBoard.Shared;

namespace TaskBoard.Web.Boards;

/// <summary>The refusals that more than one kind of change gives.</summary>
public static class Refusals
{
    public static IResult NotFound(string message) =>
        Problems.Of(StatusCodes.Status404NotFound, ErrorCodes.NotFound, message);

    public static IResult Conflict(string code, string message) =>
        Problems.Of(StatusCodes.Status409Conflict, code, message);

    public static IResult OwnerOnly() => Problems.Of(
        StatusCodes.Status403Forbidden, ErrorCodes.OwnerOnly, "Only the owner of the board can do this.");

    public static IResult ViewerOnly() => Problems.Of(
        StatusCodes.Status403Forbidden, ErrorCodes.Viewer, "You are a viewer of this board, so you cannot change it.");

    public static IResult ListRemoved() => Conflict(ErrorCodes.ListRemoved, "This list was removed.");

    public static IResult ListNotFound() => NotFound("This list does not exist.");
}

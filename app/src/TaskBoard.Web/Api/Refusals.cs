using TaskBoard.Shared;

namespace TaskBoard.Web.Api;

public static class Refusals
{
    public static IResult Refuse(int status, string code, string message) =>
        Results.Json(new ErrorDto(code, message), statusCode: status);

    public static IResult Invalid(string message) => Refuse(StatusCodes.Status400BadRequest, "invalid", message);

    public static IResult Conflict(string code, string message) => Refuse(StatusCodes.Status409Conflict, code, message);

    public static IResult BoardNotFound() => Refuse(StatusCodes.Status404NotFound, "board_not_found", "Board not found");

    public static IResult NotOnBoard() => Refuse(StatusCodes.Status404NotFound, "not_found", "That is not on this board.");

    public static IResult ListRemoved() => Conflict("list_removed", "Someone removed this list.");

    public static IResult CardChanged() => Conflict("card_changed", "Someone else has changed this card.");

    public static IResult NotOwner() => Refuse(StatusCodes.Status403Forbidden, "not_owner", "Only the board's owner can do that.");
}

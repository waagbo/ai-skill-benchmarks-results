using TaskBoard.Shared.Api;

namespace TaskBoard.Server.Boards;

/// <summary>
/// A new board, list or card comes under an id that the caller chose, so that a request that is sent again
/// after a lost answer makes nothing twice. An id that is stored where the request asks for it is that same
/// request: done. Stored anywhere else, it is refused, and the answer says nothing about what has it.
/// </summary>
public static class NewItem
{
    public static IResult? RefuseWithoutId(Guid id) => id == Guid.Empty
        ? Results.Problem(statusCode: StatusCodes.Status400BadRequest, detail: "The request has no id.")
        : null;

    public static IResult Made(Guid id) => Results.Created((string?)null, new CreatedResponse(id));

    /// <summary>The answer for an id that is stored already.</summary>
    /// <param name="here">Whether it is stored where this request asks for it.</param>
    public static IResult Again(Guid id, bool here) => here
        ? Made(id)
        : Results.Problem(
            statusCode: StatusCodes.Status409Conflict,
            detail: "This could not be added. Reload the page and try again.");
}

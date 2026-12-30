using TaskBoard.Client.Api;

namespace TaskBoard.Client.Boards;

/// <summary>A change to the board that a part of the page asks the page to make.</summary>
/// <param name="FocusAfter">Id of the element to focus once the board has been read again.</param>
public sealed record BoardChange(Func<Task<ApiResult>> Send, string? FocusAfter = null);

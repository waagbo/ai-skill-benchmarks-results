using TaskBoard.Client.Services;

namespace TaskBoard.Client.Boards;

/// <summary>
/// The one way a change to the open board is made: send it, then load the board again, also after a failure.
/// </summary>
public delegate Task<Failure?> BoardChange(Func<Task<Result>> send);

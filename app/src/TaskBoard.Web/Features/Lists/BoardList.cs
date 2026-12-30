using TaskBoard.Web.Features.Boards;

namespace TaskBoard.Web.Features.Lists;

/// <summary>A List of a Board. Not called List, so as not to hide <see cref="System.Collections.Generic.List{T}"/>.</summary>
public sealed class BoardList : IUniquelyNamed
{
    public Guid Id { get; set; }

    public Guid BoardId { get; set; }

    public required string Name { get; set; }

    /// <summary>Where the List stands on its Board: the lower, the further left.</summary>
    public int Position { get; set; }

    /// <summary>
    /// A List is never erased, only marked. Its Archived cards still name it, and its name is free again.
    /// </summary>
    public bool IsRemoved { get; set; }
}

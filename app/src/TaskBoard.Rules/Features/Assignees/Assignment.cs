namespace TaskBoard.Rules.Assignees;

public static class Assignment
{
    /// <summary>Only Members of the Board can be Assignees.</summary>
    public static bool IsAllowed(IEnumerable<Guid> requested, IEnumerable<Guid> members) => !requested.Except(members).Any();

    /// <summary>What turns the current Assignees into the requested ones.</summary>
    public static (IReadOnlyList<Guid> Added, IReadOnlyList<Guid> Removed) Change(IReadOnlyCollection<Guid> current, IReadOnlyCollection<Guid> requested) =>
        ([.. requested.Except(current)], [.. current.Except(requested)]);
}

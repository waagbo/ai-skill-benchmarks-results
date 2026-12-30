namespace TaskBoard.Shared.Rules;

/// <summary>
/// Who is assigned to a card while the members of its board change. A screen decides only about those it
/// offered: for anyone else, what the card has stays.
/// </summary>
public static class Assignment
{
    /// <summary>
    /// Who a save leaves assigned, of the members: those it asks for, and those assigned already that its
    /// screen did not offer. Someone added to the board again after the card was read is one of these.
    /// </summary>
    /// <param name="assigned">Who the stored card has assigned, members or not.</param>
    /// <param name="offered">Null stands for all members.</param>
    public static Guid[] Saved(
        IEnumerable<Guid> assigned, IEnumerable<Guid> asked, IReadOnlySet<Guid> members,
        IReadOnlyCollection<Guid>? offered)
    {
        var unseen = assigned.Where(id => offered is not null && !offered.Contains(id));
        return [.. asked.Union(unseen).Where(members.Contains).Order()];
    }

    /// <summary>
    /// Who an open screen shows as assigned once it offers the members as they are now. Who is no longer a
    /// member goes, and who is offered again comes with the assignment that the card has kept.
    /// </summary>
    /// <param name="shown">Who the screen showed as assigned until now.</param>
    /// <param name="offered">Who it offered until now.</param>
    /// <param name="members">Who it offers from now on.</param>
    /// <param name="assigned">Who the card, as read now, has assigned.</param>
    public static Guid[] Reoffered(
        IEnumerable<Guid> shown, IEnumerable<Guid> offered, IReadOnlySet<Guid> members, IEnumerable<Guid> assigned) =>
        [.. shown.Where(members.Contains).Union(assigned.Except(offered))];
}

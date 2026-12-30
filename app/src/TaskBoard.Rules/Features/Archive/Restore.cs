namespace TaskBoard.Rules.Archive;

public static class Restore
{
    /// <summary>
    /// The List a restored Card goes to: its old one while the Board still has it, otherwise the one the Member chose.
    /// Null when a choice is needed.
    /// </summary>
    public static Guid? TargetList(Guid oldListId, bool oldListRemoved, Guid? chosen) => oldListRemoved ? chosen : oldListId;
}

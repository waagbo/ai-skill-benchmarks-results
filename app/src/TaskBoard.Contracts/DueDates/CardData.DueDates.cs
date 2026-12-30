namespace TaskBoard.Contracts;

public sealed partial record CardData
{
    /// <summary>A calendar day, without a time; in JSON "2026-12-30". Null when the Card has none.</summary>
    public DateOnly? DueDate { get; set; }
}

namespace TaskBoard.Contracts.Cards;

public sealed partial record CardSummary
{
    public DateOnly? DueDate { get; set; }
}

public sealed partial record CardFields
{
    public DateOnly? DueDate { get; set; }
}

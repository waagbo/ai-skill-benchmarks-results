namespace TaskBoard.Server.Features.Cards;

public static class CardSections
{
    public static readonly IReadOnlyList<ICardSection> All =
    [
        new TextSection(),
        new ListSection(),
        new DueDateSection(),
        new LabelsSection(),
        new ChecklistSection(),
        new AssigneesSection(),
    ];
}

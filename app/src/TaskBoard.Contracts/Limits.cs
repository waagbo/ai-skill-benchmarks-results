namespace TaskBoard.Contracts;

/// <summary>Field length limits from the spec.</summary>
public static class Limits
{
    public const int BoardName = 100;
    public const int ListName = 100;
    public const int CardTitle = 200;
    public const int CardDescription = 10_000;
    public const int ChecklistItem = 200;
    public const int ItemsPerChecklist = 200;
    public const int LabelName = 30;
    public const int PersonName = 100;
}

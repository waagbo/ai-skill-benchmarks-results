namespace TaskBoard.Shared;

/// <summary>Maximum lengths of text fields. The database columns have the same limits.</summary>
public static class FieldLimits
{
    public const int DisplayName = 100;
    public const int BoardName = 100;
    public const int ListName = 100;
    public const int LabelName = 50;
    public const int CardTitle = 200;
    public const int CardDescription = 10_000;
    public const int ChecklistItemText = 200;
}

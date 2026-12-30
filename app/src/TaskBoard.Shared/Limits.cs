namespace TaskBoard.Shared;

/// <summary>The longest text each field takes.</summary>
public static class Limits
{
    public const int BoardName = 100;
    public const int ListName = 100;
    public const int LabelName = 50;
    public const int CardTitle = 200;
    public const int Description = 10_000;
    public const int ChecklistItem = 200;
    public const int Comment = 2_000;
}

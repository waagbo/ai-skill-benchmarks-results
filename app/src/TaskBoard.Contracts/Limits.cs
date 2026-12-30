namespace TaskBoard.Contracts;

/// <summary>Input limits, enforced by the server and mirrored by the inputs in the client.</summary>
public static class Limits
{
    public const int BoardName = 100;
    public const int ListName = 100;
    public const int LabelName = 50;
    public const int CardTitle = 200;
    public const int CardDescription = 10_000;
    public const int ChecklistItemText = 200;
    public const int ChecklistItems = 100;
}

namespace TaskBoard.Domain;

/// <summary>Maximum lengths, shared by the database schema, server validation and client fields.</summary>
public static class Limits
{
    public const int UserName = 100;
    public const int BoardName = 100;
    public const int ListName = 100;
    public const int LabelName = 50;
    public const int CardTitle = 200;
    public const int CardDescription = 10_000;
    public const int ChecklistItemText = 200;
}

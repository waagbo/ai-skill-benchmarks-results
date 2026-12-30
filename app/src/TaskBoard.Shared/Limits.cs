namespace TaskBoard.Shared;

/// <summary>Maximum lengths and counts. The server enforces them; the client uses them on its inputs.</summary>
public static class Limits
{
    public const int Email = 254;
    public const int Password = 128;
    public const int BoardName = 100;
    public const int ListName = 100;
    public const int CardTitle = 200;
    public const int Description = 10_000;
    public const int ChecklistText = 500;
    public const int ChecklistItems = 100;
    public const int LabelName = 40;

    // These keep one board small enough to read in one request.
    public const int ListsPerBoard = 50;
    public const int CardsPerBoard = 1000;
    public const int LabelsPerBoard = 50;
}

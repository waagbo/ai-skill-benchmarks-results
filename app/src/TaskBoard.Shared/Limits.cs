namespace TaskBoard.Shared;

/// <summary>Length limits shared by the input fields, the API and the database.</summary>
public static class Limits
{
    public const int BoardName = 100;
    public const int ListName = 100;
    public const int CardTitle = 200;
    public const int Description = 10_000;
    public const int ChecklistText = 200;
    public const int ChecklistItems = 100;
    public const int LabelName = 40;
    public const int Email = 256;
    public const int DisplayName = 100;
}

/// <summary>Header that every state-changing API request must carry. A cross-site form cannot set it.</summary>
public static class CsrfHeader
{
    public const string Name = "X-TaskBoard-Request";
    public const string Value = "1";
}

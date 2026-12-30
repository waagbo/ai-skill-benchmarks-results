namespace TaskBoard.Shared;

public static class Limits
{
    public const int Email = 256;
    public const int PersonName = 100;
    public const int BoardName = 100;
    public const int ListName = 100;
    public const int CardTitle = 200;
    public const int CardDescription = 10_000;
    public const int ChecklistText = 200;
    public const int ChecklistItems = 100;
    public const int LabelName = 40;
    public const int LabelsPerBoard = 30;
}

public static class ApiHeaders
{
    /// <summary>
    /// Required on every request that changes something. Another site cannot set it without a CORS
    /// preflight, which the server never approves.
    /// </summary>
    public const string Client = "X-TaskBoard-Client";
}

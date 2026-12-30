namespace TaskBoard.Client.State;

public static class Progress
{
    public static string Text(int done, int total) => $"{done} of {total}";

    public static bool IsComplete(int done, int total) => total > 0 && done == total;
}

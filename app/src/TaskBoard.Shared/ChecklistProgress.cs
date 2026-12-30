namespace TaskBoard.Shared;

public record ChecklistProgress(int Done, int Total)
{
    public bool Complete => Total > 0 && Done == Total;

    public int Percent => Total == 0 ? 0 : (int)Math.Round(100.0 * Done / Total);

    public string Text => $"{Done} of {Total}";

    public static ChecklistProgress Of(IReadOnlyCollection<bool> ticked) => new(ticked.Count(done => done), ticked.Count);
}

using System.Text.Json.Serialization;

namespace TaskBoard.Shared.Rules;

/// <summary>How far the checklist of a card is.</summary>
public sealed record ChecklistProgress(int Done, int Total)
{
    [JsonIgnore]
    public bool IsFinished => Done == Total;

    /// <summary>The progress of a checklist with these ticks, or null for a card without items.</summary>
    public static ChecklistProgress? Of(IReadOnlyCollection<bool> ticked) =>
        ticked.Count == 0 ? null : new(ticked.Count(done => done), ticked.Count);

    public override string ToString() => $"{Done} of {Total}";
}

using TaskBoard.Contracts;

namespace TaskBoard.Client.Features.Labels;

public static class CardLabelViews
{
    /// <summary>A Card's Labels, in the order they were put on.</summary>
    public static IReadOnlyList<LabelView> LabelsOf(this BoardView board, CardData card)
    {
        var labels = board.Labels.ToDictionary(label => label.Id);
        return [.. card.LabelIds.Where(labels.ContainsKey).Select(id => labels[id])];
    }
}

namespace TaskBoard.Web.Features.Labels;

/// <summary>A Label put on a Card. Taking it off removes this.</summary>
public sealed class CardLabel
{
    public Guid CardId { get; set; }

    public Guid LabelId { get; set; }

    /// <summary>Keeps the order the Card's Labels were put on: the lower, the earlier.</summary>
    public int Position { get; set; }
}

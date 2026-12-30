namespace TaskBoard.Contracts;

public sealed partial record CardData
{
    /// <summary>The Card's Labels, in the order they were put on. Names and colours are in the Board's.</summary>
    public List<Guid> LabelIds { get; set; } = [];
}

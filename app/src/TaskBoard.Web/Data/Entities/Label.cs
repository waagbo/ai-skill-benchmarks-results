using TaskBoard.Domain;

namespace TaskBoard.Web.Data.Entities;

public sealed class Label
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public required string Name { get; set; }
    public LabelColour Colour { get; set; }

    public List<Card> Cards { get; } = [];
}

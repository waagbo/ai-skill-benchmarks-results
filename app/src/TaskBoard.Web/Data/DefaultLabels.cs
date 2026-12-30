using TaskBoard.Shared;

namespace TaskBoard.Web.Data;

/// <summary>The five labels from the design that every new board starts with.</summary>
internal static class DefaultLabels
{
    public static List<Label> Create()
    {
        (string Name, LabelColor Color)[] labels =
        [
            ("Content", LabelColor.Purple),
            ("Design", LabelColor.Amber),
            ("Development", LabelColor.Blue),
            ("Marketing", LabelColor.Pink),
            ("Research", LabelColor.Teal),
        ];

        return labels.Select((label, position) =>
        {
            var created = new Label { Id = Guid.CreateVersion7(), Name = label.Name, Color = label.Color, Position = position };
            created.Rename(label.Name);
            return created;
        }).ToList();
    }
}

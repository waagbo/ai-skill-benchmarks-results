using TaskBoard.Shared;

namespace TaskBoard.Server.Data;

public static class NewBoard
{
    public static Board Create(string name, Guid ownerId)
    {
        var board = new Board { Name = name, OwnerId = ownerId };
        board.Members.Add(new BoardMember { UserId = ownerId });
        board.Labels.AddRange(DefaultLabels.All.Select(label => new Label
        {
            Name = label.Name,
            NormalizedName = label.Name.ToUpperInvariant(),
            Color = label.Color,
        }));
        return board;
    }
}

using TaskBoard.Domain;
using TaskBoard.Web.Data.Entities;

namespace TaskBoard.Web.Data;

internal static class NewBoard
{
    /// <summary>A Board as it starts out: its creator as Owner, no Lists and the reference Labels.</summary>
    public static Board Create(string name, string ownerId)
    {
        var board = new Board { Name = name };
        board.Members.Add(new Membership { UserId = ownerId, Role = BoardRole.Owner });
        board.Labels.AddRange(ReferenceLabels.All.Select(l => new Label { Name = l.Name, Colour = l.Colour }));
        return board;
    }
}

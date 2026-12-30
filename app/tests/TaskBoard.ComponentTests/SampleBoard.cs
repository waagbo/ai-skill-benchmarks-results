using TaskBoard.Shared;

namespace TaskBoard.ComponentTests;

/// <summary>A small board. Today is 28 December 2026.</summary>
public static class Sample
{
    public static readonly Guid BoardId = Guid.Parse("00000000-0000-0000-0000-0000000000b0");
    public static readonly string Url = $"api/boards/{BoardId}";

    public static readonly MemberDto Alice =
        new(Guid.Parse("00000000-0000-0000-0000-0000000000a1"), "Alice Berg", "alice@example.test", 0, BoardRole.Owner);

    public static readonly MemberDto Bob =
        new(Guid.Parse("00000000-0000-0000-0000-0000000000a2"), "Bob Lind", "bob@example.test", 1, BoardRole.Editor);

    public static readonly LabelDto Content =
        new(Guid.Parse("00000000-0000-0000-0000-0000000000c1"), "Content", LabelColor.Purple);

    public static readonly LabelDto Development =
        new(Guid.Parse("00000000-0000-0000-0000-0000000000c2"), "Development", LabelColor.Blue);

    public static readonly Guid Backlog = Guid.Parse("00000000-0000-0000-0000-000000000011");
    public static readonly Guid Doing = Guid.Parse("00000000-0000-0000-0000-000000000012");
    public static readonly Guid Done = Guid.Parse("00000000-0000-0000-0000-000000000013");

    public static readonly CardDto Redirects = Card("Write the redirect map", labels: [Content]) with
    {
        Description = "Old addresses to new ones",
    };

    public static readonly CardDto Quotes = Card("Collect customer quotes");

    public static readonly CardDto Blog = Card("Move the blog", labels: [Development, Content]) with
    {
        Due = new DateOnly(2026, 12, 27),
        ChecklistDone = 6,
        ChecklistTotal = 9,
        AssigneeIds = [Alice.Id, Bob.Id],
    };

    public static readonly CardDto Staging = Card("Set up staging", labels: [Development]) with
    {
        Due = new DateOnly(2026, 12, 28),
        ChecklistDone = 3,
        ChecklistTotal = 3,
        AssigneeIds = [Bob.Id],
    };

    public static CardDto Card(string title, LabelDto[]? labels = null) =>
        new(Guid.NewGuid(), title, "", null, 0, 0, [.. (labels ?? []).Select(l => l.Id)], [], 0);

    public static BoardDto Board(params ListDto[] lists) => new(
        BoardId, "Website relaunch", BoardRole.Owner, [Alice, Bob], [Content, Development], lists);

    public static BoardDto Default() => Board(
        new(Backlog, "Backlog", [Redirects, Quotes]),
        new(Doing, "In progress", [Blog]),
        new(Done, "Done", [Staging]));
}

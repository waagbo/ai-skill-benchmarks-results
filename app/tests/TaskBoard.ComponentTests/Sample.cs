using Bunit;
using TaskBoard.Client.Pages;
using TaskBoard.Shared;

namespace TaskBoard.ComponentTests;

/// <summary>A small board with the variety the screen has to show.</summary>
public sealed class Sample
{
    public Guid Id { get; } = Guid.NewGuid();

    public MemberDto Alice { get; } = new(Guid.NewGuid(), "Alice Berg", true);

    public MemberDto Bob { get; } = new(Guid.NewGuid(), "Bob Lind", false);

    public LabelDto Design { get; } = new(Guid.NewGuid(), "Design", LabelColor.Orange);

    public LabelDto Content { get; } = new(Guid.NewGuid(), "Content", LabelColor.Purple);

    public static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

    public CardDto Pricing { get; private set; } = null!;

    public CardDto Blog { get; private set; } = null!;

    public CardDto Redirects { get; private set; } = null!;

    public ListDto Backlog { get; private set; } = null!;

    public ListDto Done { get; private set; } = null!;

    public Sample()
    {
        Pricing = new CardDto(Guid.NewGuid(), "Design the pricing page", "Three plans side by side.", Today.AddDays(2),
            [Design.Id], [Alice.Id], [new(Guid.NewGuid(), "Compare layouts", true), new(Guid.NewGuid(), "Review with sales", false)], 3);
        Blog = new CardDto(Guid.NewGuid(), "Move the blog", "", Today.AddDays(-1),
            [Content.Id], [Alice.Id, Bob.Id], [new(Guid.NewGuid(), "Export", true)], 0);
        Redirects = new CardDto(Guid.NewGuid(), "Write the redirect map", "Old pricing addresses.", null, [], [], [], 0);
        Backlog = new ListDto(Guid.NewGuid(), "Backlog", [Pricing, Blog, Redirects]);
        Done = new ListDto(Guid.NewGuid(), "Done", []);
    }

    public BoardDto Board(bool owner = true, params ListDto[] lists) =>
        new(Id, "Website relaunch", owner, [Alice, Bob], [Content, Design], lists.Length == 0 ? [Backlog, Done] : [.. lists]);

    public string Url => $"api/boards/{Id}";

    public string Read => $"GET /api/boards/{Id}";

    public string Call(string method, string path) => $"{method} /api/boards/{Id}/{path}";
}

public abstract class BoardTest : ScreenTest
{
    protected Sample Sample { get; } = new();

    protected IRenderedComponent<BoardPage> Open(BoardDto? board = null)
    {
        Server.Answers(Sample.Read, board ?? Sample.Board());
        var screen = Render<BoardPage>(p => p.Add(x => x.Id, Sample.Id.ToString()));
        screen.WaitForAssertion(() => Assert.False(screen.Has(".spinner")));
        return screen;
    }

    protected static AngleSharp.Dom.IElement CardElement(IRenderedComponent<BoardPage> screen, string title) =>
        screen.Find($"[data-testid='card'][data-card-title='{title}']");

    protected static AngleSharp.Dom.IElement ListElement(IRenderedComponent<BoardPage> screen, string name) =>
        screen.Find($"[data-testid='list'][data-list-name='{name}']");

    /// <summary>"Backlog 2: A, B | Done 0:" says what the screen shows.</summary>
    protected static string Picture(IRenderedComponent<BoardPage> screen) =>
        string.Join(" | ", screen.FindAll("[data-testid='list']").Select(list =>
            $"{list.GetAttribute("data-list-name")} {list.QuerySelector(".count")!.TextContent}: {string.Join(", ", list.QuerySelectorAll("[data-testid='card']").Select(c => c.GetAttribute("data-card-title")))}".TrimEnd()));
}

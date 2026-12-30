using Microsoft.EntityFrameworkCore;

namespace TaskBoard.Server.Data.Seed;

/// <summary>
/// The Cards of <c>TASK.md</c>. Later steps find them by title and add what else the table gives them.
/// </summary>
public sealed class CardSeed : ISeedStep
{
    public const string RedirectMap = "Write the redirect map";
    public const string AnalyticsTool = "Choose an analytics tool";
    public const string CustomerQuotes = "Collect customer quotes";
    public const string PricingPage = "Design the pricing page";
    public const string BlogMove = "Move the blog to the new CMS";
    public const string AccessibilityAudit = "Accessibility audit";
    public const string ContactForm = "Contact form with spam filter";
    public const string StagingEnvironment = "Set up the staging environment";

    public int Order => 400;

    public async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var board = await db.Boards.SingleAsync(b => b.Name == BoardSeed.WebsiteRelaunch);
        var lists = await db.ListsOf(board.Id).ToDictionaryAsync(l => l.Name, l => l.Id);

        Add(ListSeed.Backlog, RedirectMap, AnalyticsTool, CustomerQuotes);
        Add(ListSeed.InProgress, PricingPage, BlogMove);
        Add(ListSeed.Review, AccessibilityAudit, ContactForm);
        Add(ListSeed.Done, StagingEnvironment);

        void Add(string list, params string[] titles) =>
            db.Cards.AddRange(titles.Select((title, position) => new Card
            {
                ListId = lists[list],
                Title = title,
                Description = title == PricingPage
                    ? "Show the three plans side by side, with the yearly price first.\n"
                        + "The comparison table goes below the plans."
                    : "",
                Position = position,
            }));
    }
}

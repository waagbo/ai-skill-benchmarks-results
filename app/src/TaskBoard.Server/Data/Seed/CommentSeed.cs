using Microsoft.EntityFrameworkCore;

namespace TaskBoard.Server.Data.Seed;

/// <summary>The Comments of <c>FOLLOW-UP.md</c>. Only an empty database gets them.</summary>
public sealed class CommentSeed : ISeedStep
{
    public int Order => 500;

    public async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var board = await db.Boards.SingleAsync(b => b.Name == BoardSeed.WebsiteRelaunch);
        var card = await db.CardsOf(board.Id).SingleAsync(c => c.Title == CardSeed.PricingPage);
        var alice = await db.Users.SingleAsync(u => u.Email == UserSeed.Alice);
        var bob = await db.Users.SingleAsync(u => u.Email == UserSeed.Bob);
        var now = DateTimeOffset.UtcNow;

        db.Comments.AddRange(
            new Comment
            {
                CardId = card.Id,
                AuthorId = bob.Id,
                Text = "The yearly price is missing in the third plan.",
                WrittenAt = now.AddHours(-2),
            },
            new Comment
            {
                CardId = card.Id,
                AuthorId = alice.Id,
                Text = "Added. Can you check the wording?",
                WrittenAt = now.AddHours(-1),
            });
    }
}

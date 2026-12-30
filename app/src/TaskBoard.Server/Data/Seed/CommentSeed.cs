using Microsoft.EntityFrameworkCore;

namespace TaskBoard.Server.Data.Seed;

/// <summary>The Comments of <c>FOLLOW-UP.md</c>.</summary>
public sealed class CommentSeed : ISeedStep
{
    public int Order => 500;

    public async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var card = await db.Cards.SingleAsync(c => c.Title == CardSeed.PricingPage);
        var now = DateTimeOffset.UtcNow;

        await AddAsync(UserSeed.Bob, now.AddHours(-2), "The yearly price is missing in the third plan.");
        await AddAsync(UserSeed.Alice, now.AddHours(-1), "Added. Can you check the wording?");

        async Task AddAsync(string email, DateTimeOffset written, string text) =>
            db.Comments.Add(new Comment
            {
                CardId = card.Id,
                Author = await db.Users.SingleAsync(u => u.Email == email),
                Text = text,
                WrittenAt = written,
            });
    }
}

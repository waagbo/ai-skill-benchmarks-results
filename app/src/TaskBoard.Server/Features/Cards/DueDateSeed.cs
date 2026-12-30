using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Features.Cards;

/// <summary>The Due dates of TASK.md, counted from the day of seeding. Runs after the Board is seeded.</summary>
public static class DueDateSeed
{
    public static async Task RunAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var today = DateOnly.FromDateTime(DateTime.Today);

        await Due("Choose an analytics tool", 14);
        await Due("Design the pricing page", 2);
        await Due("Move the blog to the new CMS", -1);
        await Due("Accessibility audit", 1);
        await db.SaveChangesAsync();

        async Task Due(string title, int days) =>
            (await db.Set<Card>().SingleAsync(c => c.Title == title)).DueDate = today.AddDays(days);
    }
}

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace TaskBoard.Server.Data;

/// <summary>Sample data for the Development environment. Only runs on an empty database.</summary>
public static class Seeder
{
    private const string Password = "Passw0rd!";

    public static async Task SeedAsync(AppDbContext db, UserManager<AppUser> users)
    {
        if (await db.Users.AnyAsync())
        {
            return;
        }

        // All or nothing, so that an interrupted first start is seeded again on the next one.
        await using var transaction = await db.Database.BeginTransactionAsync();

        var alice = await CreateUserAsync(users, "alice@example.test", "Alice Berg");
        var bob = await CreateUserAsync(users, "bob@example.test", "Bob Lind");
        await CreateUserAsync(users, "carol@example.test", "Carol Dahl");

        var labels = DefaultLabels.Create();
        var today = DateOnly.FromDateTime(DateTime.Now);

        Card NewCard(string title, string[] labelNames, int? due = null, (int Done, int Total)? checklist = null,
            AppUser[]? assigned = null, string description = "", string[]? items = null) => new()
        {
            Title = title,
            Description = description,
            DueDate = due is { } days ? today.AddDays(days) : null,
            Labels = [.. labelNames.Select((name, i) => new CardLabel { LabelId = labels.Single(l => l.Name == name).Id, Position = i })],
            Assignees = [.. (assigned ?? []).Select(u => new CardAssignee { UserId = u.Id })],
            Checklist = [.. Enumerable.Range(0, checklist?.Total ?? 0).Select(i => new ChecklistItem
            {
                Text = items?[i] ?? $"Step {i + 1}",
                Done = i < checklist!.Value.Done,
                Position = i,
            })],
        };

        // Label ids are needed before the cards can refer to them.
        foreach (var label in labels)
        {
            label.Id = Guid.CreateVersion7();
        }

        BoardList NewList(string name, int position, params Card[] cards)
        {
            for (var i = 0; i < cards.Length; i++)
            {
                cards[i].Position = i;
            }

            return new() { Name = name, Position = position, Cards = [.. cards] };
        }

        db.Boards.Add(new Board
        {
            Name = "Website relaunch",
            CreatedAt = DateTimeOffset.UtcNow,
            Members = [new() { UserId = alice.Id, IsOwner = true }, new() { UserId = bob.Id }],
            Labels = labels,
            Lists =
            [
                NewList("Backlog", 0,
                    NewCard("Write the redirect map", ["Content"]),
                    NewCard("Choose an analytics tool", ["Research"], due: 14, assigned: [bob]),
                    NewCard("Collect customer quotes", ["Content", "Marketing"], checklist: (0, 4))),
                NewList("In progress", 1,
                    NewCard("Design the pricing page", ["Design"], due: 2, checklist: (3, 5), assigned: [alice],
                        description: "Show the three plans side by side, with the yearly price first.\nThe comparison table goes below the plans.",
                        items: ["Compare three layouts", "Agree on the plan names", "Draw the desktop version", "Draw the tablet version", "Review with sales"]),
                    NewCard("Move the blog to the new CMS", ["Development", "Content"], due: -1, checklist: (6, 9), assigned: [alice, bob])),
                NewList("Review", 2,
                    NewCard("Accessibility audit", ["Design", "Research"], due: 1, checklist: (4, 4), assigned: [bob]),
                    NewCard("Contact form with spam filter", ["Development"], assigned: [alice])),
                NewList("Done", 3,
                    NewCard("Set up the staging environment", ["Development"], checklist: (3, 3), assigned: [bob])),
            ],
        });

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private static async Task<AppUser> CreateUserAsync(UserManager<AppUser> users, string email, string name)
    {
        var user = new AppUser { UserName = email, Email = email, DisplayName = name, EmailConfirmed = true };
        var result = await users.CreateAsync(user, Password);
        return result.Succeeded
            ? user
            : throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}

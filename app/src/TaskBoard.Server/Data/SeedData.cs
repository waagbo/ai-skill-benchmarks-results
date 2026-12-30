using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.Server.Data;

/// <summary>The data of TASK.md. Only Development uses it, because its password is public.</summary>
public sealed class SeedData(AppDbContext db, UserManager<User> users, TimeProvider clock)
{
    public const string Password = "Passw0rd!";

    public async Task SeedIfEmpty(CancellationToken cancellationToken)
    {
        if (await db.Users.AnyAsync(cancellationToken))
        {
            return;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var alice = await AddUser("alice@example.test", "Alice Berg");
        var bob = await AddUser("bob@example.test", "Bob Lind");
        await AddUser("carol@example.test", "Carol Dahl");

        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

        var board = new Board { Id = Guid.CreateVersion7(), Name = "Website relaunch", OwnerId = alice.Id };
        board.Members.Add(new Membership { UserId = alice.Id });
        board.Members.Add(new Membership { UserId = bob.Id });

        Label NewLabel(string name, LabelColor color)
        {
            var label = new Label { Id = Guid.CreateVersion7(), Name = name, Key = Label.KeyOf(name), Color = color };
            board.Labels.Add(label);
            return label;
        }

        var content = NewLabel("Content", LabelColor.Purple);
        var design = NewLabel("Design", LabelColor.Amber);
        var development = NewLabel("Development", LabelColor.Blue);
        var marketing = NewLabel("Marketing", LabelColor.Pink);
        var research = NewLabel("Research", LabelColor.Teal);

        BoardList NewList(string name)
        {
            var list = new BoardList { Id = Guid.CreateVersion7(), Name = name, Position = board.Lists.Count };
            board.Lists.Add(list);
            return list;
        }

        Card NewCard(BoardList list, string title, Label[] labels, int? dueIn = null, User[]? assigned = null, string[]? items = null, int done = 0)
        {
            var card = new Card
            {
                Id = Guid.CreateVersion7(),
                BoardId = board.Id,
                Title = title,
                DueDate = dueIn is { } days ? today.AddDays(days) : null,
                Position = list.Cards.Count,
            };
            card.Labels.AddRange(labels.Select((l, i) => new CardLabel { LabelId = l.Id, Position = i }));
            card.Assignees.AddRange((assigned ?? []).Select((u, i) => new CardAssignee { UserId = u.Id, Position = i }));
            card.Checklist.AddRange((items ?? []).Select((text, i) =>
                new ChecklistItem { Id = Guid.CreateVersion7(), Text = text, Done = i < done, Position = i }));
            list.Cards.Add(card);
            return card;
        }

        var backlog = NewList("Backlog");
        var inProgress = NewList("In progress");
        var review = NewList("Review");
        var finished = NewList("Done");

        NewCard(backlog, "Write the redirect map", [content]);
        NewCard(backlog, "Choose an analytics tool", [research], dueIn: 14, assigned: [bob]);
        NewCard(backlog, "Collect customer quotes", [content, marketing], items:
            ["Pick five customers", "Send the questions", "Edit the answers", "Ask for permission to publish"]);

        var pricing = NewCard(inProgress, "Design the pricing page", [design], dueIn: 2, assigned: [alice], done: 3, items:
            ["Compare three layouts", "Agree on the plan names", "Draw the desktop version", "Draw the tablet version", "Review with sales"]);
        pricing.Description = "Show the three plans side by side, with the yearly price first.\nThe comparison table goes below the plans.";
        NewCard(inProgress, "Move the blog to the new CMS", [development, content], dueIn: -1, assigned: [alice, bob], done: 6, items:
            ["Export the posts", "Import the posts", "Move the images", "Set up the categories", "Set up the authors",
             "Check the links", "Redirect old addresses", "Test the feed", "Switch the menu"]);

        NewCard(review, "Accessibility audit", [design, research], dueIn: 1, assigned: [bob], done: 4, items:
            ["Check contrast", "Check keyboard use", "Check with a screen reader", "Write the findings"]);
        NewCard(review, "Contact form with spam filter", [development], assigned: [alice]);

        NewCard(finished, "Set up the staging environment", [development], assigned: [bob], done: 3, items:
            ["Order the server", "Install the CMS", "Protect with a password"]);

        db.Boards.Add(board);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<User> AddUser(string email, string name)
    {
        var user = new User { Id = Guid.CreateVersion7(), UserName = email, Email = email, Name = name };
        var result = await users.CreateAsync(user, Password);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        return user;
    }
}

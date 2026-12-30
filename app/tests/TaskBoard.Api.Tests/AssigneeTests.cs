using System.Net;
using TaskBoard.Contracts;

namespace TaskBoard.Api.Tests;

public sealed class AssigneeTests(AppFactory app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Website_relaunch_is_seeded_with_its_Assignees()
    {
        var client = await app.SignedInClientAsync("bob@example.test");
        var seeded = Assert.Single(await client.ListBoardsAsync(), board => board.Name == "Website relaunch");

        var view = await client.GetBoardAsync(seeded.Id);

        var names = view.Members.ToDictionary(member => member.UserId, member => member.Name);
        Assert.Equal(
            new Dictionary<string, string>
            {
                ["Write the redirect map"] = "",
                ["Choose an analytics tool"] = "Bob Lind",
                ["Collect customer quotes"] = "",
                ["Design the pricing page"] = "Alice Berg",
                ["Move the blog to the new CMS"] = "Alice Berg, Bob Lind",
                ["Accessibility audit"] = "Bob Lind",
                ["Contact form with spam filter"] = "Alice Berg",
                ["Set up the staging environment"] = "Bob Lind",
            },
            view.Cards.ToDictionary(
                card => card.Title, card => string.Join(", ", card.AssigneeIds.Select(id => names[id]))));
    }

    [Fact]
    public async Task A_Member_assigns_Members_to_a_Card_and_unassigns_them()
    {
        var team = await NewTeamAsync();
        var card = await team.Member.AddCardAsync(team.Board, team.List, "Card");
        Assert.Empty(card.AssigneeIds);

        var assigned = await team.Member.PutCardAsync(team.Board, card with { AssigneeIds = [team.MemberId, team.OwnerId] });

        Assert.Equal(HttpStatusCode.NoContent, assigned.StatusCode);
        var read = await team.Member.GetCardAsync(team.Board, card.Id);
        // By name: Mia Member, then Olga Owner.
        Assert.Equal([team.MemberId, team.OwnerId], read.AssigneeIds);
        Assert.Equal(
            [team.MemberId, team.OwnerId],
            Assert.Single((await team.Owner.GetBoardAsync(team.Board)).Cards).AssigneeIds);

        var unassigned = await team.Member.PutCardAsync(team.Board, read with { AssigneeIds = [team.OwnerId] });

        Assert.Equal(HttpStatusCode.NoContent, unassigned.StatusCode);
        Assert.Equal([team.OwnerId], (await team.Member.GetCardAsync(team.Board, card.Id)).AssigneeIds);
    }

    [Fact]
    public async Task Assigning_anyone_who_is_not_a_Member_of_the_Board_is_refused_and_changes_nothing()
    {
        var team = await NewTeamAsync();
        var card = await team.Owner.AddCardAsync(team.Board, team.List, "Card");
        // A Member of another Board only, and nobody at all.
        var elsewhere = await NewTeamAsync();

        foreach (var stranger in new[] { elsewhere.MemberId, Guid.NewGuid() })
        {
            var response = await team.Owner.PutCardAsync(
                team.Board, card with { Title = "Changed", AssigneeIds = [team.MemberId, stranger] });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("Only Members of the Board can be assigned to a Card.", await response.DetailAsync());
        }

        var read = await team.Owner.GetCardAsync(team.Board, card.Id);
        Assert.Equal(("Card", card.Version), (read.Title, read.Version));
        Assert.Empty(read.AssigneeIds);
    }

    [Fact]
    public async Task Removing_a_Member_unassigns_them_from_the_Boards_Cards_and_raises_those_versions()
    {
        var team = await NewTeamAsync();
        var shared = await AddAssignedCardAsync(team, "Shared", team.OwnerId, team.MemberId);
        var theirs = await AddAssignedCardAsync(team, "Theirs", team.MemberId);
        var others = await AddAssignedCardAsync(team, "Others", team.OwnerId);
        // Their work on another Board stays.
        var other = (await team.Owner.CreateBoardWithListsAsync("To do"));
        await team.Owner.AddMemberAsync(other.Board, team.MemberEmail);
        var elsewhere = await AddAssignedCardAsync(
            team with { Board = other.Board, List = other.Lists[0].Id }, "Elsewhere", team.MemberId);

        var removed = await team.Owner.DeleteMemberAsync(team.Board, team.MemberId);

        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        var cards = (await team.Owner.GetBoardAsync(team.Board)).Cards.ToDictionary(card => card.Title);
        Assert.Equal([team.OwnerId], cards["Shared"].AssigneeIds);
        Assert.Empty(cards["Theirs"].AssigneeIds);
        Assert.Equal([team.OwnerId], cards["Others"].AssigneeIds);
        Assert.Equal(
            (shared.Version + 1, theirs.Version + 1, others.Version),
            (cards["Shared"].Version, cards["Theirs"].Version, cards["Others"].Version));
        var kept = await team.Owner.GetCardAsync(other.Board, elsewhere.Id);
        Assert.Equal([team.MemberId], kept.AssigneeIds);
        Assert.Equal(elsewhere.Version, kept.Version);
        // A dialog opened before the removal can't put them back.
        Assert.Equal(HttpStatusCode.Conflict, (await team.Owner.PutCardAsync(team.Board, shared)).StatusCode);
    }

    [Fact]
    public async Task Removing_a_Member_unassigns_them_from_Archived_cards_of_removed_Lists_too()
    {
        var team = await NewTeamAsync();
        var card = await AddAssignedCardAsync(team, "Old work", team.OwnerId, team.MemberId);
        var next = await team.Owner.AddListAsync(team.Board, "Next");
        (await team.Owner.ArchiveCardAsync(team.Board, card.Id)).EnsureSuccessStatusCode();
        (await team.Owner.DeleteListAsync(team.Board, team.List)).EnsureSuccessStatusCode();

        (await team.Owner.DeleteMemberAsync(team.Board, team.MemberId)).EnsureSuccessStatusCode();
        (await team.Owner.RestoreCardAsync(team.Board, card.Id, next.Id)).EnsureSuccessStatusCode();

        var restored = await team.Owner.GetCardAsync(team.Board, card.Id);
        Assert.Equal([team.OwnerId], restored.AssigneeIds);
        // Raised by archiving, by the removal and by restoring.
        Assert.Equal(card.Version + 3, restored.Version);
    }

    [Fact]
    public async Task Assigning_while_the_Member_is_being_removed_never_leaves_them_assigned()
    {
        var team = await NewTeamAsync();
        var cards = new List<CardData>();
        foreach (var number in Enumerable.Range(1, 30))
        {
            cards.Add(await team.Owner.AddCardAsync(team.Board, team.List, $"Card {number}"));
        }

        // The removal is sent in the thick of the saves.
        var saves = cards.Take(10)
            .Select(card => team.Owner.PutCardAsync(team.Board, card with { AssigneeIds = [team.MemberId] }))
            .ToList();
        var removal = team.Owner.DeleteMemberAsync(team.Board, team.MemberId);
        saves.AddRange(cards.Skip(10)
            .Select(card => team.Owner.PutCardAsync(team.Board, card with { AssigneeIds = [team.MemberId] })));
        var responses = await Task.WhenAll(saves);

        Assert.Equal(HttpStatusCode.NoContent, (await removal).StatusCode);
        Assert.All(responses, response =>
            Assert.Contains(response.StatusCode, new[] { HttpStatusCode.NoContent, HttpStatusCode.BadRequest }));
        Assert.All((await team.Owner.GetBoardAsync(team.Board)).Cards, card => Assert.Empty(card.AssigneeIds));
    }

    /// <summary>A new Card with these Assignees, as it reads afterwards.</summary>
    private static async Task<CardData> AddAssignedCardAsync(Team team, string title, params Guid[] assignees)
    {
        var card = await team.Owner.AddCardAsync(team.Board, team.List, title);
        var saved = await team.Owner.PutCardAsync(team.Board, card with { AssigneeIds = assignees });
        saved.EnsureSuccessStatusCode();
        return await team.Owner.GetCardAsync(team.Board, card.Id);
    }

    /// <summary>A Board with one List, its Owner "Olga Owner" and a further Member "Mia Member", both signed in.</summary>
    private async Task<Team> NewTeamAsync()
    {
        var owner = await app.SignedInClientAsync(await app.CreateUserAsync("Olga Owner"));
        var (board, lists) = await owner.CreateBoardWithListsAsync("To do");
        var email = await app.CreateUserAsync("Mia Member");
        var added = await owner.AddMemberAsync(board, email);
        var ownerId = (await owner.GetBoardAsync(board)).Members[0].UserId;
        return new Team(board, lists[0].Id, owner, ownerId, await app.SignedInClientAsync(email), added.UserId, email);
    }

    private sealed record Team(
        Guid Board, Guid List, HttpClient Owner, Guid OwnerId, HttpClient Member, Guid MemberId, string MemberEmail);
}

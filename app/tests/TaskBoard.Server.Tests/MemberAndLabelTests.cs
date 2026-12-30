using System.Net;
using TaskBoard.Shared;

namespace TaskBoard.Server.Tests;

public class MemberAndLabelTests(Postgres postgres)
{
    [Fact]
    public async Task The_owner_adds_a_member_by_email_ignoring_case()
    {
        await using var s = await Seeded.Start(postgres);

        await s.Alice.Post($"{s.Url}/members", new AddMemberRequest("  CAROL@Example.Test ")).Read<object>();

        Assert.Equal(["Alice Berg", "Bob Lind", "Carol Dahl"], (await s.Board()).Members.Select(m => m.Name));
        await (await s.App.SignedIn("carol")).Get(s.Url).Read<BoardDto>();
    }

    [Fact]
    public async Task An_unknown_address_and_a_member_already_on_the_board_are_told_apart()
    {
        await using var s = await Seeded.Start(postgres);

        var unknown = await s.Alice.Post($"{s.Url}/members", new AddMemberRequest("dan@example.test")).Refused(HttpStatusCode.NotFound);
        var already = await s.Alice.Post($"{s.Url}/members", new AddMemberRequest("Bob@example.test")).Refused(HttpStatusCode.Conflict);

        Assert.Contains("No user has this email address", unknown);
        Assert.Contains("already a member", already);
    }

    [Fact]
    public async Task An_address_the_database_cannot_hold_is_simply_unknown()
    {
        await using var s = await Seeded.Start(postgres);

        await s.Alice.Post($"{s.Url}/members", new AddMemberRequest("bo\0b@example.test")).Refused(HttpStatusCode.NotFound);
        await s.App.NewBrowser().SignIn("alice\0@example.test", "Passw0rd!").Refused(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Only_the_owner_adds_and_removes_members_and_the_owner_stays()
    {
        await using var s = await Seeded.Start(postgres);
        var bob = await s.App.SignedIn("bob");
        var alice = await s.Member("Alice Berg");

        await bob.Post($"{s.Url}/members", new AddMemberRequest("carol@example.test")).Refused(HttpStatusCode.Forbidden);
        await bob.Delete($"{s.Url}/members/{alice}").Refused(HttpStatusCode.Forbidden);
        await s.Alice.Delete($"{s.Url}/members/{alice}").Refused(HttpStatusCode.Conflict);

        Assert.Equal(2, (await s.Board()).Members.Count);
    }

    [Fact]
    public async Task Removing_a_member_unassigns_them_from_every_card_also_the_archived_ones()
    {
        await using var s = await Seeded.Start(postgres);
        var bob = await s.Member("Bob Lind");
        var archived = await s.Open("Choose an analytics tool");
        await s.Alice.Delete($"{s.Url}/cards/{archived.Id}").Read<object>();
        var open = await s.Open("Accessibility audit");
        var bobs = await s.App.SignedIn("bob");

        await s.Alice.Delete($"{s.Url}/members/{bob}").Read<object>();
        await s.Alice.Post($"{s.Url}/cards/{archived.Id}/restore").Read<object>();

        Assert.All((await s.Board()).Lists.SelectMany(l => l.Cards), c => Assert.DoesNotContain(bob, c.AssigneeIds));
        await bobs.Get(s.Url).Refused(HttpStatusCode.NotFound);
        // The card changed, so a save made before the removal does not bring Bob back.
        await s.Alice.Put($"{s.Url}/cards/{open.Id}", new SaveCardRequest(
                open.Version, open.ListId, open.Title, open.Description, open.DueDate, open.LabelIds, [], open.Checklist))
            .Refused(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task A_member_adds_and_renames_labels_and_the_colour_stays()
    {
        await using var s = await Seeded.Start(postgres);
        var bob = await s.App.SignedIn("bob");

        var label = await bob.Post($"{s.Url}/labels", new CreateLabelRequest(" Urgent ", LabelColor.Pink)).Read<LabelDto>();
        await bob.Put($"{s.Url}/labels/{label.Id}", new NameRequest("Soon")).Read<object>();
        await bob.Put($"{s.Url}/labels/{label.Id}", new NameRequest("SOON")).Read<object>();

        var saved = (await s.Board()).Labels.Single(l => l.Id == label.Id);
        Assert.Equal(("SOON", LabelColor.Pink), (saved.Name, saved.Color));
    }

    [Fact]
    public async Task Label_names_are_unique_on_a_board_ignoring_case()
    {
        await using var s = await Seeded.Start(postgres);
        var design = await s.Label("Design");

        await s.Alice.Post($"{s.Url}/labels", new CreateLabelRequest("design", LabelColor.Teal)).Refused(HttpStatusCode.Conflict);
        await s.Alice.Put($"{s.Url}/labels/{design}", new NameRequest("CONTENT")).Refused(HttpStatusCode.Conflict);

        Assert.Equal(5, (await s.Board()).Labels.Count);
    }

    [Fact]
    public async Task A_label_needs_a_name_of_up_to_100_characters_and_one_of_the_five_colours()
    {
        await using var s = await Seeded.Start(postgres);

        await s.Alice.Post($"{s.Url}/labels", new CreateLabelRequest(" ", LabelColor.Teal)).Refused(HttpStatusCode.BadRequest);
        await s.Alice.Post($"{s.Url}/labels", new CreateLabelRequest(new string('x', 101), LabelColor.Teal)).Refused(HttpStatusCode.BadRequest);
        await s.Alice.Post($"{s.Url}/labels", new CreateLabelRequest("Odd", (LabelColor)7)).Refused(HttpStatusCode.BadRequest);

        Assert.Equal(5, (await s.Board()).Labels.Count);
    }

    [Fact]
    public async Task A_label_of_another_board_cannot_be_renamed_through_this_one()
    {
        await using var s = await Seeded.Start(postgres);
        var other = await s.Alice.Post("/api/boards", new NameRequest("Other")).Read<BoardSummaryDto>();

        await s.Alice.Put($"/api/boards/{other.Id}/labels/{await s.Label("Design")}", new NameRequest("Mine"))
            .Refused(HttpStatusCode.NotFound);

        Assert.Contains((await s.Board()).Labels, l => l.Name == "Design");
    }
}

using System.Net;
using TaskBoard.Api.Tests.Support;
using TaskBoard.Domain;

namespace TaskBoard.Api.Tests.Members;

public sealed class AddMemberTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task The_owner_adds_a_user_by_email_address_and_they_can_open_the_board()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var carol = await app.SignInAsync(Seed.Carol);
        var board = await alice.CreateBoardAsync("Adding");

        // As someone might type it.
        var response = await alice.AddMemberAsync(board.Id, "  Carol@Example.Test ");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var asCarol = await carol.BoardAsync(board.Id);
        Assert.Equal(BoardRole.Member, asCarol.Role);
        Assert.Equal(
            [("Alice Berg", BoardRole.Owner), ("Carol Dahl", BoardRole.Member)],
            asCarol.Members.Select(m => (m.Name, m.Role)));
    }

    [Theory]
    [InlineData("nobody@example.test", "There is no user with the email address nobody@example.test.")]
    [InlineData(" ", "Enter an email address.")]
    [InlineData(Seed.Alice, "Alice Berg is already on the board.")]
    public async Task The_owner_is_told_why_nobody_was_added(string email, string message)
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var board = await alice.CreateBoardAsync($"Refused {email}");

        var response = await alice.AddMemberAsync(board.Id, email);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(message, await response.Content.ReadAsStringAsync());
        Assert.Single((await alice.BoardAsync(board.Id)).Members);
    }

    [Fact]
    public async Task Adding_the_same_user_twice_at_once_adds_them_once_and_says_so()
    {
        var alice = await app.SignInAsync(Seed.Alice);

        for (var attempt = 0; attempt < 20; attempt++)
        {
            var board = await alice.CreateBoardAsync($"Twice at once {attempt}");

            var responses = await Task.WhenAll(
                Enumerable.Range(0, 4).Select(_ => alice.AddMemberAsync(board.Id, Seed.Carol)));

            Assert.Single(responses, r => r.StatusCode == HttpStatusCode.NoContent);
            foreach (var refused in responses.Where(r => r.StatusCode != HttpStatusCode.NoContent))
            {
                Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
                Assert.Contains("Carol Dahl is already on the board.", await refused.Content.ReadAsStringAsync());
            }
        }
    }

    [Fact]
    public async Task Only_the_owner_can_add_members()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var bob = await app.SignInAsync(Seed.Bob);
        var carol = await app.SignInAsync(Seed.Carol);
        var board = await alice.SeededBoardAsync();

        Assert.Equal(HttpStatusCode.Forbidden, (await bob.AddMemberAsync(board.Id, Seed.Carol)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await carol.AddMemberAsync(board.Id, Seed.Carol)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await app.NewSession().AddMemberAsync(board.Id, Seed.Carol)).StatusCode);
        Assert.Equal(2, (await alice.BoardAsync(board.Id)).Members.Count);
    }
}

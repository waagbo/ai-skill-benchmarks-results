using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskBoard.Data.Entities;
using TaskBoard.Shared;

namespace TaskBoard.Data.Tests;

/// <summary>What the database accepts and what it refuses, whatever the server does.</summary>
public class IntegrityTests(PostgresFixture postgres) : IAsyncLifetime
{
    private TaskBoardDbContext _db = null!;
    private Board _board = null!;
    private Board _otherBoard = null!;
    private Card _card = null!;
    private User _carol = null!;

    public async ValueTask InitializeAsync()
    {
        _db = PostgresFixture.Connect(await postgres.CreateSeededDatabaseAsync());

        _board = await _db.Boards.Include(b => b.Members).Include(b => b.Labels).SingleAsync();
        _card = await _db.Cards
            .Include(c => c.Labels).Include(c => c.Assignees).Include(c => c.Checklist)
            .SingleAsync(c => c.Title == "Design the pricing page");
        _carol = await _db.Users.SingleAsync(u => u.DisplayName == "Carol Dahl");

        _otherBoard = new Board { Name = "Other" };
        _otherBoard.Lists.Add(new BoardList { Name = "Elsewhere" });
        _otherBoard.Labels.AddRange(Label.CreateDefaults());
        _db.Boards.Add(_otherBoard);
        await _db.SaveChangesAsync();
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task Labels_and_members_can_be_added_to_a_card_by_id()
    {
        var bob = await _db.Users.SingleAsync(u => u.DisplayName == "Bob Lind", TestContext.Current.CancellationToken);
        var research = _board.Labels.Single(l => l.Name == "Research");

        // The server gives no BoardId: EF takes it from the card.
        _card.Labels.Add(new CardLabel { LabelId = research.Id, Position = 1 });
        _card.Assignees.Add(new CardAssignee { UserId = bob.Id });
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        Assert.All(_card.Labels, l => Assert.Equal(_board.Id, l.BoardId));
        Assert.All(_card.Assignees, a => Assert.Equal(_board.Id, a.BoardId));
        Assert.Equal(2, await _db.CardLabels.CountAsync(l => l.CardId == _card.Id, TestContext.Current.CancellationToken));
        Assert.Equal(2, await _db.CardAssignees.CountAsync(a => a.CardId == _card.Id, TestContext.Current.CancellationToken));
    }

    [Fact]
    public Task A_card_cannot_be_in_a_list_of_another_board()
    {
        _card.ListId = _otherBoard.Lists[0].Id;

        return AssertRejectedByAsync("FK_Cards_Lists_BoardId_ListId");
    }

    [Fact]
    public Task A_card_cannot_have_a_label_of_another_board()
    {
        _card.Labels.Add(new CardLabel { LabelId = _otherBoard.Labels[0].Id });

        return AssertRejectedByAsync("FK_CardLabels_Labels_BoardId_LabelId");
    }

    [Fact]
    public Task Someone_who_is_not_a_member_cannot_be_assigned()
    {
        _card.Assignees.Add(new CardAssignee { UserId = _carol.Id });

        return AssertRejectedByAsync("FK_CardAssignees_BoardMembers_BoardId_UserId");
    }

    [Fact]
    public Task A_board_cannot_have_two_labels_that_differ_in_case_only()
    {
        _board.Labels.Add(new Label { Name = "design", Color = LabelColor.Teal });

        return AssertRejectedByAsync("IX_Labels_BoardId_LowerName");
    }

    [Fact]
    public Task A_board_cannot_have_a_second_owner()
    {
        _board.Members.Add(new BoardMember { UserId = _carol.Id, Role = BoardRole.Owner });

        return AssertRejectedByAsync("IX_BoardMembers_BoardId");
    }

    [Fact]
    public Task The_owner_cannot_be_removed()
    {
        _board.Members.Single(m => m.Role == BoardRole.Owner).RemovedAt = DateTimeOffset.UtcNow;

        return AssertRejectedByAsync("CK_BoardMembers_OwnerStays");
    }

    [Fact]
    public Task Two_users_cannot_have_the_same_email_address()
    {
        _db.Users.Add(new User { DisplayName = "Second Carol", NormalizedEmail = _carol.NormalizedEmail });

        return AssertRejectedByAsync("EmailIndex");
    }

    [Fact]
    public Task Two_labels_of_a_board_cannot_have_the_same_name()
    {
        _board.Labels.Add(new Label { Name = "Design", Color = LabelColor.Teal });

        return AssertRejectedByAsync("IX_Labels_BoardId_Name");
    }

    [Fact]
    public Task A_label_needs_a_name()
    {
        _board.Labels.Add(new Label { Name = "  ", Color = LabelColor.Teal });

        return AssertRejectedByAsync("CK_Labels_Name");
    }

    [Fact]
    public Task A_label_cannot_have_a_custom_colour()
    {
        _board.Labels.Add(new Label { Name = "Legal", Color = (LabelColor)99 });

        return AssertRejectedByAsync("CK_Labels_Color");
    }

    [Theory]
    [InlineData("Boards")]
    [InlineData("Lists")]
    [InlineData("Cards")]
    public async Task Rows_that_hold_other_rows_cannot_be_deleted(string table)
    {
        var id = table switch
        {
            "Boards" => _board.Id,
            "Lists" => _card.ListId,
            _ => _card.Id,
        };

#pragma warning disable EF1002 // The table name is one of the three above.
        var error = await Assert.ThrowsAsync<PostgresException>(() => _db.Database.ExecuteSqlRawAsync(
            $"DELETE FROM \"{table}\" WHERE \"Id\" = {{0}}", [id], TestContext.Current.CancellationToken));
#pragma warning restore EF1002

        Assert.True(
            error.SqlState is PostgresErrorCodes.ForeignKeyViolation or PostgresErrorCodes.RestrictViolation,
            error.MessageText);
    }

    [Fact]
    public async Task Taking_a_label_and_a_person_off_a_card_deletes_the_links_only()
    {
        _card.Labels.Clear();
        _card.Assignees.Clear();

        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        Assert.False(await _db.CardLabels.AnyAsync(l => l.CardId == _card.Id, TestContext.Current.CancellationToken));
        Assert.False(await _db.CardAssignees.AnyAsync(a => a.CardId == _card.Id, TestContext.Current.CancellationToken));
        Assert.Equal(10, await _db.Labels.CountAsync(TestContext.Current.CancellationToken));
        Assert.Equal(2, await _db.BoardMembers.CountAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public void A_checklist_item_cannot_be_dropped_from_its_card()
    {
        // Removing an item means setting RemovedAt. Taking it out of the collection is a mistake.
        Assert.Throws<InvalidOperationException>(() =>
        {
            _card.Checklist.RemoveAt(0);
            _db.ChangeTracker.DetectChanges();
        });
    }

    private async Task AssertRejectedByAsync(string constraint)
    {
        var error = await Assert.ThrowsAsync<DbUpdateException>(
            () => _db.SaveChangesAsync(TestContext.Current.CancellationToken));

        Assert.Equal(constraint, Assert.IsType<PostgresException>(error.InnerException).ConstraintName);
    }
}

using System.Text.Json;
using TaskBoard.Shared.Contracts;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Rules.Tests;

public sealed class CardDialogRuleTests
{
    private static readonly CardDto Had = new()
    {
        Id = Guid.NewGuid(),
        ListId = Guid.NewGuid(),
        Title = "Design the pricing page",
        Description = "Three tiers",
        DueDate = new DateOnly(2026, 12, 31),
        Checklist = [new ChecklistItemDto(Guid.NewGuid(), "Sketch", false)],
        LabelIds = [Guid.NewGuid()],
        AssigneeIds = [Guid.NewGuid()],
        CommentCount = 1,
        Version = 3,
    };

    private static readonly CardDto ChangedByOther = Had with { Title = "Design the price page", Version = 4 };

    private static SaveCardRequest Untouched() => SaveCardRequest.From(Had);

    private static CardDialogDecision Decision(
        SaveCardRequest typed, CardDto? now, BoardRole role = BoardRole.Editor, bool typedBeside = false) =>
        CardDialogRule.Decide(Had, typed, typedBeside, now, role, sending: false);

    private static CardDialogAction Decide(
        SaveCardRequest typed, CardDto? now, BoardRole role = BoardRole.Editor, bool typedBeside = false) =>
        Decision(typed, now, role, typedBeside).Action;

    [Fact]
    public void An_unchanged_Card_leaves_the_fields_alone() =>
        Assert.Equal(CardDialogAction.Keep, Decide(Untouched() with { Title = "Mine" }, Had with { }));

    [Fact]
    public void A_Card_changed_by_someone_else_is_taken_when_nothing_has_been_typed() =>
        Assert.Equal(CardDialogAction.Take, Decide(Untouched(), ChangedByOther));

    public static TheoryData<string> Fields => [.. Typing.Keys];

    private static readonly Dictionary<string, Action<SaveCardRequest>> Typing = new()
    {
        ["title"] = typed => typed.Title += "!",
        ["description"] = typed => typed.Description = "",
        ["list"] = typed => typed.ListId = Guid.NewGuid(),
        ["due date"] = typed => typed.DueDate = null,
        ["checklist item ticked"] = typed => typed.Checklist[0].Done = true,
        ["checklist item renamed"] = typed => typed.Checklist[0].Text = "Draw",
        ["checklist item added"] = typed => typed.Checklist.Add(new ChecklistItemDraft { Text = "", Done = false }),
        ["labels"] = typed => typed.LabelIds = [],
        ["assignees"] = typed => typed.AssigneeIds = [.. typed.AssigneeIds, Guid.NewGuid()],
    };

    [Theory]
    [MemberData(nameof(Fields))]
    public void With_something_typed_in_any_field_the_dialog_warns_instead(string field)
    {
        var typed = Untouched();
        Typing[field](typed);

        Assert.Equal(CardDialogAction.Warn, Decide(typed, ChangedByOther));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void An_archived_Card_is_said_to_be_gone_whether_or_not_something_was_typed(bool typedTitle)
    {
        var typed = Untouched();
        if (typedTitle)
            typed.Title = "Mine";

        Assert.Equal(CardDialogAction.Gone, Decide(typed, now: null));
    }

    [Fact]
    public void A_Card_read_before_the_one_the_dialog_has_is_no_news() =>
        Assert.Equal(CardDialogAction.Keep, Decide(Untouched(), Had with { Title = "Older", Version = 2 }));

    [Fact]
    public void A_Comment_leaves_the_fields_alone() =>
        Assert.Equal(CardDialogAction.Keep, Decide(Untouched(), Had with { CommentCount = 2 }));

    [Theory]
    [InlineData(false)] // Saved: the new version has arrived before the answer.
    [InlineData(true)] // Removed: likewise, the Card is gone.
    public void Nothing_is_made_of_the_Card_while_the_Users_own_save_or_removal_is_unanswered(bool removal)
    {
        var typed = Untouched();
        typed.Title = ChangedByOther.Title;

        Assert.Equal(new CardDialogDecision(CardDialogAction.Wait),
            CardDialogRule.Decide(
                Had, typed, typedBeside: false, removal ? null : ChangedByOther, BoardRole.Editor, sending: true));
    }

    /// <summary>The Card as a Viewer's dialog may find it: unchanged, changed or archived.</summary>
    public static TheoryData<CardDto?> Nows => [Had, ChangedByOther, null];

    [Theory]
    [MemberData(nameof(Nows))]
    public void A_Viewer_with_nothing_typed_gets_the_Viewers_dialog(CardDto? now) =>
        Assert.Equal(CardDialogAction.ForViewer, Decide(Untouched(), now, BoardRole.Viewer));

    public static TheoryData<string, CardDto?> FieldsAndNows()
    {
        var data = new TheoryData<string, CardDto?>();
        foreach (var field in Typing.Keys)
        {
            foreach (var now in (CardDto?[])[Had, ChangedByOther, null])
                data.Add(field, now);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(FieldsAndNows))]
    public void A_Viewer_with_something_typed_keeps_it_to_be_copied(string field, CardDto? now)
    {
        var typed = Untouched();
        Typing[field](typed);

        Assert.Equal(CardDialogAction.KeepToCopy, Decide(typed, now, BoardRole.Viewer));
    }

    [Theory]
    [MemberData(nameof(Nows))]
    public void A_Viewer_keeps_a_Comment_or_Label_name_being_typed_too(CardDto? now) =>
        Assert.Equal(CardDialogAction.KeepToCopy, Decide(Untouched(), now, BoardRole.Viewer, typedBeside: true));

    [Fact]
    public void A_Comment_or_Label_name_being_typed_changes_nothing_for_an_Editor()
    {
        Assert.Equal(CardDialogAction.Keep, Decide(Untouched(), Had, typedBeside: true));
        Assert.Equal(CardDialogAction.Take, Decide(Untouched(), ChangedByOther, typedBeside: true));
    }

    [Theory]
    [InlineData(BoardRole.Editor, false)]
    [InlineData(BoardRole.Viewer, false)]
    [InlineData(BoardRole.Viewer, true)] // A Comment being typed is not in the fields, so they can still be renewed.
    public void With_nothing_typed_in_the_fields_they_take_the_new_version(BoardRole role, bool typedBeside) =>
        Assert.True(Decision(Untouched(), ChangedByOther, role, typedBeside).TakesNewVersion);

    [Theory]
    [InlineData(BoardRole.Editor)]
    [InlineData(BoardRole.Viewer)]
    public void Fields_with_something_typed_do_not_take_the_new_version(BoardRole role) =>
        Assert.False(Decision(Untouched() with { Title = "Mine" }, ChangedByOther, role).TakesNewVersion);

    [Theory]
    [InlineData(3)]
    [InlineData(2)]
    public void Fields_do_not_take_a_version_that_is_not_newer(int version) =>
        Assert.False(Decision(Untouched(), Had with { Version = version }, BoardRole.Viewer).TakesNewVersion);

    [Theory]
    [InlineData(BoardRole.Editor, false)]
    [InlineData(BoardRole.Viewer, false)]
    [InlineData(BoardRole.Viewer, true)]
    public void The_Card_is_said_to_be_gone_only_while_it_is_off_the_Board(BoardRole role, bool typedBeside)
    {
        Assert.True(Decision(Untouched(), now: null, role, typedBeside).IsGone);
        Assert.False(Decision(Untouched(), ChangedByOther, role, typedBeside).IsGone); // Restored.
    }

    [Fact]
    public void The_Card_as_typed_shows_everything_typed()
    {
        var typed = Untouched();
        foreach (var type in Typing.Values)
            type(typed);
        // The item added above is given what one that is kept has: a text, and in the Card shown an id.
        typed.Checklist[^1] = new ChecklistItemDraft { Id = Guid.NewGuid(), Text = "Send", Done = false };
        var untouched = Untouched();
        foreach (var field in typeof(SaveCardRequest).GetProperties().Where(p => p.Name != "Version"))
        {
            Assert.True(
                JsonSerializer.Serialize(field.GetValue(typed)) != JsonSerializer.Serialize(field.GetValue(untouched)),
                $"A new field of a Card, {field.Name}: type in it above, carry it in CardDialogRule.AsTyped and show "
                    + "it in CardDialogForViewer.");
        }

        var shown = CardDialogRule.AsTyped(Had, typed);

        Assert.Equal(JsonSerializer.Serialize(typed), JsonSerializer.Serialize(SaveCardRequest.From(shown)));
    }

    [Fact]
    public void The_Card_as_typed_leaves_out_a_Checklist_item_that_was_given_no_text()
    {
        var typed = Untouched();
        typed.Checklist.Add(new ChecklistItemDraft { Text = " ", Done = false });

        Assert.Equal(Had.Checklist, CardDialogRule.AsTyped(Had, typed).Checklist);
    }

    [Fact]
    public void The_Owner_is_treated_as_an_Editor_is() =>
        Assert.Equal(CardDialogAction.Take, Decide(Untouched(), ChangedByOther, BoardRole.Owner));
}

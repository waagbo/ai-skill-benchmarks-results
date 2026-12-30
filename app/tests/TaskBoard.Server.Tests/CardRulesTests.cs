using TaskBoard.Shared;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Server.Tests;

[Trait("Type", "Unit")]
public sealed class CardRulesTests
{
    [Fact]
    public void Matches_IgnoresCaseAndSearchesTitleAndDescription()
    {
        var card = new CardDto { Title = "Write the Redirect map", Description = "Legacy addresses" };

        Assert.True(CardRules.Matches(card, "redirect", null));
        Assert.True(CardRules.Matches(card, "LEGACY", null));
        Assert.False(CardRules.Matches(card, "analytics", null));
    }

    [Fact]
    public void Matches_RequiresBothTextAndLabelWhenBothAreSet()
    {
        var label = new LabelDto { Id = Guid.NewGuid(), Name = "Content" };
        var card = new CardDto { Title = "Write article", Labels = [label] };

        Assert.True(CardRules.Matches(card, "article", label.Id));
        Assert.False(CardRules.Matches(card, "missing", label.Id));
        Assert.False(CardRules.Matches(card, "article", Guid.NewGuid()));
    }

    [Fact]
    public void IsOverdue_OnlyReturnsTrueBeforeToday()
    {
        var today = new DateOnly(2026, 12, 30);
        var card = new CardDto { DueDate = today.AddDays(-1) };

        Assert.True(CardRules.IsOverdue(card, today));
        card.DueDate = today;
        Assert.False(CardRules.IsOverdue(card, today));
        card.DueDate = null;
        Assert.False(CardRules.IsOverdue(card, today));
    }

    [Fact]
    public void ChecklistProgress_CountsDoneAndTotalItems()
    {
        var card = new CardDto
        {
            Checklist =
            [
                new ChecklistItemDto { IsDone = true },
                new ChecklistItemDto { IsDone = false },
                new ChecklistItemDto { IsDone = true }
            ]
        };

        Assert.Equal((2, 3), CardRules.ChecklistProgress(card));
    }

    [Fact]
    public void FormatDueDate_UsesTodayAndShortDate()
    {
        var today = new DateOnly(2026, 12, 30);

        Assert.Equal("Today", CardRules.FormatDueDate(today, today));
        Assert.Equal("02 Jan", CardRules.FormatDueDate(new DateOnly(2027, 1, 2), today));
    }
}

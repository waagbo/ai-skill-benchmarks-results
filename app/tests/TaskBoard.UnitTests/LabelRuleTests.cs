using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Rules;
using Xunit;

namespace TaskBoard.UnitTests;

public sealed class LabelRuleTests
{
    private static readonly Label Design = new() { Id = Guid.NewGuid(), Name = "Design", Color = LabelColor.Amber };
    private static readonly Label Research = new() { Id = Guid.NewGuid(), Name = "Research", Color = LabelColor.Teal };

    [Fact]
    public void A_new_name_is_trimmed()
    {
        Assert.Null(LabelRules.Name("  Urgent ", [Design], renaming: null, out var name));
        Assert.Equal("Urgent", name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Design")]
    [InlineData(" dESIGN ")]
    public void A_new_label_needs_a_name_of_its_own(string name)
    {
        Assert.NotNull(LabelRules.Name(name, [Design], renaming: null, out _));
    }

    [Fact]
    public void A_name_has_a_longest_length()
    {
        Assert.Null(LabelRules.Name(new string('x', Limits.LabelName), [], renaming: null, out _));
        Assert.NotNull(LabelRules.Name(new string('x', Limits.LabelName + 1), [], renaming: null, out _));
    }

    [Fact]
    public void A_label_can_keep_its_name_but_not_take_another_ones()
    {
        Assert.Null(LabelRules.Name("DESIGN", [Design, Research], Design.Id, out _));
        Assert.NotNull(LabelRules.Name("Research", [Design, Research], Design.Id, out _));
    }

    [Fact]
    public void Only_the_colours_of_the_design_are_offered()
    {
        Assert.Equal(["Purple", "Amber", "Blue", "Pink", "Teal"], Enum.GetNames<LabelColor>());
        Assert.All(Enum.GetValues<LabelColor>(), color => Assert.Null(LabelRules.Color(color)));
        Assert.NotNull(LabelRules.Color((LabelColor)17));
    }

    [Fact]
    public void A_new_board_starts_with_five_labels_that_differ_in_name_and_colour()
    {
        var labels = DefaultLabels.Create().ToList();

        Assert.Equal(["Content", "Design", "Development", "Marketing", "Research"], labels.Select(l => l.Name));
        Assert.Equal(5, labels.Select(l => l.Color).Distinct().Count());
    }
}

using TaskBoard.Domain;

namespace TaskBoard.Domain.Tests;

public sealed class LabelTests
{
    [Fact]
    public void A_new_board_gets_the_five_reference_labels_each_in_its_own_colour()
    {
        Assert.Equal(
            ["Content", "Design", "Development", "Marketing", "Research"],
            ReferenceLabels.All.Select(label => label.Name));
        Assert.Equal(5, ReferenceLabels.All.Select(label => label.Colour).Distinct().Count());
    }

    [Fact]
    public void A_cards_labels_go_by_colour_and_then_by_name()
    {
        (string Name, LabelColour Colour)[] labels =
            [("Zeta", LabelColour.Amber), ("Content", LabelColour.Purple), ("Alpha", LabelColour.Amber), ("Dev", LabelColour.Blue)];

        var ordered = labels.InCardOrder(l => l.Colour, l => l.Name);

        Assert.Equal(["Alpha", "Zeta", "Dev", "Content"], ordered.Select(l => l.Name));
    }
}

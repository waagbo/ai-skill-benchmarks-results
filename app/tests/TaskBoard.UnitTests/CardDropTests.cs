using TaskBoard.Client.Services;
using TaskBoard.Contracts;

namespace TaskBoard.UnitTests;

public class CardDropTests
{
    private static readonly Dictionary<char, Guid> Ids = "abcdx".ToDictionary(name => name, _ => Guid.NewGuid());

    private static readonly List<CardSummaryDto> List =
        "abcd".Select(name => new CardSummaryDto(Ids[name], $"{name}", "", null, [], [], 0, 0)).ToList();

    [Theory]
    [InlineData('c', 'a', 'a')] // up: before the card it was dropped on
    [InlineData('a', 'b', 'c')] // down: after the card it was dropped on
    [InlineData('a', 'd', null)] // down onto the last card: to the end
    [InlineData('x', 'b', 'b')] // from another list: takes that card's place
    [InlineData('x', null, null)] // on the list itself: to the end
    [InlineData('a', null, null)]
    public void A_dropped_card_takes_the_place_of_the_card_under_it(char dragged, char? droppedOn, char? before) =>
        Assert.Equal(
            before is { } b ? Ids[b] : null,
            CardDrop.Before(List, Ids[dragged], droppedOn is { } d ? Ids[d] : null));
}

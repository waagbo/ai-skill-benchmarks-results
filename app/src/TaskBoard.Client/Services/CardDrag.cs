using Microsoft.FluentUI.AspNetCore.Components;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Services;

/// <summary>The drag in progress on a board, shared by its lists.</summary>
public sealed class CardDrag
{
    public FluentDragGroup<CardDto> Group { get; } = new();

    public CardDto? Card { get; private set; }

    /// <summary>Where the card would land, or null while that is where it came from.</summary>
    public (Guid ListId, Guid? Before)? Target { get; private set; }

    public void Start(CardDto card)
    {
        Card = card;
        Target = null;
    }

    public void OverList(ListDto list)
    {
        if (Card is not null)
        {
            Aim(list, null);
        }
    }

    public void OverCard(ListDto list, Guid over)
    {
        if (Card is not null)
        {
            Aim(list, over == Card.Id ? Card.Id : DropRules.Before(Ids(list), Card.Id, over));
        }
    }

    public void End()
    {
        Card = null;
        Target = null;
    }

    private void Aim(ListDto list, Guid? before)
    {
        var stays = list.Id == Card!.ListId && DropRules.IsWhereItIs(Ids(list), Card.Id, before);
        Target = stays ? null : (list.Id, before);
    }

    private static List<Guid> Ids(ListDto list) => [.. list.Cards.Select(c => c.Id)];
}

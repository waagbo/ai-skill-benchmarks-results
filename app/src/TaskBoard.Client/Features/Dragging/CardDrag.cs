using TaskBoard.Shared.Cards;
using TaskBoard.Shared.Lists;

namespace TaskBoard.Client.Features.Dragging;

/// <summary>What a drop zone stands for: a Card, or with no Card the List itself.</summary>
public record DragItem(Guid ListId, Guid? CardId);

/// <summary>Where the dragged Card would land, for the zone that shows it.</summary>
public record DragLanding(DragItem Zone, Landing<Guid> Place);

/// <summary>The drag going on, cascaded to the drop zones of the Board.</summary>
public class CardDrag
{
    public DragItem? Source { get; set; }

    public DragLanding? Landing { get; set; }

    /// <summary>A move is on its way to the server, and the Board does not show it yet.</summary>
    public bool Busy { get; set; }

    /// <returns>Where a drop on the zone would put the Card, or null when it would not move.</returns>
    public DragLanding? LandingOn(DragItem zone, IReadOnlyList<ListInfo> lists)
    {
        if (Source?.CardId is not { } dragged || lists.FirstOrDefault(l => l.Id == zone.ListId) is not { } list)
            return null;

        var place = CardPlacement.Landing([.. list.Cards.Select(c => c.Id)], dragged, zone.CardId);
        return place is null ? null : new DragLanding(zone, place);
    }
}

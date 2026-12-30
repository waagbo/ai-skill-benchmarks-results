using Microsoft.AspNetCore.Components;

namespace TaskBoard.Client.Features.Cards;

/// <summary>A place for a dragged Card: in a List, just before a Card of it, or at the end if that is null.</summary>
public sealed record CardSpot(Guid ListId, Guid? BeforeCardId);

/// <summary>A Card as it can be picked up, and the place it has now.</summary>
public sealed record CardGrab(Guid CardId, CardSpot From);

/// <summary>A drag over a Card. <c>wwwroot/js/card-drag.js</c> says over which half of it.</summary>
public sealed class CardDragOverEventArgs : EventArgs
{
    public bool LowerHalf { get; set; }
}

/// <summary>Found by name by the Razor compiler: declares <c>@oncarddragover</c>.</summary>
[EventHandler("oncarddragover", typeof(CardDragOverEventArgs))]
public static class EventHandlers;

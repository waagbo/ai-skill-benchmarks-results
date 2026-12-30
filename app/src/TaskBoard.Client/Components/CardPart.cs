using Microsoft.AspNetCore.Components;
using TaskBoard.Client.Services;

namespace TaskBoard.Client.Components;

/// <summary>The base of a part of the card dialog: the card dialog says how a part works.</summary>
public abstract class CardPart : CardControl
{
    [Parameter, EditorRequired]
    public CardDraft Draft { get; set; } = default!;
}

using Microsoft.AspNetCore.Components;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Features.Cards;

/// <summary>A feature's part of a Card on the Board.</summary>
public abstract class CardFacePart : ComponentBase
{
    [Parameter, EditorRequired]
    public BoardView Board { get; set; } = default!;

    [Parameter, EditorRequired]
    public CardData Card { get; set; } = default!;
}

/// <summary>
/// A feature's section of the Card dialog. It edits its own properties of <see cref="CardFacePart.Card"/>, which
/// here is the draft: nothing is sent until Save. A section that has to close the dialog takes the cascading
/// <c>IDialogInstance</c>; the Board page reloads however the dialog closes.
/// </summary>
public abstract class CardDialogSection : CardFacePart
{
    /// <summary>
    /// Call after changing the Board itself at once, such as adding a Label: the dialog reads
    /// <see cref="CardFacePart.Board"/> again and keeps the draft.
    /// </summary>
    [Parameter]
    public EventCallback OnBoardChanged { get; set; }
}

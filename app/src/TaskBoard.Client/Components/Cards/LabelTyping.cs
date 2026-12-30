using TaskBoard.Shared.Contracts;

namespace TaskBoard.Client.Components.Cards;

/// <summary>
/// What is open and typed under "Labels" in one card dialog. The dialog holds it, so that it outlasts the fields:
/// loading a new version of the Card draws them anew, and a User who becomes a Viewer loses them.
/// </summary>
public sealed class LabelTyping
{
    public bool Picking { get; set; }

    /// <summary>The name of a new Label.</summary>
    public string Name { get; set; } = "";

    public LabelColor Color { get; set; }

    /// <summary>The Label being renamed, its name when that began, and what is typed as its new name.</summary>
    public Guid? Renaming { get; set; }

    public string OldName { get; set; } = "";

    public string NewName { get; set; } = "";

    /// <summary>What is typed and not sent to the server, each with the field it is in, in words.</summary>
    public IEnumerable<(string Field, string Text)> NotSent
    {
        get
        {
            if (Picking)
                yield return ("New label name", Name);
            if (Renaming is not null && NewName != OldName)
                yield return ($"New name for label “{OldName}”", NewName);
        }
    }
}

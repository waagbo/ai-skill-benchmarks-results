namespace TaskBoard.Shared.Contracts;

/// <summary>The set colours of a Label, those of the design.</summary>
public enum LabelColor
{
    Purple,
    Orange,
    Blue,
    Pink,
    Teal,
}

/// <summary>A Label of a Board.</summary>
public sealed record LabelDto(Guid Id, string Name, LabelColor Color)
{
    public const int NameMaxLength = 50;
}

public sealed record AddLabelRequest(string Name, LabelColor Color);

/// <summary>Only the name: the colour of a Label does not change.</summary>
public sealed record RenameLabelRequest(string Name);

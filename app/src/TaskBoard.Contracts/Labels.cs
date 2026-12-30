using TaskBoard.Domain;

namespace TaskBoard.Contracts.Boards;

/// <summary>A Label to add to the Board. Its colour is one of the reference colours.</summary>
public sealed record AddLabelRequest(string? Name, LabelColour? Colour);

/// <summary>The new name of a Label. Its colour stays.</summary>
public sealed record RenameLabelRequest(string? Name);

namespace TaskBoard.Contracts.Labels;

/// <summary>A request without a colour is refused, so none is chosen for the user.</summary>
public sealed record CreateLabelRequest(string Name, LabelColor? Color);

/// <summary>A label's colour is set when it is created, so only its name can change.</summary>
public sealed record RenameLabelRequest(string Name);

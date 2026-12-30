namespace TaskBoard.Contracts;

public sealed record CreateLabelRequest(string Name, LabelColor Color);

public sealed record RenameLabelRequest(string Name);

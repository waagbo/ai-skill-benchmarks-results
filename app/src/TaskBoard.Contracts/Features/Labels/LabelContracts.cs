using TaskBoard.Contracts.Labels;
using TaskBoard.Rules.Labels;

namespace TaskBoard.Contracts.Labels
{
    public sealed record LabelSummary(Guid Id, string Name, LabelColour Colour)
    {
        public const int MaxNameLength = 50;
    }

    public sealed record CreateLabelRequest(string Name, LabelColour Colour);

    public sealed record RenameLabelRequest(string Name);
}

namespace TaskBoard.Contracts.Boards
{
    public sealed partial record BoardDetail
    {
        /// <summary>The Board's Labels, by name.</summary>
        public IReadOnlyList<LabelSummary> Labels { get; set; } = [];
    }
}

namespace TaskBoard.Contracts.Cards
{
    public sealed partial record CardSummary
    {
        public IReadOnlyList<Guid> LabelIds { get; set; } = [];
    }

    public sealed partial record CardFields
    {
        public IReadOnlyList<Guid> LabelIds { get; set; } = [];
    }
}

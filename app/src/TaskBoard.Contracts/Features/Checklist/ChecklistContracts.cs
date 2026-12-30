namespace TaskBoard.Contracts.Cards
{
    public sealed class ChecklistItem
    {
        public const int MaxTextLength = 500;

        /// <summary>Empty on an item that has not been saved yet.</summary>
        public Guid Id { get; set; }

        public string Text { get; set; } = "";

        public bool Done { get; set; }
    }

    public sealed partial record CardSummary
    {
        public int ChecklistDone { get; set; }

        public int ChecklistTotal { get; set; }
    }

    public sealed partial record CardFields
    {
        /// <summary>The items in their order. On Save, an item without an id and without text is dropped.</summary>
        public List<ChecklistItem> Checklist { get; set; } = [];
    }
}

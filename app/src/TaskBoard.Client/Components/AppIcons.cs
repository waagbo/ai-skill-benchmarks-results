using Microsoft.FluentUI.AspNetCore.Components;

namespace TaskBoard.Client.Components;

public static class AppIcons
{
    /// <summary>The mark in the header of reference/board.png, which is not in the icon library.</summary>
    public static readonly Icon Board = new(
        "TaskBoard", IconVariant.Regular, IconSize.Size20,
        """
        <path d="M6.25 4.25h7.5a2.5 2.5 0 0 1 2.5 2.5v6.5a2.5 2.5 0 0 1-2.5 2.5h-7.5a2.5 2.5 0 0 1-2.5-2.5v-6.5a2.5 2.5 0 0 1 2.5-2.5ZM8 4.5v11M12 4.5v6.75"
              fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round"/>
        """);
}

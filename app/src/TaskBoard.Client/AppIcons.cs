using Microsoft.FluentUI.AspNetCore.Components;

namespace TaskBoard.Client;

/// <summary>
/// The few icons the app uses. Defining them here avoids downloading the full icon package to the browser.
/// </summary>
public static class AppIcons
{
    public static readonly Icon Board = Create("Board",
        "M5 3h10a2 2 0 0 1 2 2v10a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5c0-1.1.9-2 2-2Zm0 1.5a.5.5 0 0 0-.5.5v10c0 .28.22.5.5.5h10a.5.5 0 0 0 .5-.5V5a.5.5 0 0 0-.5-.5H5Zm2 2c.41 0 .75.34.75.75v5.5a.75.75 0 0 1-1.5 0v-5.5c0-.41.34-.75.75-.75Zm6 0c.41 0 .75.34.75.75v3a.75.75 0 0 1-1.5 0v-3c0-.41.34-.75.75-.75Zm-3 0c.41 0 .75.34.75.75v1.5a.75.75 0 0 1-1.5 0v-1.5c0-.41.34-.75.75-.75Z");

    public static readonly Icon Person = Create("Person",
        "M10 2a4 4 0 1 1 0 8 4 4 0 0 1 0-8Zm0 1.5a2.5 2.5 0 1 0 0 5 2.5 2.5 0 0 0 0-5ZM5 11h10a2 2 0 0 1 2 2c0 2.7-2.9 5-7 5s-7-2.3-7-5c0-1.1.9-2 2-2Zm0 1.5a.5.5 0 0 0-.5.5c0 1.7 2.2 3.5 5.5 3.5s5.5-1.8 5.5-3.5a.5.5 0 0 0-.5-.5H5Z");

    public static readonly Icon Search = Create("Search",
        "M8.5 3a5.5 5.5 0 0 1 4.23 9.02l4.13 4.12a.5.5 0 0 1-.7.71l-4.13-4.12A5.5 5.5 0 1 1 8.5 3Zm0 1a4.5 4.5 0 1 0 0 9 4.5 4.5 0 0 0 0-9Z");

    public static readonly Icon More = Create("More",
        "M6.25 10a1.25 1.25 0 1 1-2.5 0 1.25 1.25 0 0 1 2.5 0Zm5 0a1.25 1.25 0 1 1-2.5 0 1.25 1.25 0 0 1 2.5 0ZM15 11.25a1.25 1.25 0 1 0 0-2.5 1.25 1.25 0 0 0 0 2.5Z");

    public static readonly Icon Add = Create("Add",
        "M10 3.5c.28 0 .5.22.5.5v5.5H16a.5.5 0 0 1 0 1h-5.5V16a.5.5 0 0 1-1 0v-5.5H4a.5.5 0 0 1 0-1h5.5V4c0-.28.22-.5.5-.5Z");

    public static readonly Icon Calendar = Create("Calendar",
        "M5.5 3h9A2.5 2.5 0 0 1 17 5.5v9a2.5 2.5 0 0 1-2.5 2.5h-9A2.5 2.5 0 0 1 3 14.5v-9A2.5 2.5 0 0 1 5.5 3ZM4.5 7.5v7c0 .55.45 1 1 1h9c.55 0 1-.45 1-1v-7h-11Zm1-3a1 1 0 0 0-1 1V6h11v-.5a1 1 0 0 0-1-1h-9Z");

    public static readonly Icon Checklist = Create("Checklist",
        "M5.5 3h9A2.5 2.5 0 0 1 17 5.5v9a2.5 2.5 0 0 1-2.5 2.5h-9A2.5 2.5 0 0 1 3 14.5v-9A2.5 2.5 0 0 1 5.5 3Zm0 1.5a1 1 0 0 0-1 1v9c0 .55.45 1 1 1h9c.55 0 1-.45 1-1v-9a1 1 0 0 0-1-1h-9Zm8.03 2.97c.3.3.3.77 0 1.06l-4 4a.75.75 0 0 1-1.06 0l-2-2a.75.75 0 0 1 1.06-1.06L9 10.94l3.47-3.47a.75.75 0 0 1 1.06 0Z");

    public static readonly Icon Dismiss = Create("Dismiss",
        "M4.65 4.65a.5.5 0 0 1 .7 0L10 9.29l4.65-4.64a.5.5 0 0 1 .7.7L10.71 10l4.64 4.65a.5.5 0 0 1-.7.7L10 10.71l-4.65 4.64a.5.5 0 0 1-.7-.7L9.29 10 4.65 5.35a.5.5 0 0 1 0-.7Z");

    public static readonly Icon Edit = Create("Edit",
        "M13.73 3.27a2.41 2.41 0 0 1 3.4 3.4l-9.6 9.6c-.2.2-.45.34-.72.41l-3.2.9a.75.75 0 0 1-.92-.93l.9-3.2c.07-.26.22-.5.41-.7l9.73-9.48Zm2.34 1.06a.9.9 0 0 0-1.28 0l-.8.8 1.28 1.29.8-.8a.9.9 0 0 0 0-1.29ZM14.2 7.48 12.92 6.2 5.06 14.06l-.5 1.78 1.78-.5 7.86-7.86Z");

    private static Icon Create(string name, string path) =>
        new(name, IconVariant.Regular, IconSize.Size20, $"<path d=\"{path}\"/>");
}

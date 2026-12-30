using Microsoft.FluentUI.AspNetCore.Components;

namespace TaskBoard.Client.Components;

/// <summary>The few icons the screens use, drawn here so that the browser need not load the whole icon library.</summary>
public static class Icons
{
    public static Icon Board { get; } = Draw("M3 4.5C3 3.67 3.67 3 4.5 3h11c.83 0 1.5.67 1.5 1.5v11c0 .83-.67 1.5-1.5 1.5h-11A1.5 1.5 0 0 1 3 15.5v-11ZM4.5 4a.5.5 0 0 0-.5.5v11c0 .28.22.5.5.5H7V4H4.5ZM8 4v12h4V4H8Zm5 0v12h2.5a.5.5 0 0 0 .5-.5v-11a.5.5 0 0 0-.5-.5H13Z");

    public static Icon Add { get; } = Draw("M10 3c.28 0 .5.22.5.5v6h6a.5.5 0 0 1 0 1h-6v6a.5.5 0 0 1-1 0v-6h-6a.5.5 0 0 1 0-1h6v-6c0-.28.22-.5.5-.5Z");

    public static Icon More { get; } = Draw("M6 10a1.5 1.5 0 1 1-3 0 1.5 1.5 0 0 1 3 0Zm5.5 0a1.5 1.5 0 1 1-3 0 1.5 1.5 0 0 1 3 0ZM15.5 11.5a1.5 1.5 0 1 0 0-3 1.5 1.5 0 0 0 0 3Z");

    public static Icon Person { get; } = Draw("M10 2a4 4 0 1 1 0 8 4 4 0 0 1 0-8Zm0 1a3 3 0 1 0 0 6 3 3 0 0 0 0-6Zm-5 8h10a2 2 0 0 1 2 2c0 1.7-.83 2.97-2.13 3.8C13.6 17.6 11.86 18 10 18s-3.6-.4-4.87-1.2C3.83 15.97 3 14.7 3 13a2 2 0 0 1 2-2Zm0 1a1 1 0 0 0-1 1c0 1.31.62 2.29 1.67 2.95C6.75 16.63 8.3 17 10 17s3.25-.37 4.33-1.05C15.38 15.29 16 14.3 16 13a1 1 0 0 0-1-1H5Z");

    public static Icon Search { get; } = Draw("M8.5 3a5.5 5.5 0 0 1 4.23 9.02l4.12 4.13a.5.5 0 0 1-.63.77l-.07-.07-4.13-4.12A5.5 5.5 0 1 1 8.5 3Zm0 1a4.5 4.5 0 1 0 0 9 4.5 4.5 0 0 0 0-9Z");

    public static Icon Calendar { get; } = Draw("M14.5 3A2.5 2.5 0 0 1 17 5.5v9a2.5 2.5 0 0 1-2.5 2.5h-9A2.5 2.5 0 0 1 3 14.5v-9A2.5 2.5 0 0 1 5.5 3h9ZM16 7H4v7.5c0 .83.67 1.5 1.5 1.5h9c.83 0 1.5-.67 1.5-1.5V7Zm-9 5a1 1 0 1 1 0 2 1 1 0 0 1 0-2Zm0-3a1 1 0 1 1 0 2 1 1 0 0 1 0-2Zm3 0a1 1 0 1 1 0 2 1 1 0 0 1 0-2Zm3 0a1 1 0 1 1 0 2 1 1 0 0 1 0-2Zm1.5-5h-9C4.67 4 4 4.67 4 5.5V6h12v-.5c0-.83-.67-1.5-1.5-1.5Z");

    public static Icon Checklist { get; } = Draw("M6 3a3 3 0 0 0-3 3v8a3 3 0 0 0 3 3h8a3 3 0 0 0 3-3V6a3 3 0 0 0-3-3H6ZM4 6c0-1.1.9-2 2-2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V6Zm9.85 1.85-5 5a.5.5 0 0 1-.7 0l-2-2a.5.5 0 0 1 .7-.7l1.65 1.64 4.65-4.65a.5.5 0 0 1 .7.71Z");

    public static Icon Close { get; } = Draw("m4.09 4.22.06-.07a.5.5 0 0 1 .63-.06l.07.06L10 9.29l5.15-5.14a.5.5 0 0 1 .7.7L10.71 10l5.14 5.15c.18.17.2.44.06.63l-.06.07a.5.5 0 0 1-.63.06l-.07-.06L10 10.71l-5.15 5.14a.5.5 0 0 1-.7-.7L9.29 10 4.15 4.85a.5.5 0 0 1-.06-.63l.06-.07-.06.07Z");

    private static Icon Draw(string path) => new("Icon", IconVariant.Regular, IconSize.Size20, $"<path d=\"{path}\"/>");
}

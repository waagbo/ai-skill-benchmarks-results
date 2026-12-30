using Microsoft.FluentUI.AspNetCore.Components;

namespace TaskBoard.Client;

/// <summary>
/// The few icons the application needs, drawn here so that the large icon package does not have
/// to be downloaded by every visitor.
/// </summary>
public static class AppIcons
{
    public static readonly Icon Board = Make("Board",
        "<path d=\"M4.5 3A1.5 1.5 0 0 0 3 4.5v11A1.5 1.5 0 0 0 4.500 17h11a1.5 1.5 0 0 0 1.5-1.500v-11A1.5 1.5 0 0 0 15.500 3h-11ZM4 4.500c0-.28.22-.5.5-.5h11c.28 0 .5.22.5.5v11a.5.5 0 0 1-.5.5h-11a.5.5 0 0 1-.5-.5v-11ZM7 6a.5.5 0 0 1 .5.5v7a.5.5 0 0 1-1 0v-7A.5.5 0 0 1 7 6Zm6 0a.5.5 0 0 1 .5.5v4a.5.5 0 0 1-1 0v-4A.5.5 0 0 1 13 6Z\"/>");

    public static readonly Icon Person = Make("Person",
        "<path d=\"M10 2a4 4 0 1 0 0 8 4 4 0 0 0 0-8ZM7 6a3 3 0 1 1 6 0 3 3 0 0 1-6 0Zm-2 5a2 2 0 0 0-2 2c0 1.70.83 3 2.13 3.840C6.420 17.650 8.140 18 10 18s3.580-.35 4.870-1.160C16.170 16 17 14.700 17 13a2 2 0 0 0-2-2H5Zm-1 2c0-.55.45-1 1-1h10c.55 0 1 .45 1 1 0 1.30-.62 2.280-1.670 3C13.270 16.630 11.730 17 10 17s-3.270-.37-4.330-1C4.620 15.280 4 14.300 4 13Z\"/>");

    public static readonly Icon Search = Make("Search",
        "<path d=\"M8.500 3a5.500 5.500 0 0 1 4.230 9.020l4.120 4.130a.5.5 0 0 1-.63.760l-.07-.06-4.130-4.120A5.500 5.500 0 1 1 8.500 3Zm0 1a4.500 4.500 0 1 0 0 9 4.500 4.500 0 0 0 0-9Z\"/>");

    public static readonly Icon Add = Make("Add",
        "<path d=\"M10 3c.28 0 .5.22.5.5v6h6a.5.5 0 0 1 0 1h-6v6a.5.5 0 0 1-1 0v-6h-6a.5.5 0 0 1 0-1h6v-6c0-.28.22-.5.5-.5Z\"/>");

    public static readonly Icon More = Make("More",
        "<path d=\"M6.250 10a1.250 1.250 0 1 1-2.500 0 1.250 1.250 0 0 1 2.500 0Zm5 0a1.250 1.250 0 1 1-2.500 0 1.250 1.250 0 0 1 2.500 0ZM15 11.250a1.250 1.250 0 1 0 0-2.500 1.250 1.250 0 0 0 0 2.500Z\"/>");

    public static readonly Icon Calendar = Make("Calendar",
        "<path d=\"M14.500 3A2.500 2.500 0 0 1 17 5.500v9a2.500 2.500 0 0 1-2.500 2.500h-9A2.500 2.500 0 0 1 3 14.500v-9A2.500 2.500 0 0 1 5.500 3h9Zm1.500 4H4v7.500c0 .83.67 1.500 1.500 1.500h9c.83 0 1.500-.67 1.500-1.500V7Zm-1.500-3h-9C4.670 4 4 4.670 4 5.500V6h12v-.5c0-.83-.67-1.500-1.500-1.500Z\"/>");

    public static readonly Icon Checklist = Make("Checklist",
        "<path d=\"M14.500 3A2.500 2.500 0 0 1 17 5.500v9a2.500 2.500 0 0 1-2.500 2.500h-9A2.500 2.500 0 0 1 3 14.500v-9A2.500 2.500 0 0 1 5.500 3h9Zm0 1h-9C4.670 4 4 4.670 4 5.500v9c0 .83.67 1.500 1.500 1.500h9c.83 0 1.500-.67 1.500-1.500v-9c0-.83-.67-1.500-1.500-1.500Zm-.65 3.150c.17.17.2.44.05.63l-.05.07-5 5a.5.5 0 0 1-.63.060l-.07-.06-2-2a.5.5 0 0 1 .63-.76l.07.050L8.500 11.790l4.650-4.640a.5.5 0 0 1 .7 0Z\"/>");

    public static readonly Icon Dismiss = Make("Dismiss",
        "<path d=\"M4.15 4.15a.5.5 0 0 1 .7 0L10 9.29l5.15-5.14a.5.5 0 0 1 .7.7L10.71 10l5.14 5.15a.5.5 0 0 1-.7.7L10 10.71l-5.15 5.14a.5.5 0 0 1-.7-.7L9.29 10 4.15 4.85a.5.5 0 0 1 0-.7Z\"/>");

    public static readonly Icon Edit = Make("Edit",
        "<path d=\"M14.1 2.65a2.3 2.3 0 0 1 3.25 3.25l-.9.9-3.25-3.25.9-.9ZM12.5 4.25 3.6 13.15c-.2.2-.34.45-.42.72L2.5 17l3.13-.68c.27-.08.52-.22.72-.42l8.9-8.9-2.75-2.75Z\"/>");

    private static Icon Make(string name, string path) => new(name, IconVariant.Regular, IconSize.Size20, path);
}

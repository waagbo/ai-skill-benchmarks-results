namespace TaskBoard.Web.Data;

public static class DefaultLabels
{
    public static List<Label> Create() =>
    [
        New("Content", "purple"),
        New("Design", "amber"),
        New("Development", "blue"),
        New("Marketing", "pink"),
        New("Research", "teal"),
    ];

    private static Label New(string name, string color) => new() { Name = name, Color = color };
}

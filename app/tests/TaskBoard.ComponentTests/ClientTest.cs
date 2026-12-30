using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using TaskBoard.Client;

namespace TaskBoard.ComponentTests;

/// <summary>A screen of the client on a fake server, used the way a user uses it.</summary>
public abstract class ClientTest : BunitContext
{
    // An answer is waited for by the real clock. A machine that is busy building and testing needs more than a second.
    static ClientTest() => DefaultWaitTimeout = TimeSpan.FromSeconds(10);

    protected ClientTest()
    {
        Time.SetLocalTimeZone(TimeZoneInfo.Utc);
        Time.SetUtcNow(new DateTimeOffset(2026, 12, 28, 12, 0, 0, TimeSpan.Zero));
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<TimeProvider>(Time);
        Services.AddTaskBoardClient(_ => new HttpClient(Server) { BaseAddress = new Uri("http://localhost/") });
    }

    protected FakeServer Server { get; } = new();

    protected FakeTimeProvider Time { get; } = new();

    protected static string Id(string testId) => $"[data-testid='{testId}']";

    private const string Focus = "Blazor._internal.domWrapper.focus";

    /// <summary>How often the client has moved the keyboard focus so far.</summary>
    protected int FocusMoves => JSInterop.Invocations[Focus].Count;

    /// <summary>That the focus moved since <paramref name="before"/>, and last to this element.</summary>
    protected void AssertFocusMovedTo(ElementReference element, int before)
    {
        Assert.True(FocusMoves > before, "The focus did not move.");
        var last = (ElementReference)JSInterop.Invocations[Focus][^1].Arguments[0]!;
        Assert.Equal(element.Id, last.Id);
    }
}

public static class Screen
{
    /// <summary>The Fluent text input that shows at a selector.</summary>
    public static FluentTextInput Field(this IRenderedComponent<IComponent> screen, string selector)
    {
        var id = screen.Find(selector).Id;
        return screen.FindComponents<FluentTextInput>().Single(field => field.Instance.Id == id).Instance;
    }

    /// <summary>Types into a Fluent text input or text area.</summary>
    public static void Type<T>(this IRenderedComponent<T> screen, string selector, string text)
        where T : Microsoft.AspNetCore.Components.IComponent =>
        screen.Find(selector).Change(text);

    public static bool IsOff(this IElement element) => element.HasAttribute("disabled");

    /// <summary>The visible text, with runs of white space made one space.</summary>
    public static string Text(this IElement element) =>
        string.Join(' ', element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}

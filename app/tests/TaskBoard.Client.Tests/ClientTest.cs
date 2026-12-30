using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using TaskBoard.Client.Services;
using TaskBoard.Shared;

namespace TaskBoard.Client.Tests;

/// <summary>The whole client, rendered, against <see cref="FakeApi"/>.</summary>
public abstract class ClientTest : BunitContext
{
    protected static readonly UserDto Alice = SampleBoard.Alice;

    protected FakeApi Api { get; } = new();

    protected FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 12, 29, 12, 0, 0, TimeSpan.Zero));

    protected ClientTest()
    {
        ClientServices.UseDayFirstDates();
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<TimeProvider>(Clock);
        Services.AddTaskBoardClient(new Uri("http://localhost/"), () => Api);
        Api.On("GET /api/session", Alice);
    }

    protected NavigationManager Navigation => Services.GetRequiredService<NavigationManager>();

    protected string Path => Navigation.ToBaseRelativePath(Navigation.Uri);

    protected IRenderedComponent<App> Open(string path = "")
    {
        Navigation.NavigateTo(path);
        return Render<App>();
    }

    protected static string TestId(string id) => $"[data-testid='{id}']";

    protected static bool Has(IRenderedComponent<App> app, string id) => app.FindAll(TestId(id)).Count > 0;

    protected static IElement Element(IRenderedComponent<App> app, string id)
    {
        app.WaitForElement(TestId(id));
        return app.Find(TestId(id));
    }

    /// <summary>Types into a Fluent input the way the browser reports it.</summary>
    protected static void Type(IRenderedComponent<App> app, string id, string text) => Element(app, id).Change(text);

    protected static string Value(IElement input) => input.GetAttribute("value") ?? "";

    protected static void Click(IRenderedComponent<App> app, string id) => Element(app, id).Click();

    protected static void Submit(IRenderedComponent<App> app, string buttonId) =>
        Element(app, buttonId).Closest("form")!.Submit();

    /// <summary>The id of what a script was last told to give the focus to.</summary>
    protected string? Focused =>
        JSInterop.Invocations.Where(i => i.Identifier.EndsWith("DomFunctions.focus"))
            .Select(i => i.Arguments[0] as string).LastOrDefault();

    protected void HasFocus(IRenderedComponent<App> app, Func<IElement> element) =>
        app.WaitForAssertion(() => Assert.Equal(element().Id, Focused));

    /// <summary>True when a dialog was closed the way that lets the browser put the focus back.</summary>
    protected bool HidDialog => JSInterop.Invocations.Any(i => i.Identifier.EndsWith("Dialog.Hide"));

    protected static void SeesText(IRenderedComponent<App> app, string text) =>
        app.WaitForAssertion(() => Assert.Contains(text, app.Markup));
}

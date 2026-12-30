using System.Net;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.FluentUI.AspNetCore.Components;
using TaskBoard.Client.Pages;
using TaskBoard.Shared;

namespace TaskBoard.ComponentTests;

public sealed class ListMenuTests : BoardPageTest
{
    /// <summary>The entry of a list's menu, as the component a user's choice reaches.</summary>
    private static IRenderedComponent<FluentMenuItem> Entry(
        IRenderedComponent<BoardPage> screen, string list, string entry) =>
        screen.FindComponents<FluentMenuItem>().Single(item =>
            item.Instance.Data as string == list && item.Find("fluent-menu-item").Text() == entry);

    private static Task ChooseAsync(IRenderedComponent<BoardPage> screen, string list, string entry)
    {
        var item = Entry(screen, list, entry);
        return item.InvokeAsync(() => item.Instance.OnClick.InvokeAsync());
    }

    [Fact]
    public void Each_list_has_a_menu_button_with_a_name_of_its_own()
    {
        var screen = Open();

        var button = List(screen, "Done").QuerySelector("fluent-menu > [aria-label='Actions for list Done']")!;

        Assert.Equal("trigger", button.GetAttribute("slot"));
    }

    [Fact]
    public async Task A_list_is_renamed_in_its_header()
    {
        var screen = Open();
        var request = $"PUT {Sample.Url}/lists/{Sample.Doing}/name";
        Server.On(request);
        await ChooseAsync(screen, "In progress", "Rename list");
        var field = screen.Find("form.rename-list fluent-text-input");
        Assert.Equal("In progress", field.GetAttribute("value"));
        field.Change("Doing");
        ServerHas(Sample.Board(new ListDto(Sample.Doing, "Doing", [Sample.Blog])));

        screen.Find("form.rename-list").Submit();

        screen.WaitForAssertion(() => Assert.Single(screen.FindAll("[data-list-name='Doing']")));
        Assert.Equal("Doing", Server.BodyOf(request).GetProperty("name").GetString());
        Assert.Empty(screen.FindAll("form.rename-list"));
    }

    [Fact]
    public async Task Escape_leaves_the_name_as_it_was()
    {
        var screen = Open();
        await ChooseAsync(screen, "In progress", "Rename list");
        var before = FocusMoves;

        screen.Find("form.rename-list").KeyDown("Escape");

        Assert.Empty(screen.FindAll("form.rename-list"));
        Assert.Empty(Server.Changes);
        // Back to where the renaming began.
        var menu = screen.FindComponents<FluentButton>()
            .Single(button => button.Markup.Contains("Actions for list In progress"));
        screen.WaitForAssertion(() => AssertFocusMovedTo(menu.Instance.Element, before));
    }

    [Theory]
    [InlineData("Move left", false)]
    [InlineData("Move right", true)]
    public async Task A_list_is_moved_one_place(string entry, bool right)
    {
        var screen = Open();
        var request = $"POST {Sample.Url}/lists/{Sample.Doing}/move";
        Server.On(request);

        await ChooseAsync(screen, "In progress", entry);

        Assert.Equal(right, Server.BodyOf(request).GetProperty("right").GetBoolean());
        Assert.Equal(2, Server.Count("GET " + Sample.Url));
    }

    [Fact]
    public void The_outer_lists_cannot_move_further_out()
    {
        var screen = Open();

        Assert.True(Entry(screen, "Backlog", "Move left").Instance.Disabled);
        Assert.True(Entry(screen, "Done", "Move right").Instance.Disabled);
        Assert.NotEqual(true, Entry(screen, "Backlog", "Move right").Instance.Disabled);
    }

    [Fact]
    public async Task A_list_with_cards_is_not_removed_and_says_why()
    {
        var screen = Open();
        Server.Refuse($"DELETE {Sample.Url}/lists/{Sample.Doing}", HttpStatusCode.Conflict, ErrorCodes.ListHasCards,
            "Move or remove the cards first: this list still has cards.");

        await ChooseAsync(screen, "In progress", "Remove list");

        Assert.Contains("this list still has cards", screen.Find("[role=alert]").Text());
        Assert.Single(screen.FindAll("[data-list-name='In progress']"));
    }
}

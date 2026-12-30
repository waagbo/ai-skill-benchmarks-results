using System.Net;
using Bunit;
using TaskBoard.Client.Pages;
using TaskBoard.Shared;

namespace TaskBoard.ComponentTests;

public class BoardViewTests : BoardTest
{
    [Fact]
    public void A_spinner_shows_while_the_board_loads()
    {
        var release = Server.Holds(Sample.Read, Sample.Board());

        var screen = Render<BoardPage>(p => p.Add(x => x.Id, Sample.Id.ToString()));

        Assert.True(screen.Has(".spinner"));
        release.SetResult();
        screen.WaitForAssertion(() => Assert.False(screen.Has(".spinner")));
    }

    [Fact]
    public void Lists_stand_in_order_with_their_cards_and_their_number()
    {
        var screen = Open();

        Assert.Equal("Website relaunch", screen.TestId("board-title").TextContent.Trim());
        Assert.Equal("Backlog 3: Design the pricing page, Move the blog, Write the redirect map | Done 0:", Picture(screen));
    }

    [Fact]
    public void A_card_shows_labels_due_date_progress_and_assignees()
    {
        var screen = Open();

        var card = CardElement(screen, "Design the pricing page");
        Assert.Equal("Design", card.QuerySelector(".label")!.TextContent.Trim());
        Assert.Equal(DueDates.Format(Sample.Today.AddDays(2), Sample.Today), card.QuerySelector(".due")!.TextContent.Trim());
        Assert.Equal("1 of 2", card.QuerySelector(".progress")!.TextContent.Trim());
        Assert.DoesNotContain("complete", card.QuerySelector(".progress")!.ClassList);
        var assignee = card.QuerySelector("[role='img'][aria-label='Alice Berg']")!;
        Assert.Equal("AB", assignee.TextContent.Trim());
        Assert.Equal("Alice Berg", assignee.GetAttribute("title"));
    }

    [Fact]
    public void An_overdue_date_is_marked_and_says_so_and_full_progress_stands_out()
    {
        var screen = Open();

        var due = CardElement(screen, "Move the blog").QuerySelector(".due")!;
        Assert.Contains("overdue", due.ClassList);
        Assert.EndsWith("overdue", due.TextContent.Trim());
        Assert.Contains("complete", CardElement(screen, "Move the blog").QuerySelector(".progress")!.ClassList);
        var other = CardElement(screen, "Design the pricing page").QuerySelector(".due")!;
        Assert.DoesNotContain("overdue", other.ClassList);
    }

    [Fact]
    public void The_text_filter_matches_titles_and_descriptions_and_the_numbers_count_what_shows()
    {
        var screen = Open();

        screen.TestId("filter-text").Change("PRICING");

        Assert.Equal("Backlog 2: Design the pricing page, Write the redirect map | Done 0:", Picture(screen));
    }

    [Fact]
    public void The_label_filter_shows_cards_with_any_selected_label_and_combines_with_text()
    {
        var screen = Open();

        screen.Button("Design").Click();
        Assert.Equal("Backlog 1: Design the pricing page | Done 0:", Picture(screen));
        Assert.True(screen.Button("Design").HasAttribute("pressed"));

        screen.Button("Content").Click();
        Assert.Equal("Backlog 2: Design the pricing page, Move the blog | Done 0:", Picture(screen));

        screen.TestId("filter-text").Change("blog");
        Assert.Equal("Backlog 1: Move the blog | Done 0:", Picture(screen));

        screen.Button("Design").Click();
        screen.Button("Content").Click();
        Assert.Equal("Backlog 1: Move the blog | Done 0:", Picture(screen));
    }

    [Fact]
    public void The_filter_does_not_carry_over_to_another_board()
    {
        var other = Guid.NewGuid();
        Server.Answers($"GET /api/boards/{other}", Sample.Board() with { Id = other, Name = "Other" });
        var screen = Open();
        screen.TestId("filter-text").Change("pricing");
        screen.Button("Design").Click();

        screen.Render(p => p.Add(x => x.Id, other.ToString()));

        screen.WaitForAssertion(() => Assert.Equal("Other", screen.TestId("board-title").TextContent.Trim()));
        Assert.Equal("Backlog 3: Design the pricing page, Move the blog, Write the redirect map | Done 0:", Picture(screen));
    }

    [Fact]
    public void A_board_that_is_not_there_for_this_user_says_board_not_found()
    {
        Server.Refuses(Sample.Read, HttpStatusCode.NotFound, "board_not_found", "Board not found");

        var screen = Render<BoardPage>(p => p.Add(x => x.Id, Sample.Id.ToString()));

        screen.WaitForAssertion(() => Assert.Contains("Board not found", screen.Markup));
        Assert.False(screen.Has("[data-testid='board-title']"));
    }

    [Fact]
    public void An_address_that_is_no_board_id_says_board_not_found()
    {
        var screen = Render<BoardPage>(p => p.Add(x => x.Id, "nonsense"));

        Assert.Contains("Board not found", screen.Markup);
        Assert.Empty(Server.Calls);
    }

    [Fact]
    public void The_all_zero_id_says_board_not_found_like_any_board_that_does_not_exist()
    {
        Server.Refuses($"GET /api/boards/{Guid.Empty}", HttpStatusCode.NotFound, "board_not_found", "Board not found");

        var screen = Render<BoardPage>(p => p.Add(x => x.Id, Guid.Empty.ToString()));

        screen.WaitForAssertion(() => Assert.Contains("Board not found", screen.Markup), TimeSpan.FromSeconds(3));
    }

    [Fact]
    public void A_board_that_fails_to_load_can_be_loaded_again()
    {
        Server.Unreachable(Sample.Read);
        var screen = Render<BoardPage>(p => p.Add(x => x.Id, Sample.Id.ToString()));
        screen.WaitForAssertion(() => Assert.Contains("The server cannot be reached.", screen.Markup));
        Server.Answers(Sample.Read, Sample.Board());

        screen.Button("Try again").Click();

        screen.WaitForAssertion(() => Assert.Equal("Website relaunch", screen.TestId("board-title").TextContent.Trim()));
    }
}

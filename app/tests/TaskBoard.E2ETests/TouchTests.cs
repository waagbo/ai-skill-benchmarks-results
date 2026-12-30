using Microsoft.Playwright;

namespace TaskBoard.E2ETests;

public sealed class TouchTests(AppFixture app) : BrowserTest(app)
{
    protected override bool HasTouch => true;

    [Fact]
    public async Task A_card_can_be_dragged_with_a_finger()
    {
        await NewBoardAsync(("To do", ["finger"]), ("Done", []));
        var from = await CentreOfAsync(Card("finger"));
        var to = await CentreOfAsync(List("Done").GetByRole(AriaRole.Heading));
        // Playwright can only tap, so the touch events go to Chromium directly.
        var devTools = await Page.Context.NewCDPSessionAsync(Page);
        Task TouchAsync(string type, params object[] points) => devTools.SendAsync(
            "Input.dispatchTouchEvent", new Dictionary<string, object> { ["type"] = type, ["touchPoints"] = points });

        await TouchAsync("touchStart", new { x = from.X, y = from.Y });
        // A drag starts after the finger has rested on the card for a moment.
        await Task.Delay(700, TestContext.Current.CancellationToken);
        const int steps = 12;
        for (var step = 1; step <= steps; step++)
        {
            await TouchAsync("touchMove", new
            {
                x = from.X + ((to.X - from.X) * step / steps),
                y = from.Y + ((to.Y + 30 - from.Y) * step / steps),
            });
            await Task.Delay(120, TestContext.Current.CancellationToken);
        }

        await TouchAsync("touchEnd");

        await ExpectCardsAsync("Done", "finger");
        await Page.ReloadAsync();
        await ExpectCardsAsync("Done", "finger");
    }

    private static async Task<(float X, float Y)> CentreOfAsync(ILocator element)
    {
        var box = await element.BoundingBoxAsync();
        return (box!.X + (box.Width / 2), box.Y + (box.Height / 2));
    }
}

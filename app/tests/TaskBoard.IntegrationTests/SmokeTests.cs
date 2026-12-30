using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

[Collection(AppCollection.Name)]
public sealed class SmokeTests(AppFixture app)
{
    [Fact]
    public async Task Serves_the_Blazor_app_and_reaches_the_database()
    {
        var page = await app.CreateClient().GetStringAsync("/");
        Assert.Contains("<title>Task board</title>", page);

        using var scope = app.Services.CreateScope();
        Assert.True(await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.CanConnectAsync());
    }
}

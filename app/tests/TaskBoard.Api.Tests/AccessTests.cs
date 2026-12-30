using System.Net;
using System.Net.Http.Json;

namespace TaskBoard.Api.Tests;

public class AccessTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    [Theory]
    [InlineData("GET", "/api/auth/me")]
    [InlineData("POST", "/api/auth/sign-out")]
    [InlineData("GET", "/api/no-such-thing")]
    public async Task A_signed_out_visitor_gets_401_from_the_API(string method, string path)
    {
        var client = app.CreateApiClient();

        var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/sign-in")]
    [InlineData("/css/app.css")]
    public async Task A_signed_out_visitor_can_load_what_the_sign_in_page_needs(string path)
    {
        var response = await app.CreateApiClient().GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task A_signed_in_User_gets_404_for_an_unknown_API_address()
    {
        var client = await app.SignInAsync();

        var response = await client.GetAsync("/api/no-such-thing");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}

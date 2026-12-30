using System.Net;
using Microsoft.AspNetCore.Components;
using TaskBoard.Client.Services;
using TaskBoard.Client.State;
using TaskBoard.Contracts;

namespace TaskBoard.UnitTests;

public sealed class ApiClientTests
{
    private readonly List<HttpRequestMessage> _sent = [];
    private readonly Navigation _navigation = new();
    private HttpStatusCode _answer = HttpStatusCode.OK;
    private bool _silent;

    private ApiClient Client() => new(
        new HttpClient(new Server(async (request, ct) =>
        {
            _sent.Add(request);
            if (_silent)
            {
                await Task.Delay(Timeout.Infinite, ct);
            }

            return new HttpResponseMessage(_answer) { Content = new StringContent("{}") };
        }))
        { BaseAddress = new Uri("http://localhost/") },
        _navigation);

    [Fact]
    public async Task Only_the_pages_own_requests_are_marked_as_background()
    {
        await Client().GetAsync<BoardRevision>("api/boards/1");
        await Client().CheckAsync<BoardRevision>("api/boards/1/revision", TimeSpan.FromSeconds(5));

        Assert.Equal([false, true], _sent.Select(r => r.Headers.Contains(ApiHeaders.Background)));
    }

    [Fact]
    public async Task A_request_without_an_answer_is_given_up()
    {
        _silent = true;

        var result = await Client().CheckAsync<BoardRevision>("api/boards/1/revision", TimeSpan.FromMilliseconds(50));

        Assert.Equal((ErrorMessages.Unreachable, (HttpStatusCode)0), (result.Error, result.Status));
    }

    [Fact]
    public async Task An_ended_session_leads_to_sign_in()
    {
        _answer = HttpStatusCode.Unauthorized;

        await Client().GetAsync<BoardRevision>("api/boards/1");

        Assert.StartsWith("login?returnUrl=", _navigation.WentTo);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_page_that_keeps_typed_text_is_told_and_nothing_navigates(bool background)
    {
        _answer = HttpStatusCode.Unauthorized;
        var told = 0;
        var client = Client();
        client.SessionEnded = () => told++;

        var result = background
            ? await client.CheckAsync<BoardRevision>("api/boards/1/revision", TimeSpan.FromSeconds(5))
            : await client.GetAsync<BoardRevision>("api/boards/1");

        Assert.Equal((1, null), (told, _navigation.WentTo));
        Assert.Equal(ErrorMessages.SignedOut, result.Error);
    }

    [Fact]
    public async Task The_pages_own_requests_never_navigate()
    {
        _answer = HttpStatusCode.Unauthorized;

        await Client().CheckAsync<BoardRevision>("api/boards/1/revision", TimeSpan.FromSeconds(5));

        Assert.Null(_navigation.WentTo);
    }

    private sealed class Server(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            answer(request, cancellationToken);
    }

    private sealed class Navigation : NavigationManager
    {
        public Navigation() => Initialize("http://localhost/", "http://localhost/boards/1");

        public string? WentTo { get; private set; }

        protected override void NavigateToCore(string uri, NavigationOptions options) => WentTo = uri;
    }
}

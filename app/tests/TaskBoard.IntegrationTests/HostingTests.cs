using System.Net;
using System.Text.RegularExpressions;
using TaskBoard.AppHost;

namespace TaskBoard.IntegrationTests;

public sealed class HostingTests(AppFixture app)
{
    [Fact]
    public async Task The_web_app_serves_the_client_and_its_script()
    {
        using var client = app.CreateClient();
        var ct = TestContext.Current.CancellationToken;

        var page = await client.GetAsync("/login", ct);

        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        var html = await page.Content.ReadAsStringAsync(ct);
        var script = Regex.Match(html, "src=\"(_framework/blazor\\.webassembly[^\"]*\\.js)\"");
        Assert.True(script.Success, html);
        var js = await client.GetAsync("/" + script.Groups[1].Value, ct);
        Assert.Equal(HttpStatusCode.OK, js.StatusCode);
    }

    [Theory]
    [InlineData("/login")]
    [InlineData("/css/app.css")]
    [InlineData("/api/auth/me")]
    public async Task Responses_forbid_framing_and_content_sniffing(string path)
    {
        using var client = app.CreateClient();

        var response = await client.GetAsync(path, TestContext.Current.CancellationToken);

        Assert.True(response.Headers.TryGetValues("X-Content-Type-Options", out var sniffing), "nosniff is missing");
        Assert.Equal("nosniff", Assert.Single(sniffing));
        Assert.True(response.Headers.TryGetValues("X-Frame-Options", out var framing), "frame blocking is missing");
        Assert.Equal("DENY", Assert.Single(framing));
    }

    [Theory]
    [InlineData(new string[0], true)]
    [InlineData(new[] { AppFixture.NoDataVolume }, false)]
    public async Task The_database_has_a_data_volume_unless_switched_off(string[] args, bool expected)
    {
        var builder = await DistributedApplicationTestingBuilder.CreateAsync<AppHostEntryPoint>(
            args, TestContext.Current.CancellationToken);

        var postgres = builder.Resources.Single(resource => resource.Name == "postgres");

        var hasVolume = postgres.TryGetContainerMounts(out var mounts)
            && mounts.Any(mount => mount.Type == ContainerMountType.Volume);
        Assert.Equal(expected, hasVolume);
    }
}

using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.FluentUI.AspNetCore.Components;
using TaskBoard.Client;
using TaskBoard.Client.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(_ =>
{
    var http = new HttpClient
    {
        BaseAddress = new Uri(builder.HostEnvironment.BaseAddress),
        // A request without an answer is given up, and the user can try again.
        Timeout = TimeSpan.FromSeconds(10),
    };
    // Tells the server that the request comes from this app; see the server's check against forged requests.
    http.DefaultRequestHeaders.Add("X-TaskBoard", "1");
    return http;
});
builder.Services.AddFluentUIComponents();
builder.Services.AddBoardClient();

await builder.Build().RunAsync();

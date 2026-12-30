using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.FluentUI.AspNetCore.Components;
using TaskBoard.Client;
using TaskBoard.Client.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddFluentUIComponents();
builder.Services.AddSingleton(new HttpClient
{
    BaseAddress = new Uri(builder.HostEnvironment.BaseAddress),
    // Longer than the server waits for its database, so that its answer arrives.
    Timeout = TimeSpan.FromSeconds(30),
});
builder.Services.AddSingleton<ApiClient>();
builder.Services.AddSingleton<SessionState>();

await builder.Build().RunAsync();

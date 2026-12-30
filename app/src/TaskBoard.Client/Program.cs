using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.FluentUI.AspNetCore.Components;
using TaskBoard.Client;
using TaskBoard.Client.Services;
using TaskBoard.Contracts;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(services =>
{
    var handler = new SessionExpiredHandler(services.GetRequiredService<NavigationManager>());
    var client = new HttpClient(handler) { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) };
    client.DefaultRequestHeaders.Add(ApiHeaders.Csrf, "1");
    return client;
});
builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<AuthState>();
builder.Services.AddScoped<AuthenticationStateProvider>(services => services.GetRequiredService<AuthState>());
builder.Services.AddScoped<BoardApi>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddFluentUIComponents();

await builder.Build().RunAsync();

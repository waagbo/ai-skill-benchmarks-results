using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.FluentUI.AspNetCore.Components;
using TaskBoard.Client;
using TaskBoard.Client.Features.Auth;
using TaskBoard.Client.Shared;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// The one way to reach the server: features inject HttpClient and need nothing registered here.
builder.Services.AddScoped(services => new HttpClient(
    new SessionEndedHandler(services.GetRequiredService<NavigationManager>(), new AntiforgeryHandler()))
{
    BaseAddress = new Uri(builder.HostEnvironment.BaseAddress),
});
builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<AuthenticationStateProvider, SessionStateProvider>();
builder.Services.AddFluentUIComponents();

await builder.Build().RunAsync();

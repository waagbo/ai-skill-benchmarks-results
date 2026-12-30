using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.FluentUI.AspNetCore.Components;
using TaskBoard.Client;
using TaskBoard.Client.Api;
using TaskBoard.Client.Features.Session;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddFluentUIComponents();
builder.Services.AddApi(new Uri(builder.HostEnvironment.BaseAddress));
builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<SessionState>();
builder.Services.AddScoped<AuthenticationStateProvider>(services => services.GetRequiredService<SessionState>());

await builder.Build().RunAsync();

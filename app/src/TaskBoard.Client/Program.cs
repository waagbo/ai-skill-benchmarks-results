using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.FluentUI.AspNetCore.Components;
using TaskBoard.Client;
using TaskBoard.Client.Services;
using TaskBoard.Shared;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// The API is on the same origin, so the browser sends the sign-in cookie by itself.
var http = new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) };
http.DefaultRequestHeaders.Add(ApiHeaders.Csrf, "1");

builder.Services.AddSingleton(http);
builder.Services.AddSingleton<SessionState>();
builder.Services.AddSingleton<AuthenticationStateProvider>(services => services.GetRequiredService<SessionState>());
builder.Services.AddSingleton<ApiClient>();
builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddFluentUIComponents();

await builder.Build().RunAsync();

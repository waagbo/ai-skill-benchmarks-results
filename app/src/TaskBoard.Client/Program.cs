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

builder.Services.AddScoped(_ =>
{
    var http = new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress), Timeout = TimeSpan.FromSeconds(30) };
    http.DefaultRequestHeaders.Add(ApiHeaders.Client, "1");
    return http;
});
builder.Services.AddScoped<Session>();
builder.Services.AddScoped<AuthenticationStateProvider>(services => services.GetRequiredService<Session>());
builder.Services.AddScoped<ApiClient>();
builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddFluentUIComponents();

await builder.Build().RunAsync();

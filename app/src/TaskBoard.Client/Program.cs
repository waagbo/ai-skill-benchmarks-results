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

builder.Services.AddFluentUIComponents();
builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();

// Same origin as the page, so the browser sends the sign-in cookie by itself.
builder.Services.AddScoped(_ =>
{
    var http = new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) };
    http.DefaultRequestHeaders.Add(ApiHeaders.CsrfName, ApiHeaders.CsrfValue);
    return http;
});
builder.Services.AddScoped<Session>();
builder.Services.AddScoped<AuthenticationStateProvider>(services => services.GetRequiredService<Session>());
builder.Services.AddScoped<ApiClient>();

await builder.Build().RunAsync();

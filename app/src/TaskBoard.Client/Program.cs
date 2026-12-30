using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using TaskBoard.Client;
using TaskBoard.Client.Services;

ClientServices.UseDayFirstDates();

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");
builder.Services.AddTaskBoardClient(new Uri(builder.HostEnvironment.BaseAddress));
await builder.Build().RunAsync();

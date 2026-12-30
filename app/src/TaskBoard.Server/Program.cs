using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Auth;
using TaskBoard.Server.Infrastructure;

// Features plug in through IEndpoints and ISeeder, which are found by scanning: adding one needs no change here.
var builder = WebApplication.CreateBuilder(args);
builder.AddAppDatabase();
builder.AddAppAuthentication();
builder.Services.AddProblemDetails();
builder.Services.AddSeeders();

var app = builder.Build();

await app.PrepareDatabaseAsync();

app.UseAuthentication();
app.UseAuthorization();

app.MapApi();
app.MapStaticAssets();
app.MapFallbackToFile("index.html");

app.Run();

public partial class Program;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features;
using TaskBoard.Server.Features.Auth;
using TaskBoard.Server.Features.Boards;
using TaskBoard.Server.Features.Cards;
using TaskBoard.Server.Features.Labels;
using TaskBoard.Server.Features.Lists;
using TaskBoard.Server.Features.Members;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddProblemDetails();
builder.Services.AddDbContext<AppDbContext>((services, options) => options.UseNpgsql(
    services.GetRequiredService<IConfiguration>().GetConnectionString("taskboard")));
builder.Services.AddCookieSignIn();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<BoardAccess>();
builder.Services.AddSingleton(TimeProvider.System);

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    if (app.Environment.IsDevelopment())
        await Seeder.SeedAsync(db, scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>());
}

app.UseAuthentication();
app.UseAuthorization();

app.MapDefaultEndpoints();

// Every API endpoint requires a signed-in user unless it says otherwise.
var api = app.MapGroup("/api").RequireAuthorization();
api.MapAuth();
api.MapBoards();
api.MapLists();
api.MapCards();
api.MapArchive();
api.MapLabels();
api.MapMembers();
api.Map("/{**path}", () => Results.NotFound());

app.MapStaticAssets();
app.MapFallbackToFile("index.html");

app.Run();

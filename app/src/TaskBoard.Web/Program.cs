using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Auth;
using TaskBoard.Web.Features.Boards;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("taskboard")));
builder.Services.AddCookieSignIn();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    if (app.Environment.IsDevelopment())
        await Seeder.SeedAsync(
            db, scope.ServiceProvider.GetRequiredService<UserManager<User>>(), DateOnly.FromDateTime(DateTime.Now));
}

app.UseAuthentication();
app.UseAuthorization();

app.MapDefaultEndpoints();
app.MapStaticAssets();

var api = app.MapGroup("/api").RequireAuthorization();
api.MapAuth();
api.MapBoards();
// Without this, unknown API paths would fall through to the page below.
api.Map("/{**path}", () => Results.NotFound());

app.MapFallbackToFile("index.html");

app.Run();

public partial class Program;

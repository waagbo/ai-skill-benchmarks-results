using Microsoft.EntityFrameworkCore;

using TaskBoard.Web.Data;
using TaskBoard.Web.Features;
using TaskBoard.Web.Features.Auth;
using TaskBoard.Web.Features.Boards;
using TaskBoard.Web.Features.Cards;
using TaskBoard.Web.Features.Labels;
using TaskBoard.Web.Features.Lists;
using TaskBoard.Web.Features.Members;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false;
    options.Limits.MaxRequestBodySize = 256 * 1024;
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("taskboard")));
builder.Services.AddProblemDetails();
builder.AddTaskBoardAuth();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<BoardAccess>();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    if (app.Environment.IsDevelopment())
    {
        await Seeder.SeedAsync(scope.ServiceProvider, CancellationToken.None);
    }
}

app.UseSecurityHeaders();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler();
    app.UseHsts();
}

app.UseFreshSessionOnSignIn();
app.UseAuthentication();
app.UseAuthorization();
app.UseCrossSiteRequestProtection();

app.MapDefaultEndpoints();
app.MapStaticAssets().AllowAnonymous();

var api = app.MapGroup("/api");
api.MapAuthEndpoints();
api.MapBoardEndpoints();
api.MapCardEndpoints();
api.MapListEndpoints();
api.MapLabelEndpoints();
api.MapMemberEndpoints();
api.Map("/{**path}", () => TypedResults.NotFound());

app.MapFallbackToFile("index.html").AllowAnonymous();

app.Run();

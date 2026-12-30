using TaskBoard.Web.Data;
using TaskBoard.Web.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.AddNpgsqlDbContext<AppDbContext>("taskboard");
builder.Services.AddSecurity();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddProblemDetails();

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    await app.SetUpDatabaseAsync();
}

app.UseAuthentication();
app.UseAuthorization();
app.UseBoardAccess();
app.MapStaticAssets();
app.MapApi();
app.MapFallbackToFile("index.html");
app.Run();

public partial class Program;

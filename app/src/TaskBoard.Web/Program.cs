using TaskBoard.Web.Api;
using TaskBoard.Web.Auth;
using TaskBoard.Web.Data;
using TaskBoard.Web.Security;

var builder = WebApplication.CreateBuilder(args);

builder.AddDatabase();
builder.Services.AddExceptionHandler<FailureHandler>();
builder.Services.AddProblemDetails();
builder.AddSignIn();
builder.Services.AddScoped<BoardGate>();
// A request with a missing field or a null field is refused as a whole.
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.RespectNullableAnnotations = true;
    options.SerializerOptions.RespectRequiredConstructorParameters = true;
});

var app = builder.Build();

if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await app.MigrateWhenReachableAsync();
    if (app.Environment.IsDevelopment())
    {
        await app.SeedDevelopmentDataAsync();
    }
}

app.UseSecurityHeaders();
app.UseExceptionHandler();
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseRouting();
app.UseOwnPageCheck();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets();
var api = app.MapGroup("/api").RequireAuthorization();
api.MapAuth();
api.MapBoards();
api.MapMembers();
api.MapLists();
api.MapCards();
api.MapLabels();

app.MapFallback("/api/{**path}", () => Results.NotFound());
app.MapFallbackToFile("index.html");

app.Run();

public partial class Program;

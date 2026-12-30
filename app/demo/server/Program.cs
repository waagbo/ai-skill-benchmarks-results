using DataTable.Demo;
using Microsoft.AspNetCore.Diagnostics;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(kestrel => kestrel.AddServerHeader = false);

var data = Path.Combine(AppContext.BaseDirectory, "orders.json");
builder.Services.AddSingleton(_ => OrderStore.Load(data));

var app = builder.Build();

app.Use((context, next) =>
{
    // Set as the answer starts, so that an error answer has them too.
    context.Response.OnStarting(() =>
    {
        var headers = context.Response.Headers;
        headers.ContentSecurityPolicy =
            "default-src 'self'; script-src 'self' 'wasm-unsafe-eval'; img-src 'self' data:; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";
        headers.XContentTypeOptions = "nosniff";
        headers.XFrameOptions = "DENY";
        headers["Referrer-Policy"] = "no-referrer";
        headers["Cross-Origin-Resource-Policy"] = "same-origin";
        return Task.CompletedTask;
    });
    return next(context);
});

// Whatever goes wrong, the caller learns nothing about the inside of the server.
app.UseExceptionHandler(errors => errors.Run(context =>
{
    // A request that is broken on the wire is bad input too: too long, or not readable.
    var broken = context.Features.Get<IExceptionHandlerFeature>()?.Error is BadHttpRequestException;
    if (broken) context.Response.StatusCode = StatusCodes.Status400BadRequest;
    var message = broken ? "The request could not be read." : "Something went wrong.";
    return context.Response.WriteAsJsonAsync(new { error = message });
}));

// The files of the site, the Blazor WebAssembly runtime among them.
app.MapStaticAssets();
app.MapOrders(data);
app.MapPages();

app.Run();

public partial class Program;

var builder = DistributedApplication.CreateBuilder(args);

// Integration tests run isolated: a throwaway database and a random port.
var isolated = builder.Configuration["Isolated"] == "true";

var postgres = builder.AddPostgres("postgres");
if (!isolated)
{
    postgres.WithDataVolume("taskboard-pgdata");
}

var database = postgres.AddDatabase("taskboard");

var web = builder.AddDotnetProject("web", "../TaskBoard.Web/TaskBoard.Web.csproj")
    .WithReference(database)
    .WaitFor(database)
    .WithHttpHealthCheck("/health");

if (!isolated)
{
    // Not proxied, so the web app listens on 5080 itself and sees the real client address.
    web.WithEndpoint("http", endpoint =>
    {
        endpoint.Port = 5080;
        endpoint.TargetPort = 5080;
        endpoint.IsProxied = false;
    });
}

builder.Build().Run();

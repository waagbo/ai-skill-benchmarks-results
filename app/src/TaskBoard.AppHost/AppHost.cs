using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres");

// Tests switch the volume off so that they never touch the development data.
if (builder.Configuration.GetValue("Postgres:UseDataVolume", true))
{
    postgres.WithDataVolume();
}

var database = postgres.AddDatabase("taskboard");

builder.AddDotnetProject("web", "../TaskBoard.Web/TaskBoard.Web.csproj")
    .WithReference(database)
    .WaitFor(database)
    .WithHttpHealthCheck("/login");

builder.Build().Run();

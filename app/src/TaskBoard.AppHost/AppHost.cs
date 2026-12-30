using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres");

// The data volume keeps boards across restarts. End-to-end tests turn it off to start from the seed data.
if (!builder.Configuration.GetValue("TaskBoard:EphemeralDatabase", false))
{
    postgres.WithDataVolume();
}

var database = postgres.AddDatabase("taskboard");

// The port, 5080, comes from the launch profile of the web project.
builder.AddDotnetProject("web", "../TaskBoard.Web/TaskBoard.Web.csproj")
    .WithReference(database)
    .WaitFor(database)
    .WithExternalHttpEndpoints();

builder.Build().Run();

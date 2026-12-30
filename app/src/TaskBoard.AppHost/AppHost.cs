using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres");

// The browser tests switch this off, so that they start with an empty database
// and leave your own data alone.
if (builder.Configuration.GetValue("TaskBoard:PersistData", defaultValue: true))
{
    postgres.WithDataVolume();
}

var database = postgres.AddDatabase("taskboard");

builder.AddDotnetProject("web", "../TaskBoard.Server/TaskBoard.Server.csproj", options => options.ExcludeLaunchProfile = true)
    .WithHttpEndpoint(port: 5080)
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", builder.Environment.EnvironmentName)
    .WithReference(database)
    .WaitFor(database);

builder.Build().Run();

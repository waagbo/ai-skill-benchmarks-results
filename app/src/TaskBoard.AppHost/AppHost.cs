using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres");

// Tests pass UseDataVolume=false to get a throwaway database.
if (builder.Configuration.GetValue("UseDataVolume", true))
{
    postgres.WithDataVolume();
}

var database = postgres.AddDatabase("taskboard");

builder.AddDotnetProject("server", "../TaskBoard.Server/TaskBoard.Server.csproj", options => options.ExcludeLaunchProfile = true)
    .WithHttpEndpoint(port: 5080, name: "http")
    .WithExternalHttpEndpoints()
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", builder.Environment.EnvironmentName)
    .WithReference(database)
    .WaitFor(database)
    // The sign-in page is anonymous anyway; there is deliberately no health endpoint.
    .WithHttpHealthCheck("/login");

builder.Build().Run();

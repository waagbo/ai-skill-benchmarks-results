using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
    // The tag must come before the volume: Aspire picks the mount path from it (ADR 0001).
    .WithImageTag("16");

// Tests turn the volume off, so they never touch the developer's data.
if (builder.Configuration.GetValue("Database:Persist", true))
{
    postgres.WithDataVolume("taskboard-postgres");
}

var database = postgres.AddDatabase("taskboard");

builder.AddDotnetProject("web", "../TaskBoard.Web/TaskBoard.Web.csproj", options => options.ExcludeLaunchProfile = true)
    .WithHttpEndpoint(port: 5080, env: "ASPNETCORE_HTTP_PORTS")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", builder.Environment.EnvironmentName)
    .WithReference(database)
    .WaitFor(database);

builder.Build().Run();

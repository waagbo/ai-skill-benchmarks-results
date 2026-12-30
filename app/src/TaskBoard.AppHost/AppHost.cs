var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
    .WithImageTag("18.6")
    .WithDataVolume("taskboard-postgres-data");
var database = postgres.AddDatabase("taskboard");

// Address and environment come from the server's launch profile: http://localhost:5080, Development.
builder.AddDotnetProject("web", "../TaskBoard.Server/TaskBoard.Server.csproj")
    .WithReference(database)
    .WaitFor(database)
    .WithHttpHealthCheck("/health");

builder.Build().Run();

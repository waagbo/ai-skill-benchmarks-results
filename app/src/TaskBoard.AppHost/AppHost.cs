var builder = DistributedApplication.CreateBuilder(args);

// The data volume keeps the data across restarts. Aspire generates the password on the
// first run and keeps it in the user secrets of this project.
var database = builder.AddPostgres("postgres")
    .WithDataVolume()
    .AddDatabase("taskboard");

// The port (5080) comes from the launch profile of the server project.
builder.AddDotnetProject("web", "../TaskBoard.Server/TaskBoard.Server.csproj")
    .WithReference(database)
    .WaitFor(database)
    .WithHttpHealthCheck("/health")
    .WithExternalHttpEndpoints();

builder.Build().Run();

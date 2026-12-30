var builder = DistributedApplication.CreateBuilder(args);

var database = builder.AddPostgres("postgres")
    .WithDataVolume()
    .AddDatabase("taskboard");

// The address, http://localhost:5080, comes from the server's launchSettings.json.
builder.AddDotnetProject("web", "../TaskBoard.Server/TaskBoard.Server.csproj")
    .WithReference(database)
    .WaitFor(database)
    .WithHttpHealthCheck("/health");

builder.Build().Run();

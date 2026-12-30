var builder = DistributedApplication.CreateBuilder(args);

// The volume keeps the data when the application (and with it the container) is stopped.
var database = builder.AddPostgres("postgres")
    .WithDataVolume()
    .AddDatabase("taskboard");

// Listens on http://localhost:5080, as set in the server's launch profile.
builder.AddDotnetProject("web", "../TaskBoard.Server/TaskBoard.Server.csproj")
    .WithReference(database)
    .WaitFor(database)
    .WithExternalHttpEndpoints();

builder.Build().Run();

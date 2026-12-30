var builder = DistributedApplication.CreateBuilder(args);

// The volume keeps the data when the application restarts.
var database = builder.AddPostgres("postgres")
    .WithDataVolume()
    .AddDatabase("taskboard");

// The address, http://localhost:5080, comes from the project's launchSettings.json.
builder.AddDotnetProject("web", "../TaskBoard.Api/TaskBoard.Api.csproj")
    .WithReference(database)
    .WaitFor(database);

builder.Build().Run();

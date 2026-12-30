var builder = DistributedApplication.CreateBuilder(args);

// The volume keeps the data when the application is restarted.
var database = builder.AddPostgres("postgres")
    .WithDataVolume()
    .AddDatabase("taskboarddb");

// The port (5080) comes from the web project's launch profile.
builder.AddDotnetProject("web", "../TaskBoard.Web/TaskBoard.Web.csproj")
    .WithReference(database)
    .WaitFor(database);

builder.Build().Run();

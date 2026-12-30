var builder = DistributedApplication.CreateBuilder(args);

// The named volume keeps the data when the application is stopped and started again.
var database = builder.AddPostgres("postgres")
    .WithDataVolume()
    .AddDatabase("taskboard");

// The port (5080) comes from the launch profile of the web project.
builder.AddDotnetProject("web", "../TaskBoard.Web/TaskBoard.Web.csproj")
    .WithReference(database)
    .WaitFor(database)
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health");

builder.Build().Run();

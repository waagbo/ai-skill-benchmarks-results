var builder = DistributedApplication.CreateBuilder(args);

var database = builder.AddPostgres("postgres")
    .WithDataVolume()
    .AddDatabase("taskboard");

// The port (5080) comes from the launch profile of the web project.
builder.AddDotnetProject("web", "../TaskBoard.Web/TaskBoard.Web.csproj")
    .WithReference(database)
    .WaitFor(database)
    .WithHttpHealthCheck("/health")
    .WithExternalHttpEndpoints();

builder.Build().Run();

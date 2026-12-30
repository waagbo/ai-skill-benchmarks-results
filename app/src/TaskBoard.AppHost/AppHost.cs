var builder = DistributedApplication.CreateBuilder(args);

var database = builder.AddPostgres("postgres")
    .WithDataVolume()
    .AddDatabase("taskboard");

// The port (5080) and the Development environment come from the web project's launch settings.
builder.AddDotnetProject("web", "../TaskBoard.Web/TaskBoard.Web.csproj")
    .WithExternalHttpEndpoints()
    .WithReference(database)
    .WaitFor(database);

builder.Build().Run();

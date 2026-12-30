var builder = DistributedApplication.CreateBuilder(args);

// The data volume keeps boards across restarts. Aspire stores the generated
// database password in user secrets, so the volume stays readable next time.
var database = builder.AddPostgres("postgres")
    .WithDataVolume()
    .AddDatabase("taskboard");

// The port (5080) and the environment come from the web project's launch profile.
builder.AddDotnetProject("web", "../TaskBoard.Web/TaskBoard.Web.csproj")
    .WithReference(database)
    .WaitFor(database)
    .WithExternalHttpEndpoints();

builder.Build().Run();

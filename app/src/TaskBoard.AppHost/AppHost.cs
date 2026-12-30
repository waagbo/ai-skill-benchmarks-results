var builder = DistributedApplication.CreateBuilder(args);

// The tag is set before the volume, which is mounted where that version keeps its data. Aspire's own default is 18.
// The password it generates is kept in the user secrets of this project, so it still opens the data on the next run.
var database = builder.AddPostgres("postgres")
    .WithImageTag("16")
    .WithDataVolume()
    .AddDatabase("taskboard");

// The port is in the launch profile of the server: http://localhost:5080.
builder.AddDotnetProject("web", "../TaskBoard.Server/TaskBoard.Server.csproj")
    .WithReference(database)
    .WaitFor(database);

builder.Build().Run();

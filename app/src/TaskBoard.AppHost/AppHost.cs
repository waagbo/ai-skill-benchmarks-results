var builder = DistributedApplication.CreateBuilder(args);

// The generated password is kept in the user secrets of this project, so the data volume opens again after a restart.
var database = builder.AddPostgres("postgres")
    .WithImageTag("18.6")
    .WithDataVolume("taskboard-postgres-data")
    .AddDatabase("taskboard");

builder.AddDotnetProject("web", "../TaskBoard.Web/TaskBoard.Web.csproj")
    .WithReference(database)
    .WaitFor(database)
    .WithEnvironment("Database__MigrateOnStartup", "true");

builder.Build().Run();

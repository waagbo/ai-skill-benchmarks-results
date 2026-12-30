var builder = DistributedApplication.CreateBuilder(args);

var database = builder.AddPostgres("postgres")
    .WithDataVolume("taskboard-data")
    .AddDatabase("taskboard");

// The app listens on 5080 itself (from its launch profile), without the Aspire proxy in front.
builder.AddDotnetProject("web", "../TaskBoard.Server/TaskBoard.Server.csproj")
    .WithEndpoint("http", endpoint => endpoint.IsProxied = false)
    .WithReference(database)
    .WaitFor(database);

builder.Build().Run();

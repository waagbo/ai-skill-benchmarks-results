var builder = DistributedApplication.CreateBuilder(args);

var database = builder.AddPostgres("postgres")
    .WithImageTag("18.6")
    .WithDataVolume()
    .AddDatabase("taskboard");

builder.AddDotnetProject("web", "../TaskBoard.Web/TaskBoard.Web.csproj")
    // Kestrel itself listens on 5080; no proxy in front of it.
    .WithEndpoint("http", endpoint => endpoint.IsProxied = false)
    .WithReference(database)
    .WaitFor(database);

builder.Build().Run();

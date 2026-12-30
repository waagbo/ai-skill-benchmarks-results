var builder = DistributedApplication.CreateBuilder(args);

var database = builder.AddPostgres("postgres").WithDataVolume().AddDatabase("taskboard");

builder.AddDotnetProject("web", "../TaskBoard.Server/TaskBoard.Server.csproj")
    .WithReference(database)
    .WaitFor(database)
    .WithEndpoint("http", endpoint =>
    {
        endpoint.Port = 5080;
        endpoint.TargetPort = 5080;
        endpoint.IsProxied = false;
    });

builder.Build().Run();

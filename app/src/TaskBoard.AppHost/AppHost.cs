var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
    .WithDataVolume();
var database = postgres.AddDatabase("taskboard");

builder.AddDotnetProject("server", "../TaskBoard.Server/TaskBoard.Server.csproj")
    .WaitFor(database)
    .WithReference(database)
    .WithHttpEndpoint(port: 5080, targetPort: 5080, isProxied: false);

builder.Build().Run();

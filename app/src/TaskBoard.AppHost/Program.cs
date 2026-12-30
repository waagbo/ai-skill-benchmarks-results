var builder = DistributedApplication.CreateBuilder(args);

var environmentName = builder.Environment.EnvironmentName;

var postgres = builder.AddPostgres("postgres")
    .WithImageTag("17")
    .WithDataVolume("taskboard-postgres");

var database = postgres.AddDatabase("taskboard");

builder.AddDotnetProject("api", "../TaskBoard.Api/TaskBoard.Api.csproj")
    .WithReference(database)
    .WaitFor(database)
    .WithHttpEndpoint(port: 5080, name: "http")
    .WithExternalHttpEndpoints()
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", environmentName)
    .WithEnvironment("DOTNET_ENVIRONMENT", environmentName);

builder.Build().Run();

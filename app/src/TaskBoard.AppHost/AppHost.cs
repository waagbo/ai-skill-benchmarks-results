var builder = DistributedApplication.CreateBuilder(args);

var database = builder.AddPostgres("postgres")
    .WithDataVolume()
    .AddDatabase("taskboard");

// The API project also serves the Blazor WebAssembly client, so this is the whole web application.
builder.AddDotnetProject("web", "../TaskBoard.Api/TaskBoard.Api.csproj")
    .WithReference(database)
    .WaitFor(database)
    .WithExternalHttpEndpoints();

builder.Build().Run();

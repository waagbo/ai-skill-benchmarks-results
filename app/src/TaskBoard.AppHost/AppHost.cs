var builder = DistributedApplication.CreateBuilder(args);

// The volume keeps the data when the application is stopped and started again.
var database = builder.AddPostgres("postgres")
    .WithDataVolume()
    .AddDatabase("taskboard");

builder.AddDotnetProject("web", "../TaskBoard.Web/TaskBoard.Web.csproj")
    .WithReference(database)
    .WaitFor(database)
    // Without Aspire's proxy, port 5080 only opens once the application itself is ready for requests.
    .WithEndpoint("http", endpoint => endpoint.IsProxied = false)
    .WithExternalHttpEndpoints();

builder.Build().Run();

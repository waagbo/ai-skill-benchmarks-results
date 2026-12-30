using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;

namespace TaskBoard.AppHost.Tests;

/// <summary>What the AppHost would start. Nothing is started, so the developer's data is not touched.</summary>
public class AppHostTests
{
    private static async Task<IDistributedApplicationTestingBuilder> Model() =>
        await DistributedApplicationTestingBuilder.CreateAsync<Projects.TaskBoard_AppHost>(TestContext.Current.CancellationToken);

    [Fact]
    public async Task The_database_is_PostgreSQL_16_and_keeps_its_data_between_runs()
    {
        await using var model = await Model();

        var server = Assert.Single(model.Resources.OfType<PostgresServerResource>());

        Assert.Equal("16", server.Annotations.OfType<ContainerImageAnnotation>().Last().Tag);
        var mount = Assert.Single(server.Annotations.OfType<ContainerMountAnnotation>());
        Assert.Equal(ContainerMountType.Volume, mount.Type);
        // Where the PostgreSQL 16 image keeps its data. A volume anywhere else would keep nothing.
        Assert.Equal("/var/lib/postgresql/data", mount.Target);
    }

    [Fact]
    public async Task The_web_application_answers_on_port_5080_and_waits_for_the_database()
    {
        await using var model = await Model();

        var web = Assert.Single(model.Resources, r => r.Name == "web");

        Assert.Equal(5080, Assert.Single(web.Annotations.OfType<EndpointAnnotation>(), e => e.Name == "http").Port);
        var database = Assert.Single(model.Resources.OfType<PostgresDatabaseResource>());
        Assert.Equal("taskboard", database.Name);
        Assert.Contains(web.Annotations.OfType<WaitAnnotation>(), w => w.Resource == database);
    }
}

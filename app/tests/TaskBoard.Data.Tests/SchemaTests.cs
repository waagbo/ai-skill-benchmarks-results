using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace TaskBoard.Data.Tests;

public class SchemaTests(PostgresFixture postgres)
{
    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 3)]
    public async Task Startup_migrates_a_new_database_and_seeds_it_only_if_asked(bool seed, int users)
    {
        var connectionString = postgres.NewConnectionString();
        await using var services = new ServiceCollection()
            .AddDbContext<TaskBoardDbContext>(options => options.UseNpgsql(connectionString))
            .BuildServiceProvider();

        // Twice, as after a restart.
        await services.InitializeDatabaseAsync(seed);
        await services.InitializeDatabaseAsync(seed);

        await using var db = PostgresFixture.Connect(connectionString);
        Assert.Empty(await db.Database.GetPendingMigrationsAsync(TestContext.Current.CancellationToken));
        Assert.Equal(users, await db.Users.CountAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public void Model_has_no_change_without_a_migration()
    {
        using var db = PostgresFixture.Connect(postgres.NewConnectionString());

        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Fact]
    public void Identity_key_length_option_does_not_change_the_model()
    {
        using var services = new ServiceCollection()
            .Configure<IdentityOptions>(options => options.Stores.MaxLengthForKeys = 256)
            // EF caches the model per process. This builds it afresh, under these options.
            .AddDbContext<TaskBoardDbContext>(options => options
                .UseNpgsql(postgres.NewConnectionString())
                .EnableServiceProviderCaching(false))
            .BuildServiceProvider();
        using var scope = services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<TaskBoardDbContext>();

        Assert.False(db.Database.HasPendingModelChanges());
    }
}

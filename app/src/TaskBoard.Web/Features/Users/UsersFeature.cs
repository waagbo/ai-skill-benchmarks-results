using TaskBoard.Web.Data.Seeding;
using TaskBoard.Web.Infrastructure;

namespace TaskBoard.Web.Features.Users;

public sealed class UsersFeature : IFeature
{
    public void AddServices(IServiceCollection services) => services.AddScoped<ISeedStep, UsersSeed>();
}

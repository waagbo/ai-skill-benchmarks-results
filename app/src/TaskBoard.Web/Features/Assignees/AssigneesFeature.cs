using TaskBoard.Web.Data.Seeding;
using TaskBoard.Web.Features.Cards;
using TaskBoard.Web.Infrastructure;

namespace TaskBoard.Web.Features.Assignees;

/// <summary>Who works on a Card. It is saved and read with the Card, so there is nothing to map.</summary>
public sealed class AssigneesFeature : IFeature
{
    public void AddServices(IServiceCollection services)
    {
        services.AddScoped<ISeedStep, AssigneesSeed>();
        services.AddScoped<ICardPart, AssigneesCardPart>();
    }
}

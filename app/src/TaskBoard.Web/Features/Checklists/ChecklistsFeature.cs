using TaskBoard.Web.Data.Seeding;
using TaskBoard.Web.Features.Cards;
using TaskBoard.Web.Infrastructure;

namespace TaskBoard.Web.Features.Checklists;

/// <summary>Checklists have no endpoints of their own: they are read and saved as part of their Card.</summary>
public sealed class ChecklistsFeature : IFeature
{
    public void AddServices(IServiceCollection services)
    {
        services.AddScoped<ICardPart, ChecklistCardPart>();
        services.AddScoped<ISeedStep, ChecklistsSeed>();
    }
}

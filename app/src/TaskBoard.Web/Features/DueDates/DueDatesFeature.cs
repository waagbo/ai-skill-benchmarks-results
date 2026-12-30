using TaskBoard.Web.Data.Seeding;
using TaskBoard.Web.Features.Cards;
using TaskBoard.Web.Infrastructure;

namespace TaskBoard.Web.Features.DueDates;

public sealed class DueDatesFeature : IFeature
{
    public void AddServices(IServiceCollection services)
    {
        services.AddScoped<ICardPart, DueDatesCardPart>();
        services.AddScoped<ISeedStep, DueDatesSeed>();
    }
}

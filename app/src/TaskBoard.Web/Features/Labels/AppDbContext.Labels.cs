using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Features.Labels;

namespace TaskBoard.Web.Data;

public sealed partial class AppDbContext
{
    public DbSet<Label> Labels => Set<Label>();

    public DbSet<CardLabel> CardLabels => Set<CardLabel>();
}

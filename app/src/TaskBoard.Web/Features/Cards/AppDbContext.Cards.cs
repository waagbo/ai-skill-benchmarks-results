using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Features.Cards;

namespace TaskBoard.Web.Data;

public sealed partial class AppDbContext
{
    public DbSet<Card> Cards => Set<Card>();
}

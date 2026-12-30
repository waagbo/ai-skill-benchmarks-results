using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Features.Lists;

namespace TaskBoard.Web.Data;

public sealed partial class AppDbContext
{
    public DbSet<BoardList> Lists => Set<BoardList>();
}

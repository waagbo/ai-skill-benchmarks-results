using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Features.Boards;

namespace TaskBoard.Web.Data;

public sealed partial class AppDbContext
{
    public DbSet<Board> Boards => Set<Board>();

    public DbSet<Membership> Memberships => Set<Membership>();
}

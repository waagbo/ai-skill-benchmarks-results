using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Features.Checklists;

namespace TaskBoard.Web.Data;

public sealed partial class AppDbContext
{
    public DbSet<ChecklistItem> ChecklistItems => Set<ChecklistItem>();
}

using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Features.Assignees;

namespace TaskBoard.Web.Data;

public sealed partial class AppDbContext
{
    public DbSet<CardAssignee> CardAssignees => Set<CardAssignee>();
}

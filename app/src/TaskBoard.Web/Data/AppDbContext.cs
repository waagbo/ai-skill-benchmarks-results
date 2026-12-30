using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace TaskBoard.Web.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityUserContext<User, Guid>(options)
{
    public DbSet<Board> Boards => Set<Board>();
    public DbSet<BoardMember> BoardMembers => Set<BoardMember>();
    public DbSet<BoardList> Lists => Set<BoardList>();
    public DbSet<Label> Labels => Set<Label>();
    public DbSet<Card> Cards => Set<Card>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Board>().HasOne<User>().WithMany().HasForeignKey(b => b.OwnerId);
        builder.Entity<BoardMember>().HasKey(m => new { m.BoardId, m.UserId });
        builder.Entity<Label>().HasIndex(l => new { l.BoardId, l.Name }).IsUnique();
        builder.Entity<CardLabel>().HasKey(l => new { l.CardId, l.LabelId });
        builder.Entity<CardLabel>().HasOne<Label>().WithMany().HasForeignKey(l => l.LabelId);
        builder.Entity<CardAssignee>().HasKey(a => new { a.CardId, a.UserId });
        builder.Entity<CardAssignee>().HasOne<User>().WithMany().HasForeignKey(a => a.UserId);
    }
}

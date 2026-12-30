using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;

namespace TaskBoard.Web.Data;

public sealed class BoardDbContext(DbContextOptions<BoardDbContext> options)
    : IdentityUserContext<AppUser, Guid>(options)
{
    public DbSet<Board> Boards => Set<Board>();
    public DbSet<BoardMember> BoardMembers => Set<BoardMember>();
    public DbSet<BoardList> Lists => Set<BoardList>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<Label> Labels => Set<Label>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<UserSession> Sessions => Set<UserSession>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>().Property(u => u.DisplayName).HasMaxLength(100);
        builder.Entity<UserSession>().Property(s => s.Id).HasMaxLength(64);

        builder.Entity<Board>().Property(b => b.Name).HasMaxLength(Limits.BoardName);

        builder.Entity<BoardMember>(member =>
        {
            member.HasKey(m => new { m.BoardId, m.UserId });
            member.Property(m => m.Role).HasConversion<string>().HasMaxLength(10);
        });

        builder.Entity<BoardList>().Property(l => l.Name).HasMaxLength(Limits.ListName);

        builder.Entity<Card>(card =>
        {
            card.Property(c => c.Title).HasMaxLength(Limits.CardTitle);
            card.Property(c => c.Description).HasMaxLength(Limits.Description);
            card.HasMany(c => c.Checklist).WithOne().HasForeignKey(i => i.CardId);
        });

        builder.Entity<Label>(label =>
        {
            label.Property(l => l.Name).HasMaxLength(Limits.LabelName);
            label.Property(l => l.NormalizedName).HasMaxLength(Limits.LabelName);
            label.Property(l => l.Color).HasConversion<string>().HasMaxLength(10);
            label.HasIndex(l => new { l.BoardId, l.NormalizedName }).IsUnique();
        });

        builder.Entity<CardLabel>().HasKey(l => new { l.CardId, l.LabelId });
        builder.Entity<CardAssignee>().HasKey(a => new { a.CardId, a.UserId });
        builder.Entity<ChecklistItem>().Property(i => i.Text).HasMaxLength(Limits.ChecklistItem);

        builder.Entity<Comment>(comment =>
        {
            comment.Property(c => c.Text).HasMaxLength(Limits.Comment);
            // Nothing takes a comment with it: comments are never removed.
            comment.HasOne<Card>().WithMany(c => c.Comments).HasForeignKey(c => c.CardId).OnDelete(DeleteBehavior.Restrict);
            comment.HasOne(c => c.Author).WithMany().HasForeignKey(c => c.AuthorId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
